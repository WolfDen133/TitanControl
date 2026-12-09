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
public class PlaybacksTests
{
    [Fact] public async Task Fire_SendsExpectedEndpoint() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher,new TitanStateCache(new TitanStateOptions()));await api.Fire(HandleReference.FromTitanId(42),0.5).WaitAsync(Limit);var uri=Assert.Single(h.Handler.Requests).Uri;Assert.Equal("/titan/script/2/Playbacks/FirePlaybackAtLevel",uri.AbsolutePath);Assert.Contains("handle_titanId=42",uri.Query);Assert.Contains("level=0.5",uri.Query);}
    [Fact] public async Task Play_SendsAbsoluteLevel() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher,new TitanStateCache(new TitanStateOptions()));Assert.Equal(ContinuousUpdateResult.Sent,await api.Play(HandleReference.FromTitanId(42),0.75).WaitAsync(Limit));var uri=Assert.Single(h.Handler.Requests).Uri;Assert.Equal("/titan/script/2/Playbacks/PlayPlayback",uri.AbsolutePath);Assert.Contains("level_level=0.75",uri.Query);}
    [Fact] public async Task FlashDownAndUp_PreserveOrder() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher,new TitanStateCache(new TitanStateOptions()));var handle=HandleReference.FromTitanId(42);await Task.WhenAll(api.FlashDown(handle),api.FlashUp(handle)).WaitAsync(Limit);Assert.Equal(new[]{"/titan/script/2/Playbacks/FlashPlayback","/titan/script/2/Playbacks/ClearFlashPlayback"},h.Handler.Requests.Select(x=>x.Uri.AbsolutePath));}

    [Fact]
    public async Task GetPlayback_Success_UpdatesStateCache()
    {
        await using var h = new ApiHarness();
        var state = new TitanStateCache(new TitanStateOptions());
        var api = new Playbacks(h.Transport, h.Dispatcher, state);
        h.Handler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("{\"information\":{\"id\":100,\"legend\":\"Test\",\"cues\":[1,2]}}"));
        await api.GetPlayback(100).WaitAsync(Limit);
        Assert.Equal("Test", state.GetPlayback(100)!.Legend);
        Assert.Equal(new[] { 1, 2 }, state.GetPlayback(100)!.Cues.ToArray());
        Assert.Single(h.Handler.Requests);
    }

    [Fact]
    public async Task GetPlayback_Failure_PreservesPreviousCache()
    {
        await using var h = new ApiHarness();
        var state = new TitanStateCache(new TitanStateOptions());
        var api = new Playbacks(h.Transport, h.Dispatcher, state);
        h.Handler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("{\"information\":{\"id\":100,\"legend\":\"Test\",\"cues\":[1,2]}}"));
        await api.GetPlayback(100).WaitAsync(Limit);
        var original = state.GetPlayback(100);
        h.Handler.Respond = (_, _) => Task.FromResult(FakeHttpHandler.Json("{}", HttpStatusCode.ServiceUnavailable));
        await Assert.ThrowsAsync<TitanHttpResponseException>(() => api.GetPlayback(100).WaitAsync(Limit));
        Assert.NotNull(original);
        Assert.Same(original, state.GetPlayback(100));
    }
}
