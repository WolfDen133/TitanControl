using Xunit;
using System.Net;
using System.Text.Json;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Transport;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanHttpTransportTests
{
    private static HttpClient Client(FakeHttpHandler handler)=>new(handler){BaseAddress=new Uri("http://titan.invalid/"),Timeout=Timeout.InfiniteTimeSpan};
    [Fact] public async Task ExecuteCommandAsync_Success_SendsGet() {using var handler=new FakeHttpHandler();using var http=Client(handler);var transport=new TitanHttpTransport(http,new(),new());await transport.ExecuteCommandAsync("test",default).WaitAsync(Limit);var request=Assert.Single(handler.Requests);Assert.Equal(HttpMethod.Get,request.Method);Assert.Equal("/test",request.Uri.AbsolutePath);}
    [Theory] [InlineData(404)] [InlineData(500)] public async Task ExecuteCommandAsync_HttpError_Throws(int status) {using var handler=new FakeHttpHandler{Respond=(_,_)=>Task.FromResult(FakeHttpHandler.Json("{}",(HttpStatusCode)status))};using var http=Client(handler);var diagnostics=new TitanDiagnostics();var transport=new TitanHttpTransport(http,new(),diagnostics);var error=await Assert.ThrowsAsync<TitanHttpResponseException>(()=>transport.ExecuteCommandAsync("test",default).WaitAsync(Limit));Assert.Equal((HttpStatusCode)status,error.StatusCode);Assert.Equal(1L,diagnostics.HttpFailures);}
    [Fact] public async Task ExecuteCommandAsync_Timeout_ThrowsDedicatedException() {using var handler=new FakeHttpHandler{Respond=async(_,token)=>{await Task.Delay(Timeout.Infinite,token);return FakeHttpHandler.Json("{}");}};using var http=Client(handler);var diagnostics=new TitanDiagnostics();var transport=new TitanHttpTransport(http,new(){CommandTimeout=TimeSpan.FromMilliseconds(50)},diagnostics);await Assert.ThrowsAsync<TitanRequestTimeoutException>(()=>transport.ExecuteCommandAsync("test",default).WaitAsync(Limit));Assert.Equal(1L,diagnostics.HttpTimeouts);}
    [Fact] public async Task ExecuteCommandAsync_CallerCancellation_IsNotTimeout() {using var handler=new FakeHttpHandler();using var http=Client(handler);using var cts=new CancellationTokenSource();var started=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);handler.Respond=async(_,token)=>{started.TrySetResult(true);await Task.Delay(Timeout.Infinite,token);return FakeHttpHandler.Json("{}");};var transport=new TitanHttpTransport(http,new(){CommandTimeout=TimeSpan.FromSeconds(10)},new());var task=transport.ExecuteCommandAsync("test",cts.Token);await started.Task.WaitAsync(Limit);cts.Cancel();await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>task.WaitAsync(Limit));}
    [Fact] public async Task GetJsonAsync_ValidJson_ReturnsValue() {using var handler=new FakeHttpHandler{Respond=(_,_)=>Task.FromResult(FakeHttpHandler.Json("42"))};using var http=Client(handler);var transport=new TitanHttpTransport(http,new(),new());Assert.Equal(42,await transport.GetJsonAsync<int>("test",default).WaitAsync(Limit));}
    [Fact] public async Task GetJsonAsync_InvalidJson_Throws() {using var handler=new FakeHttpHandler{Respond=(_,_)=>Task.FromResult(FakeHttpHandler.Json("not-json"))};using var http=Client(handler);var transport=new TitanHttpTransport(http,new(),new());await Assert.ThrowsAsync<JsonException>(()=>transport.GetJsonAsync<int>("test",default).WaitAsync(Limit));}
}
