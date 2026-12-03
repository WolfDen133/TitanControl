using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;
using TitanControl.WebAPI.Queue.Continuous;

namespace TitanControl.Tests.WebAPI.Queue;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class QueueCapacityTests
{
    [Fact] public async Task EnqueueLatest_FullGeneralCapacity_ReplacementAndReserveStillAccepted()
    {
        var diagnostics = new TitanDiagnostics(); await using var queue = new PriorityTaskQueue(diagnostics,capacity:4,reservedSlots:1); queue.Start(); using var blocker = new QueueBlocker(queue); await blocker.Started;
        Task<ContinuousUpdateResult> Add(string key) => queue.EnqueueLatest(new("Playbacks",key,"Level"),_=>Task.CompletedTask,"Test");
        var a=Add("A"); var b=Add("B"); var c=Add("C");
        await Assert.ThrowsAsync<QueueCapacityException>(()=>Add("D")); var replacement=Add("A"); Assert.Equal(ContinuousUpdateResult.Superseded,await a);
        var high=queue.Enqueue(_=>Task.CompletedTask,priority:TaskPriority.High);
        await Assert.ThrowsAsync<QueueCapacityException>(()=>queue.Enqueue(_=>Task.CompletedTask,priority:TaskPriority.High));
        Assert.Equal(4,queue.PendingCount); Assert.Equal(2L,diagnostics.RejectedCommands);
        blocker.Release(); await Task.WhenAll(b,c,replacement,high).WaitAsync(Limit);
    }
}
