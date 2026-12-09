using TitanControl.Tests.WebAPI.Helpers;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.Transport;
using Xunit;

namespace TitanControl.Tests.WebAPI.State;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class RuntimeInvalidationTests
{
    private static TitanStateCache Create(
        RuntimeInvalidationMode mode =
            RuntimeInvalidationMode.Conservative)
    {
        return new TitanStateCache(
            new TitanStateOptions
            {
                RuntimeInvalidationMode = mode
            },
            new TestClock());
    }

    private static void Populate(
        TitanStateCache cache,
        int titanId,
        int stream = 0,
        TitanEndpoint endpoint = TitanEndpoint.Normal)
    {
        cache.UpdatePlayback(
            new Playback
            {
                Id = titanId
            },
            endpoint);

        cache.UpdateHandle(
            new Handle
            {
                TitanId = titanId
            },
            endpoint);

        cache.UpdateLivePlayback(
            new LivePlaybackInformation
            {
                Id = titanId,
                Stream = stream,
                Level = 0.5f
            },
            endpoint);
    }

    [Fact]
    public void RuntimeInvalidation_PreservesProgrammedState()
    {
        var cache = Create();

        Populate(cache, 100);
        Populate(cache, 200);

        cache.InvalidateRuntimeState();

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetPlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetPlaybackStatus(200, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetHandleStatus(100, out _));
    }

    [Fact]
    public void ConservativeMode_InvalidatesAllRuntimeState()
    {
        var cache = Create();

        Populate(cache, 100);
        Populate(cache, 200);

        cache.InvalidateRuntimeCommand(100);

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(200, out _));
    }

    [Fact]
    public void TargetedMode_PreservesUnrelatedPlayback()
    {
        var cache = Create(
            RuntimeInvalidationMode.Targeted);

        Populate(cache, 100);
        Populate(cache, 200);

        cache.InvalidateRuntimeCommand(100);

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetLivePlaybackStatus(200, out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetPlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetHandleStatus(200, out _));
    }

    [Fact]
    public void TargetedMode_InvalidatesAllOutputStreams()
    {
        var cache = Create(
            RuntimeInvalidationMode.Targeted);

        foreach (int stream in new[] { 0, 1, 2, 7 })
        {
            Populate(cache, 100, stream);
            Populate(cache, 200, stream);
        }

        cache.InvalidateRuntimeCommand(100);

        foreach (int stream in new[] { 0, 1, 2, 7 })
        {
            Assert.Equal(
                CacheStatus.Stale,
                cache.GetLivePlaybackStatus(
                    100, out _, stream));

            Assert.Equal(
                CacheStatus.Fresh,
                cache.GetLivePlaybackStatus(
                    200, out _, stream));
        }
    }

    [Fact]
    public void TargetedMode_InvalidatesBothEndpoints()
    {
        var cache = Create(
            RuntimeInvalidationMode.Targeted);

        foreach (var endpoint in
            Enum.GetValues<TitanEndpoint>())
        {
            Populate(cache, 100, endpoint: endpoint);
        }

        cache.InvalidateRuntimeCommand(100);

        foreach (var endpoint in
            Enum.GetValues<TitanEndpoint>())
        {
            Assert.Equal(
                CacheStatus.Stale,
                cache.GetLivePlaybackStatus(
                    100, out _, endpoint: endpoint));
        }
    }

    [Fact]
    public void TargetedMode_UnknownId_FallsBackToGlobal()
    {
        var cache = Create(
            RuntimeInvalidationMode.Targeted);

        Populate(cache, 100);
        Populate(cache, 200);

        cache.InvalidateRuntimeCommand(null);

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(200, out _));
    }

    [Fact]
    public void GlobalInvalidation_StillInvalidatesAllCaches()
    {
        var cache = Create(
            RuntimeInvalidationMode.Targeted);

        Populate(cache, 100);

        cache.InvalidateAll();

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetPlaybackStatus(100, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetHandleStatus(100, out _));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(100, out _));
    }
}