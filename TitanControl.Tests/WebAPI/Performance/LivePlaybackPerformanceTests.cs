using System.Diagnostics;
using System.Net;
using TitanControl.Tests.WebAPI.State.Polling;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
using Xunit;
using Xunit.Abstractions;

namespace TitanControl.Tests.WebAPI.Performance;

[Trait("Project", "WebAPI")]
[Trait("Category", "Performance")]
public class LivePlaybackPerformanceTests
{
    private readonly ITestOutputHelper _output;

    public LivePlaybackPerformanceTests(
        ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData(0, 0, false, 10)]
    [InlineData(0, 0, true, 10)]
    [InlineData(16, 1, false, 10)]
    [InlineData(16, 1, true, 10)]
    [InlineData(32, 2, false, 10)]
    [InlineData(32, 2, true, 10)]
    [InlineData(64, 4, false, 10)]
    [InlineData(64, 4, true, 10)]
    [InlineData(128, 8, false, 10)]
    [InlineData(128, 8, true, 10)]
    [InlineData(64, 4, false, 50)]
    [InlineData(64, 4, true, 50)]
    public async Task MeasureCommandLatencyUnderPollingLoad(
        int playbackCount,
        int pageCount,
        bool concurrent,
        int responseDelayMs)
    {
        await using var desk =
            new SimulatedLivePlaybackDesk
            {
                ResponseDelay =
                    TimeSpan.FromMilliseconds(responseDelayMs)
            };

        const int firstTitanId = 1000;

        // Populate the simulated desk.
        for (int i = 0; i < playbackCount; i++)
        {
            desk.AddPlayback(
                firstTitanId + i,
                page: i % pageCount,
                index: i / pageCount);
        }

        await using var titan = new Titan(
            IPAddress.Loopback,
            desk.Port,
            localInterfaceAddress: IPAddress.Loopback,

            transportOptions: new TitanTransportOptions
            {
                EnableInteractiveEndpoint = false,
                UseProxy = false,
                QueryTimeout = TimeSpan.FromSeconds(2)
            },

            dispatcherOptions: new TitanDispatcherOptions
            {
                EnableConcurrentBackgroundQueries =
                    concurrent
            },

            stateOptions: new TitanStateOptions
            {
                LivePlaybackMaximumAge =
                    TimeSpan.FromSeconds(1),

                Polling = new TitanPollingOptions
                {
                    Enabled = true,

                    LivePlaybackInterval =
                        TimeSpan.FromMilliseconds(150),

                    LiveLocationDiscoveryInterval =
                        TimeSpan.FromSeconds(5),

                    SchedulerInterval =
                        TimeSpan.FromMilliseconds(10),

                    MinimumRequestSpacing =
                        TimeSpan.FromMilliseconds(25),

                    MaximumLiveSubscriptions = 256
                }
            });

        var subscriptions = new List<IDisposable>();

        try
        {
            for (int i = 0; i < playbackCount; i++)
            {
                subscriptions.Add(
                    titan.Polling.WatchLivePlayback(
                        firstTitanId + i));
            }

            titan.Start();

            // Allow discovery and initial polling to complete.
            using var warmupTimeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(15));

            while (Enumerable.Range(0, playbackCount)
                .Any(i => titan.State.GetLivePlayback(
                    firstTitanId + i) is null))
            {
                await Task.Delay(
                    25, warmupTimeout.Token);
            }

            var handle =
                HandleReference.FromTitanId(firstTitanId);

            // Warm up the command path.
            for (int i = 0; i < 10; i++)
            {
                await titan.Playbacks.Fire(handle);
            }

            const int commandCount = 200;

            var latencies =
                new List<double>(commandCount);

            int initialRequests =
                desk.VerboseRequestCount;

            long initialFailures =
                titan.Diagnostics.PollingFailures;

            long initialDeferrals =
                titan.Diagnostics.PollingDeferrals;

            int freshObservations = 0;
            int totalObservations = 0;

            var duration = Stopwatch.StartNew();

            for (int i = 0; i < commandCount; i++)
            {
                long start = Stopwatch.GetTimestamp();

                await titan.Playbacks.Fire(handle);

                latencies.Add(
                    Stopwatch.GetElapsedTime(start)
                        .TotalMilliseconds);

                for (int j = 0; j < playbackCount; j++)
                {
                    if (titan.State.GetLivePlaybackStatus(
                        firstTitanId + j,
                        out _) == CacheStatus.Fresh)
                    {
                        freshObservations++;
                    }

                    totalObservations++;
                }

                // Allow polling opportunities between commands.
                await Task.Delay(25);
            }

            duration.Stop();

            latencies.Sort();

            double requestsPerSecond =
                (desk.VerboseRequestCount - initialRequests)
                / duration.Elapsed.TotalSeconds;

            double freshPercentage = totalObservations == 0
                ? 100
                : freshObservations * 100d / totalObservations;

            _output.WriteLine(
                $"Playbacks: {playbackCount}");

            _output.WriteLine(
                $"Pages: {pageCount}");

            _output.WriteLine(
                $"Concurrent background: {concurrent}");

            _output.WriteLine(
                $"Query response delay: {responseDelayMs} ms");

            _output.WriteLine(
                $"Commands: {commandCount}");

            _output.WriteLine(
                $"Mean: {latencies.Average():F3} ms");

            _output.WriteLine(
                $"Min: {latencies.First():F3} ms");

            _output.WriteLine(
                $"P50: {Percentile(latencies, 0.50):F3} ms");

            _output.WriteLine(
                $"P95: {Percentile(latencies, 0.95):F3} ms");

            _output.WriteLine(
                $"P99: {Percentile(latencies, 0.99):F3} ms");

            _output.WriteLine(
                $"Max: {latencies.Last():F3} ms");

            _output.WriteLine(
                $"Polling requests/sec: {requestsPerSecond:F2}");

            _output.WriteLine(
                $"Fresh observations: {freshPercentage:F2}%");

            _output.WriteLine(
                $"Polling failures: " +
                $"{titan.Diagnostics.PollingFailures - initialFailures}");

            _output.WriteLine(
                $"Polling deferrals: " +
                $"{titan.Diagnostics.PollingDeferrals - initialDeferrals}");

            Assert.Equal(commandCount, latencies.Count);
        }
        finally
        {
            foreach (var subscription in subscriptions)
                subscription.Dispose();
        }
    }

    private static double Percentile(
        IReadOnlyList<double> sorted,
        double percentile)
    {
        int index = Math.Clamp(
            (int)Math.Ceiling(
                percentile * sorted.Count) - 1,
            0,
            sorted.Count - 1);

        return sorted[index];
    }
}