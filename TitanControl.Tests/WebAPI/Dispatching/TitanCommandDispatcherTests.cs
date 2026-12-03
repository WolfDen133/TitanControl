using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;
using TitanControl.WebAPI.Dispatching;

namespace TitanControl.Tests.WebAPI.Dispatching;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class TitanCommandDispatcherTests
{
    [Theory] [InlineData(true)] [InlineData(false)] public async Task Enqueue_BackgroundIsolation_RespectsConfiguration(bool concurrent)
    {
        await using var dispatcher=new TitanCommandDispatcher(new TitanDiagnostics(),new TitanDispatcherOptions{EnableConcurrentBackgroundQueries=concurrent});dispatcher.Start();
        var started=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var background=dispatcher.Enqueue(async token=>{started.TrySetResult(true);await release.Task.WaitAsync(token);},lane:CommandLane.Background);
        try {await started.Task.WaitAsync(Limit);var live=dispatcher.Enqueue(_=>Task.CompletedTask,priority:TaskPriority.High,lane:CommandLane.Live);if(concurrent){await live.WaitAsync(Limit);Assert.False(background.IsCompleted);}else Assert.False(live.IsCompleted);release.TrySetResult(true);await Task.WhenAll(background,live).WaitAsync(Limit);} finally {release.TrySetResult(true);}
    }
    [Fact] public async Task Enqueue_ContinuousLane_RequiresLatest() {await using var dispatcher=new TitanCommandDispatcher(new TitanDiagnostics(),new TitanDispatcherOptions());dispatcher.Start();Assert.Throws<ArgumentException>(()=>{_=dispatcher.Enqueue(_=>Task.CompletedTask,lane:CommandLane.Continuous);});}
}
