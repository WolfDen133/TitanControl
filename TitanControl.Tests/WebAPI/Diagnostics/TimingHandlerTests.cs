using Xunit;
using System.Net;
using System.Text.Json;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Diagnostics;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TimingHandlerTests
{
    [Fact] public async Task SendAsync_Success_RecordsSample() {var diagnostics=new TitanDiagnostics();using var timing=new TimingHandler(diagnostics){InnerHandler=new FakeHttpHandler()};using var http=new HttpClient(timing){BaseAddress=new Uri("http://titan.invalid/")};using var response=await http.GetAsync("test").WaitAsync(Limit);Assert.True(response.IsSuccessStatusCode);Assert.Equal(1,diagnostics.GetHttpLatency().SampleCount);}
}
