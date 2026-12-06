using Xunit;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.State.Events;
using TitanControl.WebAPI.State.Snapshots;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Transport;
using TitanControl.Tests.WebAPI.Helpers;
namespace TitanControl.Tests.WebAPI.State;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanStateCacheReactiveTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private static TitanStateCache Create() => new(new TitanStateOptions(), new TestClock());
    private static Playback PlaybackModel(string legend = "Test") => new() { Id = 100, Legend = legend, Cues = new[] { 1, 2 } };
    private static Handle HandleModel(bool selected = false) => new() { TitanId = 100, Legend = "Test", Selected = selected, Properties = new(), Links = Array.Empty<string>() };
    private static TaskCompletionSource<T> Signal<T>() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public async Task UpdatePlayback_NewValue_PublishesEvent()
    {
        var cache = Create();
        var seen = Signal<StateChangedEventArgs<PlaybackSnapshot>>();
        cache.PlaybackChanged += (_, e) => seen.TrySetResult(e);
        cache.UpdatePlayback(PlaybackModel());
        var args = await seen.Task.WaitAsync(Limit);
        Assert.Null(args.Previous);
        Assert.Equal(100, args.TitanId);
        Assert.Equal(TitanEndpoint.Normal, args.Endpoint);
        Assert.Equal("Test", args.Current.Value.Legend);
    }

    [Fact]
    public async Task UpdatePlayback_UnchangedValue_DoesNotPublishEvent()
    {
        var cache = Create();
        cache.UpdatePlayback(PlaybackModel());
        var unexpected = Signal<bool>();
        cache.PlaybackChanged += (_, _) => unexpected.TrySetResult(true);
        cache.GetPlaybackStatus(100, out var before);
        cache.UpdatePlayback(PlaybackModel());
        cache.GetPlaybackStatus(100, out var after);
        Assert.True(after!.Revision > before!.Revision);
        // Negative assertion: asynchronous notifications have no drain API yet.
        var quietPeriod = Task.Delay(300);
        Assert.Same(quietPeriod, await Task.WhenAny(unexpected.Task, quietPeriod)); 
    }

    [Fact]
    public async Task UpdateHandle_ChangedSelection_PublishesEvent()
    {
        var cache = Create();
        cache.UpdateHandle(HandleModel());
        var seen = Signal<StateChangedEventArgs<HandleSnapshot>>();
        cache.HandleChanged += (_, e) => seen.TrySetResult(e);
        cache.UpdateHandle(HandleModel(true));
        var args = await seen.Task.WaitAsync(Limit);
        Assert.False(args.Previous!.Value.Selected);
        Assert.True(args.Current.Value.Selected);
    }

    [Fact]
    public async Task UpdateHandle_SubscriberThrows_CacheRemainsUpdated()
    {
        var cache = Create();
        var seen = Signal<bool>();
        cache.HandleChanged += (_, _) => throw new InvalidOperationException("Test subscriber failure");
        cache.HandleChanged += (_, _) => seen.TrySetResult(true);
        cache.UpdateHandle(HandleModel(true));
        await seen.Task.WaitAsync(Limit);
        Assert.True(cache.GetHandle(100)!.Selected);
    }

    [Fact]
    public void InvalidateControlTarget_InvalidatesBothEndpoints()
    {
        var cache = Create();
        foreach (var endpoint in Enum.GetValues<TitanEndpoint>())
        {
            cache.UpdatePlayback(PlaybackModel(), endpoint);
            cache.UpdateHandle(HandleModel(), endpoint);
        }
        cache.InvalidateControlTarget(100);
        foreach (var endpoint in Enum.GetValues<TitanEndpoint>())
        {
            Assert.Equal(CacheStatus.Stale, cache.GetPlaybackStatus(100, out _, endpoint));
            Assert.Equal(CacheStatus.Stale, cache.GetHandleStatus(100, out _, endpoint));
        }
    }

    [Fact]
    public void GetHandles_FiltersByEndpoint()
    {
        var cache = Create();
        cache.UpdateHandle(HandleModel(false));
        cache.UpdateHandle(HandleModel(true), TitanEndpoint.Interactive);
        Assert.False(Assert.Single(cache.GetHandles()).Selected);
        Assert.True(Assert.Single(cache.GetHandles(TitanEndpoint.Interactive)).Selected);
    }
}
