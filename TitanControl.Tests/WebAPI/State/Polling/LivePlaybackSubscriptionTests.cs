using System.Net;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
using Xunit;

namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackSubscriptionTests
{
    private static Titan Create() =>
        new(IPAddress.Loopback, 4430,
            stateOptions: new TitanStateOptions
            {
                Polling = new TitanPollingOptions
                {
                    Enabled = false
                }
            });

    private static TitanPollingService CreatePolling(
        Titan titan,
        int maximumSubscriptions = 256,
        int maximumLiveSubscriptions = 128)
    {
        return new TitanPollingService(
            titan,
            new TitanPollingOptions
            {
                Enabled = true,
                MaximumSubscriptions = maximumSubscriptions,
                MaximumLiveSubscriptions = maximumLiveSubscriptions
            });
    }

    private static Handle Model(
        int titanId,
        int page = 0,
        int index = 0) => new()
        {
            TitanId = titanId,
            Location = new HandleLocation
            {
                Group = "RollerA",
                Page = page,
                Index = index
            }
        };

    [Fact]
    public async Task WatchLivePlayback_RegistersDiscovery()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var subscription =
            polling.WatchLivePlayback(2754);

        Assert.Equal(1, polling.ActiveLiveSubscriptions);
        Assert.Equal(1, polling.ActiveRegistrations);
        Assert.Equal(0, polling.ActiveLivePages);
        Assert.True(polling.LivePlanPending);
    }

    [Fact]
    public async Task DuplicateSubscriptions_ShareDiscovery()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var first =
            polling.WatchLivePlayback(2754);

        using var second =
            polling.WatchLivePlayback(2754);

        Assert.Equal(1, polling.ActiveLiveSubscriptions);
        Assert.Equal(1, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task Discovery_SamePage_SharesPolling()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var first =
            polling.WatchLivePlayback(2754);

        using var second =
            polling.WatchLivePlayback(2755);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [
                Model(2754),
                Model(2755, index: 1)
            ]);

        Assert.Equal(2, polling.ActiveLiveSubscriptions);
        Assert.Equal(1, polling.ActiveLivePages);

        // Discovery plus one live page.
        Assert.Equal(2, polling.ActiveRegistrations);

        Assert.False(polling.LivePlanPending);
    }

    [Fact]
    public async Task Discovery_DifferentPages_RegistersBoth()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var first =
            polling.WatchLivePlayback(2754);

        using var second =
            polling.WatchLivePlayback(2755);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [
                Model(2754, page: 0),
                Model(2755, page: 1)
            ]);

        Assert.Equal(2, polling.ActiveLivePages);

        // Discovery plus two live pages.
        Assert.Equal(3, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task Dispose_LastReference_RemovesAllRegistrations()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        var first = polling.WatchLivePlayback(2754);
        var second = polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754)]);

        first.Dispose();

        Assert.Equal(1, polling.ActiveLiveSubscriptions);
        Assert.Equal(1, polling.ActiveLivePages);

        second.Dispose();

        Assert.Equal(0, polling.ActiveLiveSubscriptions);
        Assert.Equal(0, polling.ActiveLivePages);
        Assert.Equal(0, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task DisposeSubscription_IsIdempotent()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        var first = polling.WatchLivePlayback(2754);
        using var second = polling.WatchLivePlayback(2754);

        first.Dispose();
        first.Dispose();

        Assert.Equal(1, polling.ActiveLiveSubscriptions);
    }

    [Fact]
    public async Task Discovery_RelocatedPlayback_ReplacesPage()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var subscription =
            polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754, page: 0)]);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754, page: 3)]);

        var page = Assert.Single(
            polling.GetRequiredLivePages([2754]));

        Assert.Equal(3, page.Page);
        Assert.Equal(1, polling.ActiveLivePages);
        Assert.Equal(2, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task Discovery_MissingPlayback_RetainsSubscription()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var subscription =
            polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754)]);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            []);

        Assert.Equal(1, polling.ActiveLiveSubscriptions);
        Assert.Equal(0, polling.ActiveLivePages);

        // Discovery remains active.
        Assert.Equal(1, polling.ActiveRegistrations);
        Assert.True(polling.LivePlanPending);
    }

    [Fact]
    public async Task Discovery_ReappearingPlayback_ResumesPolling()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var subscription =
            polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            []);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754, page: 2)]);

        Assert.Equal(1, polling.ActiveLivePages);
        Assert.Equal(2, polling.ActiveRegistrations);
        Assert.False(polling.LivePlanPending);
    }

    [Fact]
    public async Task ExistingVerboseWatcher_SharesLivePage()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        using var handles = polling.WatchHandles(
            "RollerA", 0, verbose: true);

        var live = polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754)]);

        Assert.Equal(2, polling.ActiveRegistrations);

        live.Dispose();

        // The explicit WatchHandles consumer remains.
        Assert.Equal(1, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task MaximumSubscriptions_RejectsAdditionalIds()
    {
        await using var titan = Create();

        await using var polling = CreatePolling(
            titan,
            maximumLiveSubscriptions: 1);

        using var first =
            polling.WatchLivePlayback(2754);

        // Duplicate subscription remains permitted.
        using var duplicate =
            polling.WatchLivePlayback(2754);

        Assert.Throws<InvalidOperationException>(
            () => polling.WatchLivePlayback(2755));
    }

    [Fact]
    public async Task PhysicalCapacityExceeded_PlanRemainsPending()
    {
        await using var titan = Create();

        await using var polling = CreatePolling(
            titan,
            maximumSubscriptions: 2);

        using var first =
            polling.WatchLivePlayback(2754);

        using var second =
            polling.WatchLivePlayback(2755);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [
                Model(2754, page: 0),
                Model(2755, page: 1)
            ]);

        Assert.Equal(2, polling.ActiveLiveSubscriptions);
        Assert.Equal(1, polling.ActiveLivePages);
        Assert.Equal(2, polling.ActiveRegistrations);
        Assert.True(polling.LivePlanPending);
    }

    [Fact]
    public async Task PhysicalCapacityAvailable_ReconcilesPendingPlan()
    {
        await using var titan = Create();

        await using var polling = CreatePolling(
            titan,
            maximumSubscriptions: 2);

        var first = polling.WatchLivePlayback(2754);

        using var second =
            polling.WatchLivePlayback(2755);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [
                Model(2754, page: 0),
                Model(2755, page: 1)
            ]);

        Assert.True(polling.LivePlanPending);

        first.Dispose();

        Assert.False(polling.LivePlanPending);
        Assert.Equal(1, polling.ActiveLivePages);

        Assert.Equal(1, Assert.Single(
            polling.GetRequiredLivePages([2755])).Page);
    }

    [Fact]
    public async Task Discovery_ObsoleteGeneration_IsIgnored()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        var subscription =
            polling.WatchLivePlayback(2754);

        subscription.Dispose();

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754)],
            generation: 0);

        Assert.Empty(
            polling.GetRequiredLivePages([2754]));

        Assert.Equal(0, polling.ActiveRegistrations);
    }

    [Fact]
    public async Task WatchLivePlayback_InteractiveEndpoint_Throws()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        Assert.Throws<NotSupportedException>(
            () => polling.WatchLivePlayback(
                2754,
                TitanEndpoint.Interactive));
    }

    [Fact]
    public async Task DisposeService_ReleasesSubscriptions()
    {
        await using var titan = Create();
        await using var polling = CreatePolling(titan);

        var subscription =
            polling.WatchLivePlayback(2754);

        polling.ApplyLiveDiscovery(
            TitanEndpoint.Normal,
            [Model(2754)]);

        await polling.DisposeAsync();

        Assert.Equal(0, polling.ActiveLiveSubscriptions);
        Assert.Equal(0, polling.ActiveLivePages);
        Assert.Equal(0, polling.ActiveRegistrations);

        // Disposal after the service has stopped must be safe.
        subscription.Dispose();
    }
}