using System.Diagnostics;
using System.Net;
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
[Trait("Category", "RealTitan")]
[Collection("Real Titan")]
public class RealTitanLivePlaybackTests
{
    private readonly ITestOutputHelper _output;

    private static readonly int[] TitanIds =
    [
        // RollerA / Page 0
        2052, 2054, 2056, 2058, 2060,
        2062, 2064, 2066, 2068, 2070,

        // RollerB / Page 0
        2072, 2074, 2076, 2078, 2080,
        2082, 2084, 2086, 2088, 2090,

        // RollerA / Page 1
        2092, 2094, 2096, 2098, 2100,
        2102, 2104, 2106, 2108, 2110,

        // RollerB / Page 1
        2112, 2114, 2116, 2118, 2120,
        2122, 2124, 2126, 2128, 2130,

        // RollerA / Page 2
        2132, 2134, 2136, 2138, 2140,
        2142, 2144, 2146, 2148, 2150,

        // RollerB / Page 2
        2152, 2154, 2156, 2158, 2160,
        2162, 2164, 2166, 2168, 2170,

        // RollerA / Page 3
        2172, 2174, 2176, 2178
    ];

    private const int CommandTitanId = 2052;

    private static readonly int PollingIntervalMs =
        ReadSetting("TITAN_POLL_INTERVAL_MS", 300);

    private static readonly int RequestSpacingMs =
        ReadSetting("TITAN_REQUEST_SPACING_MS", 10);

    private static readonly int MaximumAgeMs =
        ReadSetting("TITAN_MAXIMUM_AGE_MS", 1000);

    private static readonly RuntimeInvalidationMode
    InvalidationMode =
        Environment.GetEnvironmentVariable(
            "TITAN_TARGETED_INVALIDATION") == "1"
                ? RuntimeInvalidationMode.Targeted
                : RuntimeInvalidationMode.Conservative;


    private static int ReadSetting(string name, int fallback)
    {
        string? value = Environment.GetEnvironmentVariable(name);

        if (value is null)
            return fallback;

        if (!int.TryParse(value, out int result) || result <= 0)
        {
            throw new ArgumentException(
                $"Invalid benchmark setting: {name}={value}");
        }

        return result;
    }

    private const int MeasurementDurationSeconds = 20;
    private const int SampleIntervalMs = 50;

