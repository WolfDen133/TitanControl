using TitanControl.Tests.WebAPI.Helpers;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.State.Events;
using TitanControl.WebAPI.State.Snapshots;
using Xunit;

namespace TitanControl.Tests.WebAPI.State;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackReactiveTests
{
    private static readonly TimeSpan Limit =
        TimeSpan.FromSeconds(5);

    private static LivePlaybackInformation Model(
        float level = 0.5f,
        string timestamp = "00:00:01") => new()
        {
            Id = 2754,
            Level = level,
            Stream = 0,
            TimeStamp = timestamp,
            ActiveCues = [2755]
        };

    private static TaskCompletionSource<
        StateChangedEventArgs<LivePlaybackSnapshot>>
        Signal() => new(
            TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public async Task NewPlayback_PublishesEvent()
    {
        var cache = new TitanStateCache(new());
        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(Model());

        var result = await signal.Task.WaitAsync(Limit);

        Assert.Null(result.Previous);
        Assert.Equal(2754, result.TitanId);
        Assert.Equal(0.5f, result.Current.Value.Level);
    }

    [Fact]
    public async Task ChangedLevel_PublishesEvent()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());

        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(Model(0.8f));

        var result = await signal.Task.WaitAsync(Limit);

        Assert.Equal(0.5f, result.Previous!.Value.Level);
        Assert.Equal(0.8f, result.Current.Value.Level);
    }

    [Fact]
    public async Task TimestampOnlyChange_DoesNotPublishEvent()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());

        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(
            Model(timestamp: "00:00:02"));

        var quietPeriod = Task.Delay(300);

        Assert.Same(
            quietPeriod,
            await Task.WhenAny(signal.Task, quietPeriod));

        Assert.Equal(
            "00:00:02",
            cache.GetLivePlayback(2754)!.TimeStamp);
    }

    [Fact]
    public async Task InvalidatedState_Refreshed_PublishesEvent()
    {
        var cache = new TitanStateCache(new());

        cache.UpdateLivePlayback(Model());
        cache.InvalidateLivePlayback(2754);

        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(Model());

        var result = await signal.Task.WaitAsync(Limit);

        Assert.True(result.Previous!.Invalidated);
        Assert.False(result.Current.Invalidated);
    }

    [Fact]
    public async Task StaleState_Refreshed_PublishesEvent()
    {
        var clock = new TestClock();

        var cache = new TitanStateCache(
            new TitanStateOptions
            {
                LivePlaybackMaximumAge =
                    TimeSpan.FromSeconds(1)
            },
            clock);

        cache.UpdateLivePlayback(Model());

        clock.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(
            CacheStatus.Stale,
            cache.GetLivePlaybackStatus(2754, out _));

        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(Model());

        await signal.Task.WaitAsync(Limit);

        Assert.Equal(
            CacheStatus.Fresh,
            cache.GetLivePlaybackStatus(2754, out _));
    }

    [Fact]
    public async Task OlderResponseRejected_DoesNotPublishEvent()
    {
        var cache = new TitanStateCache(new());

        var older = cache.BeginLivePlaybackRefresh();
        var newer = cache.BeginLivePlaybackRefresh();

        cache.UpdateLivePlayback(
            Model(0.8f),
            stamp: newer);

        var signal = Signal();

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        Assert.False(cache.UpdateLivePlayback(
            Model(0.2f),
            stamp: older));

        var quietPeriod = Task.Delay(300);

        Assert.Same(
            quietPeriod,
            await Task.WhenAny(signal.Task, quietPeriod));

        Assert.Equal(
            0.8f,
            cache.GetLivePlayback(2754)!.Level);
    }

    [Fact]
    public async Task FailingSubscriber_DoesNotPreventOtherSubscribers()
    {
        var cache = new TitanStateCache(new());
        var signal = Signal();

        cache.LivePlaybackChanged += (_, _) =>
            throw new InvalidOperationException(
                "Test subscriber failure.");

        cache.LivePlaybackChanged +=
            (_, args) => signal.TrySetResult(args);

        cache.UpdateLivePlayback(Model());

        await signal.Task.WaitAsync(Limit);

        Assert.Equal(
            0.5f,
            cache.GetLivePlayback(2754)!.Level);
    }
}