using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Queue.Continuous;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class ContinuousControlTests
{
    [Fact] public async Task EnqueueLatest_ConcurrentReplacements_SettleAllTasks()
    {
        var diagnostics = new TitanDiagnostics(); await using var queue = new PriorityTaskQueue(diagnostics); queue.Start();
        using var blocker = new QueueBlocker(queue); await blocker.Started;
        var key = new ContinuousControlKey("Playbacks","1","Level"); int executions = 0;
        var tasks = new System.Collections.Concurrent.ConcurrentBag<Task<ContinuousUpdateResult>>();
        await Task.WhenAll(Enumerable.Range(0,10).Select(_ => Task.Run(() => { for(int i=0;i<100;i++) tasks.Add(queue.EnqueueLatest(key,_ => { Interlocked.Increment(ref executions); return Task.CompletedTask; },"Test")); }))).WaitAsync(Limit);
        Assert.Equal(1,queue.PendingCount); blocker.Release();
        var results = await Task.WhenAll(tasks).WaitAsync(Limit);
        Assert.Equal(1, executions); Assert.Equal(999,results.Count(x=>x==ContinuousUpdateResult.Superseded)); Assert.Equal(999L,diagnostics.SupersededCommands);
    }
    [Fact] public async Task EnqueueLatest_TwoKeys_KeepFinalValues()
    {
        await using var queue = new PriorityTaskQueue(); queue.Start(); using var blocker = new QueueBlocker(queue); await blocker.Started;
        var values = new List<int>(); var tasks = new List<Task<ContinuousUpdateResult>>();
        for(int i=0;i<100;i++) { int n=i; foreach(var k in new[]{"A","B"}) tasks.Add(queue.EnqueueLatest(new("Playbacks",k,"Level"), _ => { values.Add(n); return Task.CompletedTask; },"Test")); }
        blocker.Release(); var results = await Task.WhenAll(tasks).WaitAsync(Limit); Assert.Equal(new[]{99,99},values); Assert.Equal(198,results.Count(x=>x==ContinuousUpdateResult.Superseded));
    }
}