    public RealTitanLivePlaybackTests(
        ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0, 0, true)]
    [InlineData(10, 1, false)]
    [InlineData(10, 1, true)]
    [InlineData(20, 2, false)]
    [InlineData(20, 2, true)]
    [InlineData(32, 4, false)]
    [InlineData(32, 4, true)]
    [InlineData(64, 7, false)]
    [InlineData(64, 7, true)]
    public async Task MeasureRealTitanPerformance(
        int playbackCount,
        int expectedPages,
        bool concurrent)
    {
        if (Environment.GetEnvironmentVariable(
                "TITAN_LIVE_TESTS") != "1")
        {
            _output.WriteLine(
                "Live Titan tests are disabled.");

            return;
        }

        string? requestedInterval =
            Environment.GetEnvironmentVariable(
                "TITAN_POLL_INTERVAL_MS");

        if (requestedInterval is not null)
        {
            Assert.Equal(
                int.Parse(requestedInterval),
                PollingIntervalMs);
        }

        string? requestedSpacing =
            Environment.GetEnvironmentVariable(
                "TITAN_REQUEST_SPACING_MS");

        if (requestedSpacing is not null)
        {
            Assert.Equal(
                int.Parse(requestedSpacing),
                RequestSpacingMs);
        }

        bool enableCommands =
            Environment.GetEnvironmentVariable(
                "TITAN_LIVE_COMMANDS") == "1";

        int[] monitoredIds = TitanIds
            .Take(playbackCount)
            .ToArray();

        await using var titan = new Titan(
            IPAddress.Loopback,
            4430,

            localInterfaceAddress: IPAddress.Loopback,

            transportOptions: new TitanTransportOptions
            {
                EnableInteractiveEndpoint = false,
                UseProxy = false,

                QueryTimeout =
                    TimeSpan.FromSeconds(3),

                CommandTimeout =
                    TimeSpan.FromMilliseconds(500)
            },

            dispatcherOptions: new TitanDispatcherOptions
            {
                EnableConcurrentBackgroundQueries =
                    concurrent
            },

            stateOptions: new TitanStateOptions
            {
                LivePlaybackCacheCapacity = 4096,

                LivePlaybackMaximumAge =
                    TimeSpan.FromMilliseconds(MaximumAgeMs),

                RuntimeInvalidationMode = InvalidationMode,

                Polling = new TitanPollingOptions
                {
                    Enabled = true,

                    LivePlaybackInterval =
                        TimeSpan.FromMilliseconds(
                            PollingIntervalMs),

                    LiveLocationDiscoveryInterval =
                        TimeSpan.FromSeconds(5),

                    MinimumRequestSpacing =
                        TimeSpan.FromMilliseconds(
                            RequestSpacingMs),

                    SchedulerInterval =
                        TimeSpan.FromMilliseconds(10),

                    MaximumFailureBackoff =
                        TimeSpan.FromSeconds(5),

                    MaximumLiveSubscriptions = 128,
                    MaximumSubscriptions = 256
                }
            });

        var subscriptions = new List<IDisposable>();

        var commandHandle =
            HandleReference.FromTitanId(CommandTitanId);

        bool commandMayBeActive = false;

        try
        {
            titan.Start();

            // Verify the correct show is loaded.
            var handles = await titan.Handles.GetHandles(
                verbose: false,
                ordered: false);

            Assert.NotNull(handles);

            var availableIds = handles
                .Select(handle => handle.TitanId)
                .ToHashSet();

            var missingIds = TitanIds
                .Where(id => !availableIds.Contains(id))
                .ToArray();

            Assert.True(
                missingIds.Length == 0,
                $"Missing Titan IDs: " +
                $"{string.Join(", ", missingIds)}");

            // Measure time to populate the live state cache.
            var warmup = Stopwatch.StartNew();

            foreach (int id in monitoredIds)
            {
                subscriptions.Add(
                    titan.Polling.WatchLivePlayback(id));
            }

            using var warmupTimeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(30));

            while (monitoredIds.Any(id =>
                titan.State.GetLivePlayback(id) is null))
            {
                if (warmupTimeout.IsCancellationRequested)
                {
                    var unavailable = monitoredIds
                        .Where(id =>
                            titan.State.GetLivePlayback(id)
                                is null);

                    Assert.Fail(
                        "Warmup timed out. Missing snapshots: " +
                        string.Join(", ", unavailable));
                }

                await Task.Delay(50);
            }

            warmup.Stop();

            Assert.Equal(
                playbackCount,
                titan.Polling.ActiveLiveSubscriptions);

            Assert.Equal(
                expectedPages,
                titan.Polling.ActiveLivePages);

            Assert.False(titan.Polling.LivePlanPending);

            // Measurement collections.
            var commandLatencies = new List<double>();

            var refreshIntervals = new List<double>();

            var cacheAges = new List<double>();

            var lastObserved = new Dictionary<
                int, (long Revision, long Timestamp)>();

            long freshObservations = 0;
            long staleObservations = 0;
            long missingObservations = 0;

            long invalidatedObservations = 0;
            long ageExpiredObservations = 0;

            var staleObservationsById =
                new Dictionary<int, long>();

            long initialPollingSuccesses =
                titan.Diagnostics.PollingSuccesses;

            long initialPollingFailures =
                titan.Diagnostics.PollingFailures;

            long initialPollingDeferrals =
                titan.Diagnostics.PollingDeferrals;

            long initialCommandFailures =
                titan.Diagnostics.FailedCommands;

            int commandCount = 0;
            int commandExceptions = 0;

            var initialCacheStatistics = titan.State.GetLivePlaybackRefreshStatistics();

            var measurement = Stopwatch.StartNew();

            TimeSpan nextCommand = TimeSpan.Zero;

            while (measurement.Elapsed <
                TimeSpan.FromSeconds(
                    MeasurementDurationSeconds))
            {
                // Sample every subscribed playback.
                foreach (int id in monitoredIds)
                {
                    var status =
                        titan.State.GetLivePlaybackStatus(
                            id, out var entry);

                    switch (status)
                    {
                        case CacheStatus.Fresh:
                            freshObservations++;
                            break;

                        case CacheStatus.Stale:
                        {
                            staleObservations++;

                            if (entry?.Invalidated == true)
                            {
                                invalidatedObservations++;
                            }
                            else
                            {
                                ageExpiredObservations++;
                            }

                            staleObservationsById.TryGetValue(
                                id, out long count);

                            staleObservationsById[id] = count + 1;

                            break;
                        }

                        case CacheStatus.Missing:
                            missingObservations++;
                            break;
                    }

                    if (entry is null)
                        continue;

                    cacheAges.Add(
                        Stopwatch.GetElapsedTime(
                            entry.Timestamp)
                            .TotalMilliseconds);

                    if (lastObserved.TryGetValue(
                        id, out var previous))
                    {
                        if (entry.Revision !=
                            previous.Revision)
                        {
                            double interval =
                                Stopwatch.GetElapsedTime(
                                    previous.Timestamp,
                                    entry.Timestamp)
                                    .TotalMilliseconds;

                            if (interval > 0)
                            {
                                refreshIntervals.Add(
                                    interval);
                            }
                        }
                    }

                    lastObserved[id] =
                        (entry.Revision, entry.Timestamp);
                }

                // Optional command contention workload.
                if (enableCommands &&
                    measurement.Elapsed >= nextCommand)
                {
                    try
                    {
                        commandMayBeActive = true;

                        long start =
                            Stopwatch.GetTimestamp();

                        await titan.Playbacks.Fire(
                            commandHandle);

                        commandLatencies.Add(
                            Stopwatch.GetElapsedTime(start)
                                .TotalMilliseconds);

                        commandCount++;

                        await Task.Delay(100);

                        start = Stopwatch.GetTimestamp();

                        await titan.Playbacks.Kill(
                            commandHandle);

                        commandLatencies.Add(
                            Stopwatch.GetElapsedTime(start)
                                .TotalMilliseconds);

                        commandCount++;

                        commandMayBeActive = false;
                    }
                    catch (Exception ex)
                    {
                        commandExceptions++;

                        _output.WriteLine(
                            $"Command error: {ex.Message}");

                        // Stop the command workload.
                        // The finally block attempts cleanup.
                        enableCommands = false;
                    }

                    nextCommand =
                        measurement.Elapsed +
                        TimeSpan.FromMilliseconds(500);
                }

                await Task.Delay(SampleIntervalMs);
            }

            measurement.Stop();

            long totalObservations =
                freshObservations +
                staleObservations +
                missingObservations;

            long pollingSuccesses =
                titan.Diagnostics.PollingSuccesses -
                initialPollingSuccesses;

            long pollingFailures =
                titan.Diagnostics.PollingFailures -
                initialPollingFailures;

            long pollingDeferrals =
                titan.Diagnostics.PollingDeferrals -
                initialPollingDeferrals;

            var finalCacheStatistics =
                titan.State.GetLivePlaybackRefreshStatistics();

            long accepted =
                finalCacheStatistics.Accepted -
                initialCacheStatistics.Accepted;

            long rejectedGeneration =
                finalCacheStatistics.RejectedGeneration -
                initialCacheStatistics.RejectedGeneration;

            long rejectedSequence =
                finalCacheStatistics.RejectedSequence -
                initialCacheStatistics.RejectedSequence;

            long total =
                accepted +
                rejectedGeneration +
                rejectedSequence;

            // Output results.
            _output.WriteLine(
                "====================================");

            _output.WriteLine(
                "REAL TITAN PERFORMANCE RESULTS");

            _output.WriteLine(
                "====================================");

            _output.WriteLine(
                $"Endpoint: {titan.Address}:{titan.Port}");

            _output.WriteLine(
                $"Monitored playbacks: {playbackCount}");

            _output.WriteLine(
                $"Expected pages: {expectedPages}");

            _output.WriteLine(
                $"Actual pages: " +
                $"{titan.Polling.ActiveLivePages}");

            _output.WriteLine(
                $"Concurrent background: {concurrent}");

            _output.WriteLine(
                $"Actual concurrent configuration: " +
                $"{titan.ConcurrentBackgroundEnabled}");

            _output.WriteLine(
                $"Polling target: {PollingIntervalMs} ms");

            _output.WriteLine(
                $"Request spacing: {RequestSpacingMs} ms");

            _output.WriteLine(
                $"Freshness threshold: {MaximumAgeMs} ms");

            _output.WriteLine(
                $"Warmup: {warmup.Elapsed.TotalMilliseconds:F2} ms");

            _output.WriteLine(
                $"Measurement duration: " +
                $"{measurement.Elapsed.TotalSeconds:F2} s");

            _output.WriteLine("");
            _output.WriteLine("POLLING");

            _output.WriteLine(
                $"Successful polling operations: " +
                $"{pollingSuccesses}");

            _output.WriteLine(
                $"Polling failures: {pollingFailures}");

            _output.WriteLine(
                $"Polling deferrals: {pollingDeferrals}");

            _output.WriteLine(
                $"Successful polls/sec: " +
                $"{pollingSuccesses /
                    measurement.Elapsed.TotalSeconds:F2}");

            _output.WriteLine("");
            _output.WriteLine("CACHE FRESHNESS");

            _output.WriteLine(
                $"Total observations: {totalObservations}");

            _output.WriteLine(
                $"Fresh observations: {freshObservations}");

            _output.WriteLine(
                $"Stale observations: {staleObservations}");

            _output.WriteLine(
                $"Missing observations: {missingObservations}");

            if (totalObservations > 0)
            {
                _output.WriteLine(
                    $"Fresh percentage: " +
                    $"{100d * freshObservations /
                        totalObservations:F2}%");

                _output.WriteLine(
                    $"Stale percentage: " +
                    $"{100d * staleObservations /
                        totalObservations:F2}%");

                _output.WriteLine(
                    $"Missing percentage: " +
                    $"{100d * missingObservations /
                        totalObservations:F2}%");
            }

            _output.WriteLine("");
            _output.WriteLine("CACHE CONSISTENCY");

            _output.WriteLine(
                $"Invalidation mode: {InvalidationMode}");

            _output.WriteLine(
                $"Accepted refreshes: {accepted}");

            _output.WriteLine(
                $"Rejected generation: {rejectedGeneration}");

            _output.WriteLine(
                $"Rejected sequence: {rejectedSequence}");

            _output.WriteLine(
                $"Cache acceptance: " +
                $"{(total == 0 ? 0 : accepted * 100d / total):F3}%");

            _output.WriteLine("");
            _output.WriteLine("STALE STATE ANALYSIS");

            _output.WriteLine(
                $"Explicitly invalidated: {invalidatedObservations}");

            _output.WriteLine(
                $"Age-expired observations: {ageExpiredObservations}");

            _output.WriteLine(
                $"Distinct stale playbacks: {staleObservationsById.Count}");

            foreach (var pair in staleObservationsById
                .OrderByDescending(pair => pair.Value))
            {
                _output.WriteLine(
                    $"Titan ID {pair.Key}: " +
                    $"{pair.Value} stale observations");
            }

            WriteStatistics(
                "OBSERVED CACHE AGE",
                cacheAges);

            WriteStatistics(
                "OBSERVED REFRESH INTERVAL",
                refreshIntervals);

            _output.WriteLine("");
            _output.WriteLine("CONTROL COMMANDS");

            _output.WriteLine(
                $"Completed commands: {commandCount}");

            _output.WriteLine(
                $"Command exceptions: {commandExceptions}");

            _output.WriteLine(
                $"Diagnostic failures: " +
                $"{titan.Diagnostics.FailedCommands -
                    initialCommandFailures}");

            WriteStatistics(
                "COMMAND COMPLETION LATENCY",
                commandLatencies);


            _output.WriteLine("");
            _output.WriteLine("FINAL STATE");

            foreach (int id in monitoredIds)
            {
                var status =
                    titan.State.GetLivePlaybackStatus(
                        id, out var entry);

                _output.WriteLine(
                    $"Titan ID {id} | " +
                    $"Status: {status} | " +
                    $"Level: {entry?.Value.Level:P1}");
            }

            Assert.Equal(
                expectedPages,
                titan.Polling.ActiveLivePages);

            Assert.Equal(0, commandExceptions);
        }
        finally
        {
            foreach (var subscription in subscriptions)
            {
                subscription.Dispose();
            }

            if (commandMayBeActive)
            {
                try
                {
                    await titan.Playbacks.Kill(
                        commandHandle);

                    _output.WriteLine(
                        "Cleanup Kill command completed.");
                }
                catch (Exception ex)
                {
                    _output.WriteLine(
                        "WARNING: Cleanup command failed. " +
                        "Check the playback manually. " +
                        ex.Message);
                }
            }

            Assert.Equal(
                0, titan.Polling.ActiveLiveSubscriptions);

            Assert.Equal(
                0, titan.Polling.ActiveLivePages);

            Assert.Equal(
                0, titan.Polling.ActiveRegistrations);
        }
    }

    private void WriteStatistics(
        string title,
        List<double> samples)
    {
        _output.WriteLine("");
        _output.WriteLine(title);

        if (samples.Count == 0)
        {
            _output.WriteLine("No samples collected.");
            return;
        }

        samples.Sort();

        double mean = samples.Average();

        double variance = samples.Average(
            sample => Math.Pow(sample - mean, 2));

        _output.WriteLine(
            $"Samples: {samples.Count}");

        _output.WriteLine(
            $"Mean: {mean:F3} ms");

        _output.WriteLine(
            $"Standard deviation: {Math.Sqrt(variance):F3} ms");

        _output.WriteLine(
            $"Min: {samples.First():F3} ms");

        _output.WriteLine(
            $"P50: {Percentile(samples, 0.50):F3} ms");

        _output.WriteLine(
            $"P95: {Percentile(samples, 0.95):F3} ms");

        _output.WriteLine(
            $"P99: {Percentile(samples, 0.99):F3} ms");

        _output.WriteLine(
            $"Max: {samples.Last():F3} ms");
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

[CollectionDefinition(
    "Real Titan",
    DisableParallelization = true)]
public class RealTitanTestCollection
{
}