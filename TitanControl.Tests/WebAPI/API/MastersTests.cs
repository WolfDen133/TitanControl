using Xunit;
using System.Net;
using System.Text.Json;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Queue.Continuous;

namespace TitanControl.Tests.WebAPI.API;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class MastersTests
{
    [Fact] public async Task Level_SendsExpectedEndpoint() {await using var h=new ApiHarness();var api=new Masters(h.Transport,h.Dispatcher);Assert.Equal(ContinuousUpdateResult.Sent,await api.Level(HandleReference.FromTitanId(42),0.5f).WaitAsync(Limit));var uri=Assert.Single(h.Handler.Requests).Uri;Assert.Equal("/titan/script/2/Masters/SetMaster",uri.AbsolutePath);Assert.Contains("value=0.5",uri.Query);}
    [Fact] public async Task GetBPM_FailedRead_AttemptsCleanup() {await using var h=new ApiHarness();h.Handler.Respond=(request,_)=>Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith("/BPM")?FakeHttpHandler.Json("{}",HttpStatusCode.InternalServerError):FakeHttpHandler.Json("{}"));var api=new Masters(h.Transport,h.Dispatcher);await Assert.ThrowsAsync<TitanHttpResponseException>(()=>api.GetBPM(HandleReference.FromTitanId(42),MasterTypes.BPM).WaitAsync(Limit));Assert.EndsWith("/ClearHandleOptionsFilter",h.Handler.Requests.Last().Uri.AbsolutePath);Assert.Equal(4,h.Handler.Requests.Count);}
}
