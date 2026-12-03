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
public class PriorityTaskQueueTests
{
    [Fact] public async Task Enqueue_PriorityAndSequence_ArePreserved()
    {
        await using var queue = new PriorityTaskQueue(); queue.Start();
        using var blocker = new QueueBlocker(queue); await blocker.Started;
        var order = new List<int>();
        Task Add(int n, TaskPriority priority) => queue.Enqueue(_ => { order.Add(n); return Task.CompletedTask; }, priority: priority);
        var tasks = new[]{ Add(3,TaskPriority.Low), Add(1,TaskPriority.High), Add(2,TaskPriority.High), Add(4,TaskPriority.Low) };
        blocker.Release(); await Task.WhenAll(tasks.Append(blocker.Completion)).WaitAsync(Limit);
        Assert.Equal(new[]{1,2,3,4}, order);
    }
    [Fact] public async Task Enqueue_Failure_DoesNotTerminateWorker()
    {
        await using var queue = new PriorityTaskQueue(); queue.Start();
        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.Enqueue(_ => Task.FromException(new InvalidOperationException())).WaitAsync(Limit));
        Assert.Equal(42, await queue.Enqueue(_ => Task.FromResult(42)).WaitAsync(Limit));
    }
}
