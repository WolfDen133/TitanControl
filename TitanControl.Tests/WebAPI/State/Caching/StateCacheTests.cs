using Xunit;
using TitanControl.WebAPI.State.Caching;
using TitanControl.Tests.WebAPI.Helpers;

namespace TitanControl.Tests.WebAPI.State.Caching;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class StateCacheTests
{

    [Fact]
    public void TryGet_MissingKey_ReturnsFalse()
    {
        var cache = new StateCache<int, string>();
        Assert.False(cache.TryGet(1, out var entry));
        Assert.Null(entry);
    }

    [Fact]
    public void Set_NewValue_StoresEntry()
    {
        var cache = new StateCache<int, string>();
        var written = cache.Set(1, "A");
        Assert.True(cache.TryGet(1, out var entry));
        Assert.Equal(written, entry);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Set_ExistingKey_ReplacesValue()
    {
        var cache = new StateCache<int, string>();
        cache.Set(1, "A");
        cache.Set(1, "B");
        Assert.True(cache.TryGet(1, out var entry));
        Assert.Equal("B", entry!.Value);
        Assert.Equal(1, cache.Count);
    }

    [Fact]
    public void Set_ExistingKey_IncrementsRevision()
    {
        var cache = new StateCache<int, string>();
        var first = cache.Set(1, "A");
        var second = cache.Set(1, "B");
        Assert.True(second.Revision > first.Revision);
    }

    [Fact]
    public void Set_AtCapacity_EvictsOldestEntry()
    {
        var cache = new StateCache<int, string>(capacity: 2);
        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.Set(3, "C");
        Assert.False(cache.TryGet(1, out _));
        Assert.True(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(3, out _));
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void Set_ExistingKeyAtCapacity_DoesNotEvict()
    {
        var cache = new StateCache<int, string>(capacity: 2);
        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.Set(1, "C");
        Assert.True(cache.TryGet(2, out _));
        Assert.True(cache.TryGet(1, out var entry));
        Assert.Equal("C", entry!.Value);
        Assert.Equal(2, cache.Count);
    }

    [Fact]
    public void GetStatus_RecentEntry_ReturnsFresh()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        cache.Set(1, "A");
        clock.Advance(TimeSpan.FromMilliseconds(499));
        Assert.Equal(CacheStatus.Fresh, cache.GetStatus(1, age, out var entry));
        Assert.Equal("A", entry!.Value);
    }

    [Fact]
    public void GetStatus_ExpiredEntry_ReturnsStale()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        cache.Set(1, "A");
        clock.Advance(age);
        Assert.Equal(CacheStatus.Stale, cache.GetStatus(1, age, out var entry));
        Assert.Equal("A", entry!.Value);
    }

    [Fact]
    public void GetStatus_MissingEntry_ReturnsMissing()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        Assert.Equal(CacheStatus.Missing, cache.GetStatus(1, age, out var entry));
        Assert.Null(entry);
    }

    [Fact]
    public void Invalidate_ExistingEntry_MarksStale()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        var original = cache.Set(1, "A");
        Assert.True(cache.Invalidate(1));
        Assert.Equal(CacheStatus.Stale, cache.GetStatus(1, age, out var entry));
        Assert.True(entry!.Invalidated);
        Assert.False(original.Invalidated);
        Assert.Equal(original.Timestamp, entry.Timestamp);
    }

    [Fact]
    public void InvalidateAll_MarksAllEntriesStale()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.InvalidateAll();
        Assert.Equal(CacheStatus.Stale, cache.GetStatus(1, age, out _));
        Assert.Equal(CacheStatus.Stale, cache.GetStatus(2, age, out _));
    }

    [Fact]
    public void Set_InvalidatedEntry_RestoresFreshness()
    {
        var clock = new TestClock();
        var cache = new StateCache<int, string>(timeProvider: clock);
        var age = TimeSpan.FromMilliseconds(500);
        cache.Set(1, "A");
        cache.Invalidate(1);
        cache.Set(1, "B");
        Assert.Equal(CacheStatus.Fresh, cache.GetStatus(1, age, out var entry));
        Assert.False(entry!.Invalidated);
    }

    [Fact]
    public void Remove_ExistingKey_RemovesEntry()
    {
        var cache = new StateCache<int, string>();
        cache.Set(1, "A");
        Assert.True(cache.Remove(1));
        Assert.False(cache.TryGet(1, out _));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void Clear_RemovesAllEntries()
    {
        var cache = new StateCache<int, string>();
        cache.Set(1, "A");
        cache.Set(2, "B");
        cache.Clear();
        Assert.Empty(cache.GetEntries());
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void Set_ConcurrentWriters_PreservesCapacity()
    {
        var cache = new StateCache<int, string>(capacity: 32);
        Parallel.For(0, 1000, i => cache.Set(i, i.ToString()));
        Assert.Equal(32, cache.Count);
        Assert.Equal(32, cache.GetEntries().Select(x => x.Revision).Distinct().Count());
    }

}
