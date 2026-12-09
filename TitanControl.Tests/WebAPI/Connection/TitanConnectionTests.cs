using System.Net;
using TitanControl.Tests.WebAPI.State.Polling;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Connection;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
using Xunit;

namespace TitanControl.Tests.WebAPI.Connection;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class TitanConnectionTests
{
    private const string DeviceJson = """
        {
            "id": "test-console",
            "serial": 12345,
            "computerName": "TestTitan",
            "legend": "Test Console"
        }
        """;

    private static Titan Create(
        LoopbackPollingServer server)
    {
        return new Titan(
            IPAddress.Loopback,
            server.Port,
            localInterfaceAddress: IPAddress.Loopback,

            transportOptions: new TitanTransportOptions
            {
                UseProxy = false,
                EnableInteractiveEndpoint = false
            },

            stateOptions: new TitanStateOptions
            {
                Polling = new TitanPollingOptions
                {
                    Enabled = true,

                    ConnectionCheckInterval =
                        TimeSpan.FromMilliseconds(50),

                    SchedulerInterval =
                        TimeSpan.FromMilliseconds(10),

                    MinimumRequestSpacing =
                        TimeSpan.FromMilliseconds(10),

                    MaximumFailureBackoff =
                        TimeSpan.FromMilliseconds(200)
                }
            });
    }

    private static async Task Until(
        Func<bool> condition)
    {
        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(5));

        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    [Fact]
    public async Task ValidResponse_ReportsConnected()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((200, DeviceJson))
            };

        await using var titan = Create(server);

        titan.Start();

        var result = await titan.CheckConnectionAsync();

        Assert.True(result.IsConnected);
        Assert.NotNull(titan.ConnectedDevice);

        Assert.Equal(
            "test-console",
            titan.ConnectedDevice!.Id);
    }

    [Fact]
    public async Task NullResponse_ReportsInvalidResponse()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((200, "null"))
            };

        await using var titan = Create(server);

        titan.Start();

        var result = await titan.CheckConnectionAsync();

        Assert.Equal(
            TitanConnectionStatus.InvalidResponse,
            result.Status);

        Assert.Null(titan.ConnectedDevice);
    }

    [Fact]
    public async Task MalformedJson_ReportsInvalidResponse()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((200, "{invalid"))
            };

        await using var titan = Create(server);

        titan.Start();

        var result = await titan.CheckConnectionAsync();

        Assert.Equal(
            TitanConnectionStatus.InvalidResponse,
            result.Status);
    }

    [Fact]
    public async Task HttpFailure_ReportsUnavailable()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((503, "{}"))
            };

        await using var titan = Create(server);

        titan.Start();

        var result = await titan.CheckConnectionAsync();

        Assert.False(result.IsConnected);

        Assert.Equal(
            TitanConnectionStatus.HttpError,
            result.Status);

        Assert.Equal(503, result.HttpStatusCode);
    }

    [Fact]
    public async Task ConnectionMonitor_RecoversAutomatically()
    {
        int available = 1;

        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult(
                        Volatile.Read(ref available) == 1
                            ? (200, DeviceJson)
                            : (503, "{}"))
            };

        await using var titan = Create(server);

        using var monitor =
            titan.Polling.WatchConnection();

        titan.Start();

        await Until(() =>
            titan.LastConnectionResult.IsConnected);

        Volatile.Write(ref available, 0);

        await Until(() =>
            titan.LastConnectionResult.Status ==
                TitanConnectionStatus.HttpError);

        Volatile.Write(ref available, 1);

        await Until(() =>
            titan.LastConnectionResult.IsConnected);

        Assert.Equal(
            1, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task ConnectionMonitors_ShareRegistration()
    {
        await using var server =
            new LoopbackPollingServer();

        await using var titan = Create(server);

        using var first =
            titan.Polling.WatchConnection();

        using var second =
            titan.Polling.WatchConnection();

        Assert.Equal(
            1, titan.Polling.ActiveRegistrations);
    }

    [Fact]
    public async Task ConnectionChange_PublishesNotification()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((200, DeviceJson))
            };

        await using var titan = Create(server);

        var signal =
            new TaskCompletionSource<
                TitanConnectionChangedEventArgs>(
                TaskCreationOptions
                    .RunContinuationsAsynchronously);

        titan.ConnectionChanged += (_, args) =>
            signal.TrySetResult(args);

        titan.Start();

        await titan.CheckConnectionAsync();

        var result = await signal.Task.WaitAsync(
            TimeSpan.FromSeconds(5));

        Assert.Equal(
            TitanConnectionStatus.Unknown,
            result.Previous.Status);

        Assert.True(result.Current.IsConnected);
    }

    [Fact]
    public async Task Dispose_StopsConnectionMonitoring()
    {
        await using var server =
            new LoopbackPollingServer
            {
                Respond = (_, _) =>
                    Task.FromResult((200, DeviceJson))
            };

        await using var titan = Create(server);

        using var monitor =
            titan.Polling.WatchConnection();

        titan.Start();

        await Until(() =>
            titan.LastConnectionResult.IsConnected);

        await titan.DisposeAsync();

        int requests = server.Requests.Count;

        await Task.Delay(250);

        Assert.Equal(
            requests, server.Requests.Count);

        Assert.Equal(
            0, titan.Polling.ActiveRegistrations);
    }
}