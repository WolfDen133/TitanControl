using Xunit;
using System.Net;
using TitanControl.WebAPI;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanPollingServiceTests
{
    private static Titan Create(bool enabled = true) => new(IPAddress.Loopback, 4430,
        stateOptions: new TitanStateOptions { Polling = new TitanPollingOptions { Enabled = enabled } });

    [Fact]
    public async Task WatchPlayback_DuplicateRegistration_SharesPolling()
    {
        await using var titan = Create();
        using var a = titan.Polling.WatchPlayback(100);
        using var b = titan.Polling.WatchPlayback(100);
        Assert.Equal(1, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task WatchHandles_DifferentPages_CreatesSeparateRegistrations()
    {
        await using var titan = Create();
        using var a = titan.Polling.WatchHandles("Playbacks", 0);
        using var b = titan.Polling.WatchHandles("Playbacks", 1);
        Assert.Equal(2, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task DisposeSubscription_LastConsumer_RemovesRegistration()
    {
        await using var titan = Create();
        var a = titan.Polling.WatchPlayback(100);
        a.Dispose();
        Assert.Equal(0, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task DisposeSubscription_OtherConsumers_RemainsRegistered()
    {
        await using var titan = Create();
        var a = titan.Polling.WatchPlayback(100);
        using var b = titan.Polling.WatchPlayback(100);
        a.Dispose();
        Assert.Equal(1, titan.Polling.ActiveRegistrations);
        a.Dispose();
        Assert.Equal(1, titan.Polling.ActiveRegistrations);
        b.Dispose();
        Assert.Equal(0, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task WatchPlayback_PollingDisabled_ThrowsException()
    {
        await using var titan = Create(false);
        Assert.Throws<InvalidOperationException>(() => titan.Polling.WatchPlayback(100));
    }

    [Fact]
    public async Task WatchHandles_InteractiveEndpoint_ThrowsException()
    {
        await using var titan = Create();
        Assert.Throws<NotSupportedException>(() => titan.Polling.WatchHandles(endpoint: TitanEndpoint.Interactive));
    }
}
