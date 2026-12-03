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
public class PlaybacksTests
{
    [Fact] public async Task Fire_SendsExpectedEndpoint() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher);await api.Fire(HandleReference.FromTitanId(42),0.5).WaitAsync(Limit);var uri=Assert.Single(h.Handler.Requests).Uri;Assert.Equal("/titan/script/2/Playbacks/FirePlaybackAtLevel",uri.AbsolutePath);Assert.Contains("handle_titanId=42",uri.Query);Assert.Contains("level=0.5",uri.Query);}
    [Fact] public async Task Play_SendsAbsoluteLevel() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher);Assert.Equal(ContinuousUpdateResult.Sent,await api.Play(HandleReference.FromTitanId(42),0.75).WaitAsync(Limit));var uri=Assert.Single(h.Handler.Requests).Uri;Assert.Equal("/titan/script/2/Playbacks/PlayPlayback",uri.AbsolutePath);Assert.Contains("level_level=0.75",uri.Query);}
    [Fact] public async Task FlashDownAndUp_PreserveOrder() {await using var h=new ApiHarness();var api=new Playbacks(h.Transport,h.Dispatcher);var handle=HandleReference.FromTitanId(42);await Task.WhenAll(api.FlashDown(handle),api.FlashUp(handle)).WaitAsync(Limit);Assert.Equal(new[]{"/titan/script/2/Playbacks/FlashPlayback","/titan/script/2/Playbacks/ClearFlashPlayback"},h.Handler.Requests.Select(x=>x.Uri.AbsolutePath));}
}
