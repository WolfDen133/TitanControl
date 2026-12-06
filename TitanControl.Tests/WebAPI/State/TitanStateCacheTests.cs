using Xunit;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Snapshots;
using TitanControl.WebAPI.State.Caching;
using TitanControl.Tests.WebAPI.Helpers;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.Transport;

namespace TitanControl.Tests.WebAPI.State;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanStateCacheTests
{
    private static Playback PlaybackModel() => new Playback { Id = 100, IconId = 2, Legend = "Test", Loaded = true, Priority = 3, Cues = new[] { 1, 2 } };
    private static Handle HandleModel(int id = 100) => new() { TitanId = id, Legend = "Test", Properties = new(), Links = Array.Empty<string>() };

    [Fact]
    public void UpdatePlayback_StoresSnapshot()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdatePlayback(PlaybackModel());
        Assert.Equal("Test", cache.GetPlayback(100)!.Legend);
        Assert.Equal(1, cache.CachedPlaybackCount);
    }

    [Fact]
    public void UpdateHandle_StoresSnapshot()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdateHandle(HandleModel());
        Assert.Equal("Test", cache.GetHandle(100)!.Legend);
        Assert.Equal(1, cache.CachedHandleCount);
    }

    [Fact]
    public void UpdateHandles_StoresMultipleSnapshots()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdateHandles(new[] { HandleModel(100), HandleModel(200) });
        Assert.Equal(2, cache.CachedHandleCount);
        Assert.NotNull(cache.GetHandle(200));
    }

    [Fact]
    public void UpdateHandles_PartialResponse_PreservesOtherHandles()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdateHandles(new[] { HandleModel(100), HandleModel(200) });
        cache.UpdateHandles(new[] { HandleModel(100) });
        Assert.NotNull(cache.GetHandle(200));
        Assert.Equal(2, cache.CachedHandleCount);
    }

    [Fact]
    public void UpdateHandle_DifferentEndpoints_StoresSeparateEntries()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        var model = HandleModel();
        cache.UpdateHandle(model);
        model.Selected = true;
        cache.UpdateHandle(model, TitanEndpoint.Interactive);
        Assert.False(cache.GetHandle(100)!.Selected);
        Assert.True(cache.GetHandle(100, TitanEndpoint.Interactive)!.Selected);
        Assert.Equal(2, cache.CachedHandleCount);
    }

    [Fact]
    public void InvalidateAll_MarksBothCachesStale()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdatePlayback(PlaybackModel());
        cache.UpdateHandle(HandleModel());
        cache.InvalidateAll();
        Assert.Equal(CacheStatus.Stale, cache.GetPlaybackStatus(100, out _));
        Assert.Equal(CacheStatus.Stale, cache.GetHandleStatus(100, out _));
    }

    [Fact]
    public void Clear_EmptiesBothCaches()
    {
        var cache = new TitanStateCache(new TitanStateOptions(), new TestClock());
        cache.UpdatePlayback(PlaybackModel());
        cache.UpdateHandle(HandleModel());
        cache.Clear();
        Assert.Null(cache.GetPlayback(100));
        Assert.Null(cache.GetHandle(100));
        Assert.Equal(0, cache.CachedPlaybackCount);
        Assert.Equal(0, cache.CachedHandleCount);
    }

}
