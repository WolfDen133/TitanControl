using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Queue;

[Trait("Project", "WebAPI")]
[Trait("Category", "Integration")]
public class RateLimitedQueueTests
{
    private static readonly ContinuousControlKey A=new("Playbacks","A","Level"), B=new("Playbacks","B","Level");
    private static Task<ContinuousUpdateResult> Add(PriorityTaskQueue q,ContinuousControlKey key)=>q.EnqueueLatest(key,_=>Task.CompletedTask,"Test");
    [Fact] public async Task Enqueue_IndependentLiveCommand_WakesWorker()
    {
        var diagnostics=new TitanDiagnostics(); await using var queue=new PriorityTaskQueue(diagnostics,continuousUpdatesPerSecond:0.1); queue.Start(); await Add(queue,A).WaitAsync(Limit); var pending=Add(queue,A);
        using var timeout=new CancellationTokenSource(Limit); while(diagnostics.RateLimitWaits==0) await Task.Delay(5,timeout.Token);
        await queue.Enqueue(_=>Task.CompletedTask,priority:TaskPriority.High,schedule:new(){Boundary=OrderingBoundary.None}).WaitAsync(Limit);
        Assert.False(pending.IsCompleted); await queue.StopAsync().WaitAsync(Limit); await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>pending);
    }
    [Fact] public async Task EnqueueLatest_FinalValue_EventuallyExecutes()
    {
        await using var queue=new PriorityTaskQueue(continuousUpdatesPerSecond:5);queue.Start();await Add(queue,A).WaitAsync(Limit);
        Assert.Equal(ContinuousUpdateResult.Sent,await Add(queue,A).WaitAsync(Limit));Assert.Equal(0,queue.PendingCount);
    }
    [Fact] public async Task Enqueue_GlobalBoundary_BypassesLimitAndPreservesOrder()
    {
        var diagnostics=new TitanDiagnostics();await using var queue=new PriorityTaskQueue(diagnostics,continuousUpdatesPerSecond:0.1);queue.Start();await Add(queue,A).WaitAsync(Limit);
        var order=new List<string>();var pending=queue.EnqueueLatest(A,_=>{order.Add("Fader");return Task.CompletedTask;},"Test");var trigger=queue.Enqueue(_=>{order.Add("Kill");return Task.CompletedTask;},priority:TaskPriority.High);
        await Task.WhenAll(pending,trigger).WaitAsync(Limit);Assert.Equal(new[]{"Fader","Kill"},order);Assert.Equal(1L,diagnostics.RateLimitBypasses);
    }
    [Fact] public async Task Enqueue_TargetBoundary_OnlySealsTarget()
    {
        await using var queue=new PriorityTaskQueue(continuousUpdatesPerSecond:0.1);queue.Start();await Add(queue,A).WaitAsync(Limit);await Add(queue,B).WaitAsync(Limit);
        var a=Add(queue,A);var b=Add(queue,B);var trigger=queue.Enqueue(_=>Task.CompletedTask,priority:TaskPriority.High,schedule:new(){Boundary=OrderingBoundary.Target,Target=A});await Task.WhenAll(a,trigger).WaitAsync(Limit);Assert.False(b.IsCompleted);await queue.StopAsync().WaitAsync(Limit);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>b);
    }
    [Fact] public async Task EnqueueLatest_DifferentKeys_ExecuteIndependently()
    {
        await using var queue=new PriorityTaskQueue(continuousUpdatesPerSecond:0.1);queue.Start();await Add(queue,A).WaitAsync(Limit);var pending=Add(queue,A);Assert.Equal(ContinuousUpdateResult.Sent,await Add(queue,B).WaitAsync(Limit));Assert.False(pending.IsCompleted);await queue.StopAsync().WaitAsync(Limit);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>pending);
    }
    [Fact] public async Task EnqueueLatest_WaitingValue_CanBeSuperseded()
    {
        await using var queue=new PriorityTaskQueue(continuousUpdatesPerSecond:0.1);queue.Start();await Add(queue,A).WaitAsync(Limit);var first=Add(queue,A);var second=Add(queue,A);Assert.Equal(ContinuousUpdateResult.Superseded,await first.WaitAsync(Limit));await queue.StopAsync().WaitAsync(Limit);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>second);
    }
    [Fact] public async Task EnqueueLatest_CancelledPendingValue_DoesNotExecute()
    {
        await using var queue=new PriorityTaskQueue(continuousUpdatesPerSecond:5);queue.Start();await Add(queue,A).WaitAsync(Limit);using var cts=new CancellationTokenSource();using var blocker=new QueueBlocker(queue);await blocker.Started;int executions=0;var pending=queue.EnqueueLatest(A,_=>{executions++;return Task.CompletedTask;},"Test",cancellationToken:cts.Token);cts.Cancel();blocker.Release();await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>pending.WaitAsync(Limit));Assert.Equal(0,executions);
    }
    [Fact] public async Task Enqueue_ConcurrentProducers_DoesNotLoseWork()
    {
        await using var queue=new PriorityTaskQueue(capacity:256);queue.Start();int count=0;var tasks=new System.Collections.Concurrent.ConcurrentBag<Task>();await Task.WhenAll(Enumerable.Range(0,10).Select(i=>Task.Run(()=>{for(int j=0;j<20;j++)tasks.Add(queue.Enqueue(_=>{Interlocked.Increment(ref count);return Task.CompletedTask;},priority:TaskPriority.High));}))).WaitAsync(Limit);await Task.WhenAll(tasks).WaitAsync(Limit);Assert.Equal(200,count);Assert.Equal(0,queue.PendingCount);
    }
}
