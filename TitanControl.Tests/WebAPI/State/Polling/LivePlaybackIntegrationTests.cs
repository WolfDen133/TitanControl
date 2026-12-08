using System.Net;
using TitanControl.WebAPI;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Dispatching;
using Xunit;

namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class LivePlaybackIntegrationTests
{
    private static readonly TimeSpan Limit =
        TimeSpan.FromSeconds(10);

    private static Titan Create(
        SimulatedLivePlaybackDesk desk,
        bool concurrent = false)
    {
        return new Titan(
            IPAddress.Loopback,
            desk.Port,
            localInterfaceAddress: IPAddress.Loopback,

            transportOptions: new TitanTransportOptions
            {
                EnableInteractiveEndpoint = false,
                UseProxy = false,

                QueryTimeout =
                    TimeSpan.FromSeconds(2)
            },

            dispatcherOptions: new TitanDispatcherOptions
            {
                EnableConcurrentBackgroundQueries =
                    concurrent
            },

            stateOptions: new TitanStateOptions
            {
                LivePlaybackMaximumAge =
                    TimeSpan.FromMilliseconds(500),

                Polling = new TitanPollingOptions
                {
                    Enabled = true,

                    LivePlaybackInterval =
                        TimeSpan.FromMilliseconds(50),

                    LiveLocationDiscoveryInterval =
                        TimeSpan.FromMilliseconds(200),

                    SchedulerInterval =
                        TimeSpan.FromMilliseconds(10),

                    MinimumRequestSpacing =
                        TimeSpan.FromMilliseconds(10),

                    MaximumFailureBackoff =
                        TimeSpan.FromMilliseconds(500)
                }
            });
    }

    private static async Task Until(Func<bool> condition)
    {
        using var cancellation =
            new CancellationTokenSource(Limit);

        while (!condition())
        {
            await Task.Delay(
                10,
                cancellation.Token);
        }
    }

    private static bool HasLevel(
        Titan titan,
        int titanId,
        float level)
    {
        return titan.State.GetLivePlaybackStatus(
                   titanId, out var entry)
                   == CacheStatus.Fresh &&
               entry!.Value.Level.Equals(level);
    }

    [Fact]
    public async Task WatchLivePlayback_PopulatesCache()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, level: 0.75f);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.75f));

        Assert.True(desk.DiscoveryRequestCount > 0);
        Assert.True(desk.VerboseRequestCount > 0);

        Assert.Equal(1, titan.Polling.ActiveLivePages);
    }

    [Fact]
    public async Task ChangedLevel_RefreshesCachedSnapshot()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, level: 0.25f);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.25f));

        desk.SetLevel(2754, 0.8f);

        await Until(() => HasLevel(titan, 2754, 0.8f));
    }

    [Fact]
    public async Task MultiplePlaybacks_ShareOnePage()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, index: 0);
        desk.AddPlayback(2755, index: 1);
        desk.AddPlayback(2756, index: 2);

        await using var titan = Create(desk);

        using var first =
            titan.Polling.WatchLivePlayback(2754);

        using var second =
            titan.Polling.WatchLivePlayback(2755);

        using var third =
            titan.Polling.WatchLivePlayback(2756);

        titan.Start();

        await Until(() =>
            HasLevel(titan, 2754, 0.5f) &&
            HasLevel(titan, 2755, 0.5f) &&
            HasLevel(titan, 2756, 0.5f));

        Assert.Equal(3, titan.Polling.ActiveLiveSubscriptions);
        Assert.Equal(1, titan.Polling.ActiveLivePages);

        // Discovery plus one verbose page registration.
        Assert.Equal(2, titan.Polling.ActiveRegistrations);

        Assert.Single(
            desk.Requests
                .Where(request =>
                    request.Path.Contains("verbose=true"))
                .Select(request => request.Path)
                .Distinct());
    }

    [Fact]
    public async Task MultiplePages_RefreshIndependently()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, page: 0);
        desk.AddPlayback(2755, page: 1);

        await using var titan = Create(desk);

        using var first =
            titan.Polling.WatchLivePlayback(2754);

        using var second =
            titan.Polling.WatchLivePlayback(2755);

        titan.Start();

        await Until(() =>
            HasLevel(titan, 2754, 0.5f) &&
            HasLevel(titan, 2755, 0.5f));

        Assert.Equal(2, titan.Polling.ActiveLivePages);

        Assert.Contains(desk.Requests,
            request => request.Path ==
                "/titan/handles/RollerA/0?verbose=true");

        Assert.Contains(desk.Requests,
            request => request.Path ==
                "/titan/handles/RollerA/1?verbose=true");
    }

    [Fact]
    public async Task RelocatedPlayback_ContinuesRefreshing()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, page: 0);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.5f));

        desk.MovePlayback(2754, page: 3);
        desk.SetLevel(2754, 0.9f);

        await Until(() => HasLevel(titan, 2754, 0.9f));

        Assert.Contains(desk.Requests,
            request => request.Path ==
                "/titan/handles/RollerA/3?verbose=true");

        Assert.Equal(1, titan.Polling.ActiveLivePages);
        Assert.Equal(1, titan.Polling.ActiveLiveSubscriptions);
    }

    [Fact]
    public async Task FailedRefresh_RecoversAutomatically()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.5f));

        long failures = titan.Diagnostics.PollingFailures;

        desk.FailNextVerboseRequest();

        await Until(() =>
            titan.Diagnostics.PollingFailures > failures);

        desk.SetLevel(2754, 0.9f);

        await Until(() => HasLevel(titan, 2754, 0.9f));
    }

    [Fact]
    public async Task RemovedPlayback_BecomesStaleNotZero()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754, level: 0.75f);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.75f));

        desk.RemovePlayback(2754);

        await Until(() =>
            titan.Polling.ActiveLivePages == 0 &&
            titan.State.GetLivePlaybackStatus(
                2754, out _) == CacheStatus.Stale);

        Assert.Equal(
            0.75f,
            titan.State.GetLivePlayback(2754)!.Level);

        Assert.Equal(1, titan.Polling.ActiveLiveSubscriptions);
    }

    [Fact]
    public async Task RemovedPlayback_ReappearsAndRecovers()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754);

        await using var titan = Create(desk);

        using var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.5f));

        desk.RemovePlayback(2754);

        await Until(() =>
            titan.Polling.ActiveLivePages == 0);

        desk.AddPlayback(
            2754, page: 5, level: 0.8f);

        await Until(() => HasLevel(titan, 2754, 0.8f));

        Assert.Equal(1, titan.Polling.ActiveLivePages);
    }

    [Fact]
    public async Task LastSubscriptionDisposed_ReleasesPolling()
    {
        await using var desk =
            new SimulatedLivePlaybackDesk();

        desk.AddPlayback(2754);

        await using var titan = Create(desk);

        var subscription =
            titan.Polling.WatchLivePlayback(2754);

        titan.Start();

        await Until(() => HasLevel(titan, 2754, 0.5f));

        subscription.Dispose();

        Assert.Equal(0, titan.Polling.ActiveLiveSubscriptions);
        Assert.Equal(0, titan.Polling.ActiveLivePages);
        Assert.Equal(0, titan.Polling.ActiveRegistrations);

        // A request already dispatched may still finish.
        // Wait until previously dispatched work has settled.
        await Task.Delay(250);

        int count = desk.Requests.Count;

        await Task.Delay(300);

        Assert.Equal(count, desk.Requests.Count);
    }
}