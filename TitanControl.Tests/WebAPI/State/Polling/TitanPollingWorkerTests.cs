using Xunit;
using System.Net;
using System.Diagnostics;
using TitanControl.WebAPI;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Data;
namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class TitanPollingWorkerTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);
    private static TaskCompletionSource<bool> Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Titan Create(
        LoopbackPollingServer server,
        bool enabled = true,
        bool concurrent = false)
    {
        return new Titan(
            IPAddress.Loopback,
            server.Port,
            -1,
            false,
            IPAddress.Loopback,

            transportOptions: new TitanTransportOptions
            {
                EnableInteractiveEndpoint = false,
                UseProxy = false,

                QueryTimeout =
                    TimeSpan.FromSeconds(8),

                CommandTimeout =
                    TimeSpan.FromSeconds(8)
            },

            dispatcherOptions: new TitanDispatcherOptions
            {
                EnableConcurrentBackgroundQueries =
                    concurrent
            },

            stateOptions: new TitanStateOptions
            {
                Polling = Options(enabled)
            });
    }

    private static TitanPollingOptions Options(bool enabled = true) => new()
    {
        Enabled = enabled,
        PlaybackInterval = TimeSpan.FromMilliseconds(500),
        HandleInterval = TimeSpan.FromMilliseconds(500),
        SchedulerInterval = TimeSpan.FromMilliseconds(10),
        MinimumRequestSpacing = TimeSpan.FromMilliseconds(10),
        MaximumFailureBackoff = TimeSpan.FromSeconds(4),
        ControlQueuePressureThreshold = 2
    };

    private static async Task Until(Func<bool> condition)
    {
        using var cts = new CancellationTokenSource(Limit);
        while (!condition()) await Task.Delay(10, cts.Token);
    }

    [Fact]
    public async Task Refresh_Success_UpdatesCache()
    {
        await using var server = new LoopbackPollingServer();
        await using var titan = Create(server);
        using var watch = titan.Polling.WatchPlayback(100);
        titan.Start();
        await Until(() => titan.Diagnostics.PollingSuccesses > 0);
        Assert.Equal("Test", titan.State.GetPlayback(100)!.Legend);
        Assert.Contains(server.Requests, r => r.Path == "/titan/playback/100");
    }

    [Fact]
    public async Task Refresh_Failure_IncreasesBackoff()
    {
        await using var server = new LoopbackPollingServer();
        server.Respond = (_, _) => Task.FromResult((503, "{}"));
        await using var titan = Create(server);
        using var watch = titan.Polling.WatchPlayback(100);
        titan.Start();
        await Until(() => server.Requests.Count >= 3);
        var requests = server.Requests.ToArray();
        Assert.True(Stopwatch.GetElapsedTime(requests[0].Timestamp, requests[1].Timestamp) >= TimeSpan.FromMilliseconds(900));
        Assert.True(Stopwatch.GetElapsedTime(requests[1].Timestamp, requests[2].Timestamp) >= TimeSpan.FromMilliseconds(1900));
        Assert.True(titan.Diagnostics.PollingFailures >= 2);
    }

    [Fact]
    public async Task Refresh_AfterFailure_ResetsBackoff()
    {
        await using var server = new LoopbackPollingServer();
        int attempts = 0;
        server.Respond = (path, _) => Task.FromResult(Interlocked.Increment(ref attempts) == 1
            ? (503, "{}") : (200, LoopbackPollingServer.PlaybackJson(path)));
        await using var titan = Create(server);
        using var watch = titan.Polling.WatchPlayback(100);
        titan.Start();
        await Until(() => titan.Diagnostics.PollingSuccesses >= 2);
        var requests = server.Requests.ToArray();
        var failureGap = Stopwatch.GetElapsedTime(requests[0].Timestamp, requests[1].Timestamp);
        var successGap = Stopwatch.GetElapsedTime(requests[1].Timestamp, requests[2].Timestamp);
        Assert.True(failureGap >= TimeSpan.FromMilliseconds(900));
        Assert.True(successGap >= TimeSpan.FromMilliseconds(450));
        Assert.True(successGap < TimeSpan.FromMilliseconds(950), $"Success gap: {successGap}");
    }

    [Fact]
    public async Task Refresh_ConcurrentRegistrations_DoNotOverlap()
    {
        await using var server = new LoopbackPollingServer();
        var entered = Signal();
        var release = Signal();
        server.Respond = async (path, token) =>
        {
            entered.TrySetResult(true);
            await release.Task.WaitAsync(token);
            return (200, LoopbackPollingServer.PlaybackJson(path));
        };
        await using var titan = Create(server, concurrent: true);
        using var a = titan.Polling.WatchPlayback(100);
        using var b = titan.Polling.WatchPlayback(200);
        try
        {
            titan.Start();
            await entered.Task.WaitAsync(Limit);
            await Task.Delay(200);
            Assert.Single(server.Requests);
            Assert.Equal(0, titan.PendingBackgroundCommands);
            Assert.Equal(0, titan.PendingControlCommands);
        }
        finally { release.TrySetResult(true); }
        await Until(() => titan.State.GetPlayback(100) != null && titan.State.GetPlayback(200) != null);
    }

    [Fact]
    public async Task Polling_ControlQueueBusy_DefersRefresh()
    {
        await using var server = new LoopbackPollingServer();
        var entered = Signal();
        var release = Signal();
        server.Respond = async (path, token) =>
        {
            if (path.Contains("/script/"))
            {
                entered.TrySetResult(true);
                await release.Task.WaitAsync(token);
                return (200, "{}");
            }
            return (200, LoopbackPollingServer.PlaybackJson(path));
        };
        // Use an independently started polling worker so queue pressure is established first.
        await using var titan = Create(server, enabled: false, concurrent: true);
        await using var polling = new TitanPollingService(titan, Options());
        titan.Start();
        var handle = HandleReference.FromTitanId(100);
        Task? first = null, second = null, third = null;
        try
        {
            first = titan.Playbacks.Fire(handle);
            await entered.Task.WaitAsync(Limit);
            second = titan.Playbacks.Fire(handle);
            third = titan.Playbacks.Fire(handle);
            using var watch = polling.WatchPlayback(100);
            polling.Start();
            await Until(() => titan.Diagnostics.PollingDeferrals > 0);
            Assert.DoesNotContain(server.Requests, r => r.Path == "/titan/playback/100");
            release.TrySetResult(true);
            await Task.WhenAll(first, second, third).WaitAsync(Limit);
            await Until(() => titan.Diagnostics.PollingSuccesses > 0);
        }
        finally { release.TrySetResult(true); }
    }

    [Fact]
    public async Task DisposeAsync_ActivePolling_CancelsWorker()
    {
        await using var server = new LoopbackPollingServer();
        var entered = Signal();
        var release = Signal();
        server.Respond = async (path, token) =>
        {
            entered.TrySetResult(true);
            await release.Task.WaitAsync(token);
            return (200, LoopbackPollingServer.PlaybackJson(path));
        };
        await using var titan = Create(server);
        using var watch = titan.Polling.WatchPlayback(100);
        try
        {
            titan.Start();
            await entered.Task.WaitAsync(Limit);
            await titan.Polling.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(4));
            Assert.Equal(0, titan.Polling.ActiveRegistrations);
            Assert.Equal(0L, titan.Diagnostics.PollingSuccesses);
            Assert.Throws<ObjectDisposedException>(() => titan.Polling.WatchPlayback(200));
        }
        finally { release.TrySetResult(true); }
    }

    [Fact]
    public async Task LoopbackServer_DirectRequest_ReturnsSuccess()
    {
        await using var server = new LoopbackPollingServer();

        using var client = new HttpClient();

        using var response = await client.GetAsync(
            $"http://127.0.0.1:{server.Port}/titan/playback/100")
            .WaitAsync(Limit);

        response.EnsureSuccessStatusCode();

        Assert.Single(server.Requests);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("Test", body);
    }

    [Fact]
    public async Task LoopbackServer_TitanQuery_ReturnsPlayback()
    {
        await using var server = new LoopbackPollingServer();

        await using var titan = Create(
            server,
            enabled: false);

        titan.Start();

        var playback = await titan.Playbacks
            .GetPlayback(100, ordered: false)
            .WaitAsync(Limit);

        Assert.NotNull(playback);
        Assert.Equal("Test", playback.Legend);

        Assert.Single(server.Requests);

        Assert.NotNull(titan.State.GetPlayback(100));
    }
}
