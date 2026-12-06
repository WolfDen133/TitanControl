using Xunit;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Diagnostics;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanDiagnosticsEndpointTests
{

    [Fact]
    public void GetHttpLatency_NormalEndpoint_ExcludesInteractiveSamples()
    {
        var d = new TitanDiagnostics();
        d.RecordHttpRequest(new(TitanEndpoint.Normal, TimeSpan.FromMilliseconds(10), 200, true));
        d.RecordHttpRequest(new(TitanEndpoint.Interactive, TimeSpan.FromMilliseconds(50), 200, true));
        d.RecordHttpRequest(new(TitanEndpoint.Normal, TimeSpan.FromMilliseconds(999), 500, true));
        var snapshot = d.GetHttpLatency(TitanEndpoint.Normal);
        Assert.Equal(1, snapshot.SampleCount);
        Assert.Equal(10d, snapshot.AverageMs, 6);
    }

    [Fact]
    public void GetHttpLatency_InteractiveEndpoint_ExcludesNormalSamples()
    {
        var d = new TitanDiagnostics();
        d.RecordHttpRequest(new(TitanEndpoint.Normal, TimeSpan.FromMilliseconds(10), 200, true));
        d.RecordHttpRequest(new(TitanEndpoint.Interactive, TimeSpan.FromMilliseconds(50), 200, true));
        d.RecordHttpRequest(new(TitanEndpoint.Interactive, TimeSpan.FromMilliseconds(999), 500, true));
        var snapshot = d.GetHttpLatency(TitanEndpoint.Interactive);
        Assert.Equal(1, snapshot.SampleCount);
        Assert.Equal(50d, snapshot.AverageMs, 6);
    }

    [Fact]
    public void RecordConnectionCreated_IncrementsCorrectCounter()
    {
        var d = new TitanDiagnostics();
        d.RecordConnectionCreated(TitanEndpoint.Normal);
        d.RecordConnectionCreated(TitanEndpoint.Normal);
        d.RecordConnectionCreated(TitanEndpoint.Interactive);
        Assert.Equal(2L, d.NormalConnectionsCreated);
        Assert.Equal(1L, d.InteractiveConnectionsCreated);
    }

}
