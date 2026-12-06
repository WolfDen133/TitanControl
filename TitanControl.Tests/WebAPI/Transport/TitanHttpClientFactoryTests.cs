using Xunit;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Transport;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanHttpClientFactoryTests
{
    private static HttpClient Create(TitanEndpoint endpoint, int port) => TitanHttpClientFactory.Create(System.Net.IPAddress.Loopback, System.Net.IPAddress.Loopback, port, false, new TitanTransportOptions(), new TitanDiagnostics(), endpoint);

    [Fact]
    public void Create_NormalEndpoint_UsesCorrectPort()
    {
        using var http = Create(TitanEndpoint.Normal, 4430);
        Assert.Equal(4430, http.BaseAddress!.Port);
    }

    [Fact]
    public void Create_InteractiveEndpoint_UsesCorrectPort()
    {
        using var http = Create(TitanEndpoint.Interactive, 4431);
        Assert.Equal(4431, http.BaseAddress!.Port);
    }

    [Fact]
    public void Create_HttpClient_UsesHttpVersion11()
    {
        using var http = Create(TitanEndpoint.Normal, 4430);
        Assert.Equal(System.Net.HttpVersion.Version11, http.DefaultRequestVersion);
        Assert.Equal(HttpVersionPolicy.RequestVersionExact, http.DefaultVersionPolicy);
    }

    [Fact]
    public void Create_HttpClient_DisablesGlobalTimeout()
    {
        using var http = Create(TitanEndpoint.Normal, 4430);
        Assert.Equal(Timeout.InfiniteTimeSpan, http.Timeout);
    }

}
