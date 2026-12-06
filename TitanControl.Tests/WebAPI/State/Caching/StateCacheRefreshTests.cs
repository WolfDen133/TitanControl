using Xunit;
using TitanControl.WebAPI.State.Caching;
using TitanControl.Tests.WebAPI.Helpers;
namespace TitanControl.Tests.WebAPI.State.Caching;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class StateCacheRefreshTests
{
    private static StateCache<int, string> Create() => new(timeProvider: new TestClock());

    [Fact]
    public void TrySet_OutdatedGeneration_RejectsResponse()
    {
        var cache = Create();
        cache.Set(1, "original");
        var stamp = cache.BeginRefresh();
        cache.Invalidate(1);
        Assert.False(cache.TrySet(1, "obsolete", stamp, out _, out _));
        Assert.Equal(CacheStatus.Stale, cache.GetStatus(1, TimeSpan.FromSeconds(1), out var entry));
        Assert.Equal("original", entry!.Value);
    }

    [Fact]
    public void TrySet_OlderSequence_RejectsResponse()
    {
        var cache = Create();
        var older = cache.BeginRefresh();
        var newer = cache.BeginRefresh();
        Assert.True(cache.TrySet(1, "new", newer, out _, out _));
        Assert.False(cache.TrySet(1, "old", older, out _, out _));
        Assert.True(cache.TryGet(1, out var entry));
        Assert.Equal("new", entry!.Value);
    }

    [Fact]
    public void TrySet_CurrentStamp_UpdatesValue()
    {
        var cache = Create();
        cache.Set(1, "old");
        var stamp = cache.BeginRefresh();
        Assert.True(cache.TrySet(1, "new", stamp, out var previous, out var current));
        Assert.Equal("old", previous!.Value);
        Assert.Equal("new", current!.Value);
        Assert.True(current.Revision > previous.Revision);
        Assert.Equal(CacheStatus.Fresh, cache.GetStatus(1, TimeSpan.FromSeconds(1), out _));
    }

    [Fact]
    public void Clear_OutstandingRefresh_CannotRepopulateCache()
    {
        var cache = Create();
        var stamp = cache.BeginRefresh();
        cache.Clear();
        Assert.False(cache.TrySet(1, "old", stamp, out _, out _));
        Assert.Equal(0, cache.Count);
        Assert.True(cache.TrySet(1, "new", cache.BeginRefresh(), out _, out _));
    }

    [Fact]
    public void Invalidate_MissingKey_RejectsOutstandingRefresh()
    {
        var cache = Create();
        var stamp = cache.BeginRefresh();
        cache.Invalidate(1);
        Assert.False(cache.TrySet(1, "old", stamp, out _, out _));
    }

    [Fact]
    public void TrySet_SameBatchStamp_AcceptsMultipleKeys()
    {
        var cache = Create();
        var stamp = cache.BeginRefresh();
        Assert.True(cache.TrySet(1, "first", stamp, out _, out _));
        Assert.True(cache.TrySet(2, "second", stamp, out _, out _));
        Assert.Equal(2, cache.Count);
    }
}
