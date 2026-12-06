using Xunit;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Diagnostics;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TimingHandlerEndpointTests
{

    [Fact]
    public async Task SendAsync_NormalEndpoint_RecordsNormalMeasurement()
    {
        var diagnostics = new TitanDiagnostics();
        using var timing = new TimingHandler(diagnostics, TitanEndpoint.Normal) { InnerHandler = new FakeHttpHandler() };
        using var http = new HttpClient(timing) { BaseAddress = new Uri("http://titan.invalid/") };
        using var response = await http.GetAsync("test").WaitAsync(Limit);
        var sample = Assert.Single(diagnostics.GetHttpMeasurements());
        Assert.Equal(TitanEndpoint.Normal, sample.Endpoint);
        Assert.True(sample.ResponseReceived);
        Assert.Equal(200, sample.StatusCode);
    }

    [Fact]
    public async Task SendAsync_InteractiveEndpoint_RecordsInteractiveMeasurement()
    {
        var diagnostics = new TitanDiagnostics();
        using var timing = new TimingHandler(diagnostics, TitanEndpoint.Interactive) { InnerHandler = new FakeHttpHandler() };
        using var http = new HttpClient(timing) { BaseAddress = new Uri("http://titan.invalid/") };
        using var response = await http.GetAsync("test").WaitAsync(Limit);
        var sample = Assert.Single(diagnostics.GetHttpMeasurements());
        Assert.Equal(TitanEndpoint.Interactive, sample.Endpoint);
        Assert.True(sample.ResponseReceived);
        Assert.Equal(200, sample.StatusCode);
    }

    [Fact]
    public async Task SendAsync_FailedRequest_RecordsFailure()
    {
        var diagnostics = new TitanDiagnostics();
        using var timing = new TimingHandler(diagnostics) { InnerHandler = new FakeHttpHandler { Respond = (_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("Test")) } };
        using var http = new HttpClient(timing) { BaseAddress = new Uri("http://titan.invalid/") };
        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync("test").WaitAsync(Limit));
        var sample = Assert.Single(diagnostics.GetHttpMeasurements());
        Assert.False(sample.ResponseReceived);
        Assert.Null(sample.StatusCode);
    }

}
