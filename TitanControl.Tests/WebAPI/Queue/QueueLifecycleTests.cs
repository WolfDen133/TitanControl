using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Queue;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class QueueLifecycleTests
{
    [Fact] public async Task Enqueue_BeforeStart_Throws() { await using var queue = new PriorityTaskQueue(); Assert.Throws<InvalidOperationException>(() => { _ = queue.Enqueue(_ => Task.CompletedTask); }); }
    [Fact] public async Task StopAsync_CancelsActiveAndPending()
    {
        await using var queue = new PriorityTaskQueue(); queue.Start(); using var blocker = new QueueBlocker(queue); await blocker.Started;
        var pending = queue.Enqueue(_ => throw new Exception("Must not execute"), priority: TaskPriority.High);
        await queue.StopAsync().WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => blocker.Completion);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.False(queue.IsRunning); Assert.Equal(0,queue.PendingCount);
    }
    [Fact] public async Task Start_AfterStop_Throws() { await using var queue = new PriorityTaskQueue(); queue.Start(); await queue.StopAsync().WaitAsync(Limit); Assert.Throws<InvalidOperationException>(() => queue.Start()); }
    [Fact] public async Task StopAsync_ConcurrentCalls_BothComplete() { await using var queue = new PriorityTaskQueue(); queue.Start(); await Task.WhenAll(queue.StopAsync(),queue.StopAsync()).WaitAsync(Limit); Assert.False(queue.IsRunning); }
}
