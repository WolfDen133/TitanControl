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

    [Fact]
    public void IndependentKeys_AcceptOutOfOrderResponses()
    {
        var cache = Create();

        var older = cache.BeginRefresh();
        var newer = cache.BeginRefresh();

        Assert.True(cache.TrySet(
            2, "B", newer, out _, out _));

        Assert.True(cache.TrySet(
            1, "A", older, out _, out _));
    }

    [Fact]
    public void InvalidateKey_DoesNotRejectUnrelatedRefresh()
    {
        var cache = Create();

        cache.Set(1, "A");
        cache.Set(2, "B");

        var stamp = cache.BeginRefresh();

        cache.Invalidate(1);

        Assert.False(cache.TrySet(
            1, "old A", stamp, out _, out _));

        Assert.True(cache.TrySet(
            2, "new B", stamp, out _, out _));
    }

    [Fact]
    public void InvalidateKey_DoesNotMarkOtherKeysStale()
    {
        var cache = Create();

        cache.Set(1, "A");
        cache.Set(2, "B");

        cache.Invalidate(1);

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetStatus(
                1, TimeSpan.FromSeconds(1), out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetStatus(
                2, TimeSpan.FromSeconds(1), out _));
    }

    [Fact]
    public void DirectSet_RejectsOlderRefresh()
    {
        var cache = Create();

        var stamp = cache.BeginRefresh();

        cache.Set(1, "new");

        Assert.False(cache.TrySet(
            1, "old", stamp, out _, out _));
    }

    [Fact]
    public void DuplicateStamp_SameKey_IsRejected()
    {
        var cache = Create();

        var stamp = cache.BeginRefresh();

        Assert.True(cache.TrySet(
            1, "first", stamp, out _, out _));

        Assert.False(cache.TrySet(
            1, "duplicate", stamp, out _, out _));
    }

    [Fact]
    public void Remove_PreventsObsoleteResponseResurrection()
    {
        var cache = Create();

        cache.Set(1, "A");

        var stamp = cache.BeginRefresh();

        cache.Remove(1);

        Assert.False(cache.TrySet(
            1, "obsolete", stamp, out _, out _));

        Assert.False(cache.TryGet(1, out _));
    }

    [Fact]
    public void Remove_MissingKey_RejectsOutstandingResponse()
    {
        var cache = Create();

        var stamp = cache.BeginRefresh();

        Assert.False(cache.Remove(1));

        Assert.False(cache.TrySet(
            1, "obsolete", stamp, out _, out _));
    }

    [Fact]
    public void Eviction_PreventsOlderResponseResurrection()
    {
        var cache =
            new StateCache<int, string>(capacity: 2);

        var older = cache.BeginRefresh();

        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.Set(3, "C");

        Assert.False(cache.TryGet(1, out _));

        Assert.False(cache.TrySet(
            1, "obsolete", older, out _, out _));
    }

    [Fact]
    public void InvalidateWhere_OnlyMarksMatchingKeysStale()
    {
        var cache = Create();

        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.Set(3, "C");

        Assert.Equal(
            2, cache.InvalidateWhere(key => key != 2));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetStatus(
                1, TimeSpan.FromSeconds(1), out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetStatus(
                2, TimeSpan.FromSeconds(1), out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetStatus(
                3, TimeSpan.FromSeconds(1), out _));
    }

    [Fact]
    public void InvalidateWhere_MissingKey_RejectsOldResponse()
    {
        var cache = Create();

        var stamp = cache.BeginRefresh();

        cache.InvalidateWhere(key => key == 1);

        Assert.False(cache.TrySet(
            1, "obsolete", stamp, out _, out _));
    }

    [Fact]
    public void FenceCapacityExhaustion_RejectsOutstandingStamps()
    {
        var cache =
            new StateCache<int, string>(capacity: 2);

        cache.Set(1, "A");
        cache.Set(2, "B");

        var stamp = cache.BeginRefresh();

        // Establish a third key fence.
        cache.Invalidate(3);

        Assert.False(cache.TrySet(
            1, "obsolete", stamp, out _, out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetStatus(
                1, TimeSpan.FromMinutes(1), out _));
    }

    [Fact]
    public void RefreshStatistics_RecordsBothRejectionReasons()
    {
        var cache = Create();

        var older = cache.BeginRefresh();
        var newer = cache.BeginRefresh();

        Assert.True(cache.TrySet(
            1, "new", newer, out _, out _));

        Assert.False(cache.TrySet(
            1, "old", older, out _, out _));

        var outstanding = cache.BeginRefresh();

        cache.InvalidateAll();

        Assert.False(cache.TrySet(
            1, "obsolete", outstanding, out _, out _));

        var statistics = cache.GetRefreshStatistics();

        Assert.Equal(1L, statistics.Accepted);
        Assert.Equal(1L, statistics.RejectedSequence);
        Assert.Equal(1L, statistics.RejectedGeneration);
        Assert.Equal(3L, statistics.Total);
    }
}
