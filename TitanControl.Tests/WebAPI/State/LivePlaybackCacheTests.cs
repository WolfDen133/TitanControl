using Xunit;
using TitanControl.Tests.WebAPI.Helpers;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.Transport;

namespace TitanControl.Tests.WebAPI.State;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackCacheTests
{
    private static LivePlaybackInformation Model(
        int id = 2754,
        float level = 0.5f,
        int stream = 0) => new()
        {
            Id = id,
            Level = level,
            Stream = stream
        };

    [Fact]
    public void UpdateLivePlayback_StoresSnapshot()
    {
        var cache = new TitanStateCache(new());

        Assert.True(cache.UpdateLivePlayback(Model()));

        Assert.Equal(0.5f, cache.GetLivePlayback(2754)!.Level);
        Assert.Equal(1, cache.CachedLivePlaybackCount);
    }

    [Fact]
    public void DifferentStreams_AreStoredSeparately()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model(level: 0.5f, stream: 0));
        cache.UpdateLivePlayback(Model(level: 0.8f, stream: 1));

        Assert.Equal(0.5f, cache.GetLivePlayback(2754, 0)!.Level);
        Assert.Equal(0.8f, cache.GetLivePlayback(2754, 1)!.Level);

        Assert.Equal(2, cache.CachedLivePlaybackCount);
    }

    [Fact]
    public void DifferentEndpoints_AreStoredSeparately()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model(level: 0.5f));

        cache.UpdateLivePlayback(
            Model(level: 0.8f),
            TitanEndpoint.Interactive);

        Assert.Equal(0.5f, cache.GetLivePlayback(2754)!.Level);

        Assert.Equal(
            0.8f,
            cache.GetLivePlayback(
                2754,
                endpoint: TitanEndpoint.Interactive)!.Level);
    }

    [Fact]
    public void MissingPlayback_ReturnsMissingStatus()
    {
        var cache = new TitanStateCache(new());

        Assert.Equal(
            CacheStatus.Missing,
            cache.GetLivePlaybackStatus(2754, out var entry));

        Assert.Null(entry);
    }

    [Fact]
    public void MaximumAgeExceeded_ReturnsStale()
    {
        var clock = new TestClock();

        var cache = new TitanStateCache(
            new TitanStateOptions
            {
                LivePlaybackMaximumAge = TimeSpan.FromSeconds(1)
            },
            clock);

        cache.UpdateLivePlayback(Model());

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetLivePlaybackStatus(2754, out _));

        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(2754, out _));
    }

    [Fact]
    public void OlderResponse_CannotOverwriteNewerResponse()
    {
        var cache = new TitanStateCache(new());

        var older = cache.BeginLivePlaybackRefresh();
        var newer = cache.BeginLivePlaybackRefresh();

        Assert.True(cache.UpdateLivePlayback(
            Model(level: 0.8f),
            stamp: newer));

        Assert.False(cache.UpdateLivePlayback(
            Model(level: 0.2f),
            stamp: older));

        Assert.Equal(0.8f, cache.GetLivePlayback(2754)!.Level);
    }

    [Fact]
    public void InFlightResponse_AfterInvalidation_IsRejected()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());

        var stamp = cache.BeginLivePlaybackRefresh();

        cache.InvalidateLivePlayback(2754);

        Assert.False(cache.UpdateLivePlayback(
            Model(level: 1f),
            stamp: stamp));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(2754, out _));
    }

    [Fact]
    public void CapacityExceeded_EvictsOldestEntry()
    {
        var cache = new TitanStateCache(
            new TitanStateOptions
            {
                LivePlaybackCacheCapacity = 2
            });

        cache.UpdateLivePlayback(Model(id: 1));
        cache.UpdateLivePlayback(Model(id: 2));
        cache.UpdateLivePlayback(Model(id: 3));

        Assert.Null(cache.GetLivePlayback(1));
        Assert.NotNull(cache.GetLivePlayback(3));
        Assert.Equal(2, cache.CachedLivePlaybackCount);
    }

    [Fact]
    public void InvalidateAll_MarksLiveCacheStale()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());

        cache.InvalidateAll();

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(2754, out _));
    }

    [Fact]
    public void Clear_RemovesLivePlaybackEntries()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());

        cache.Clear();

        Assert.Equal(0, cache.CachedLivePlaybackCount);
        Assert.Null(cache.GetLivePlayback(2754));
    }
}