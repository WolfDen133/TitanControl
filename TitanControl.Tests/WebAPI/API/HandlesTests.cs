using Xunit;
using TitanControl.WebAPI.State;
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
public class HandlesTests
{
    [Fact] public async Task GetHandles_EmptyResponse_ReturnsEmptyArray() {await using var h=new ApiHarness();h.Handler.Respond=(_,_)=>Task.FromResult(FakeHttpHandler.Json("[]"));var api=new Handles(h.Transport,h.Dispatcher,new TitanStateCache(new TitanStateOptions()));var result=await api.GetHandles().WaitAsync(Limit);Assert.NotNull(result);Assert.Empty(result);Assert.Equal("/titan/handles",Assert.Single(h.Handler.Requests).Uri.AbsolutePath);}

    [Fact]
    public async Task GetHandles_Success_UpdatesStateCache()
    {
        await using var h = new ApiHarness();
        var state = new TitanStateCache(new TitanStateOptions());
        var api = new Handles(h.Transport, h.Dispatcher, state);
        h.Handler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("[{\"titanId\":100,\"legend\":\"Test\",\"type\":\"cueHandle\"}]"));
        await api.GetHandles().WaitAsync(Limit);
        Assert.Equal("Test", state.GetHandle(100)!.Legend);
        Assert.Single(h.Handler.Requests);
    }
}
