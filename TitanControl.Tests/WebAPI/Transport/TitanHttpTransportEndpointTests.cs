using Xunit;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Transport;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanHttpTransportEndpointTests
{
    private static HttpClient Client(FakeHttpHandler handler) => new(handler)
    { BaseAddress = new Uri("http://titan.invalid/"), Timeout = Timeout.InfiniteTimeSpan };

    [Fact]
    public async Task ExecuteCommandAsync_DefaultEndpoint_UsesNormalClient()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        await transport.ExecuteCommandAsync("test", default).WaitAsync(Limit);
        Assert.Single(normalHandler.Requests);
        Assert.Empty(interactiveHandler.Requests);
    }

    [Fact]
    public async Task ExecuteCommandAsync_InteractiveEndpoint_UsesInteractiveClient()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        await transport.ExecuteCommandAsync("test", default, endpoint: TitanEndpoint.Interactive).WaitAsync(Limit);
        Assert.Empty(normalHandler.Requests);
        Assert.Single(interactiveHandler.Requests);
    }

    [Fact]
    public async Task ExecuteCommandAsync_InteractiveFails_DoesNotFallback()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        interactiveHandler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("{}", System.Net.HttpStatusCode.ServiceUnavailable));
        await Assert.ThrowsAsync<TitanHttpResponseException>(() => transport.ExecuteCommandAsync("test", default, endpoint: TitanEndpoint.Interactive).WaitAsync(Limit));
        Assert.Single(interactiveHandler.Requests);
        Assert.Empty(normalHandler.Requests);
    }

    [Fact]
    public async Task GetJsonAsync_InteractiveEndpoint_UsesInteractiveClient()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        interactiveHandler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("42"));
        Assert.Equal(42, await transport.GetJsonAsync<int>("test", default, endpoint: TitanEndpoint.Interactive).WaitAsync(Limit));
        Assert.Empty(normalHandler.Requests);
        Assert.Single(interactiveHandler.Requests);
    }

    [Fact]
    public async Task ExecuteCommandAsync_InteractiveTimeout_ThrowsTimeoutException()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        interactiveHandler.Respond = async (_, token) => { await Task.Delay(Timeout.Infinite, token); return FakeHttpHandler.Json("{}"); };
        await Assert.ThrowsAsync<TitanRequestTimeoutException>(() => transport.ExecuteCommandAsync("test", default, timeout: TimeSpan.FromMilliseconds(100), endpoint: TitanEndpoint.Interactive).WaitAsync(Limit));
        Assert.Empty(normalHandler.Requests);
    }

    [Fact]
    public async Task PostJsonCommandAsync_InteractiveEndpoint_SendsJson()
    {
        var normalHandler = new FakeHttpHandler();
        var interactiveHandler = new FakeHttpHandler();
        using var normal = Client(normalHandler);
        using var interactive = Client(interactiveHandler);
        var transport = new TitanHttpTransport(normal, new(), new(), interactive);
        string? payload = null;
        interactiveHandler.Respond = async (request, token) => { payload = await request.Content!.ReadAsStringAsync(token); return FakeHttpHandler.Json("{}"); };
        await transport.PostJsonCommandAsync("test", new { level = 42 }, default, endpoint: TitanEndpoint.Interactive).WaitAsync(Limit);
        Assert.Equal(HttpMethod.Post, Assert.Single(interactiveHandler.Requests).Method);
        using var json = System.Text.Json.JsonDocument.Parse(payload!);
        Assert.Equal(42, json.RootElement.GetProperty("level").GetInt32());
        Assert.Empty(normalHandler.Requests);
    }

    [Fact]
    public async Task ExecuteCommandAsync_InteractiveNotConfigured_ThrowsException()
    {
        var handler = new FakeHttpHandler();
        using var normal = Client(handler);
        var transport = new TitanHttpTransport(normal, new(), new());
        var error = await Assert.ThrowsAsync<TitanEndpointUnavailableException>(() => transport.ExecuteCommandAsync("test", default, endpoint: TitanEndpoint.Interactive).WaitAsync(Limit));
        Assert.Equal(TitanEndpoint.Interactive, error.Endpoint);
        Assert.Empty(handler.Requests);
    }

}
