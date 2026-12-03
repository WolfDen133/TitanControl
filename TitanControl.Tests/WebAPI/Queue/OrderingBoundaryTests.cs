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
public class OrderingBoundaryTests
{
    [Theory] [InlineData(OrderingBoundary.Global)] [InlineData(OrderingBoundary.Target)] [InlineData(OrderingBoundary.None)]
    public async Task Enqueue_Boundary_ControlsReplacement(OrderingBoundary boundary)
    {
        await using var queue = new PriorityTaskQueue(); queue.Start(); using var blocker = new QueueBlocker(queue); await blocker.Started;
        var a=new ContinuousControlKey("Playbacks","A","Level"); var b=new ContinuousControlKey("Playbacks","B","Level"); var order=new List<string>();
        Task<ContinuousUpdateResult> Add(ContinuousControlKey key,string value)=>queue.EnqueueLatest(key,_=>{order.Add(value);return Task.CompletedTask;},"Test");
        var a1=Add(a,"A1"); var b1=Add(b,"B1"); var trigger=queue.Enqueue(_=>{order.Add("Trigger");return Task.CompletedTask;},priority:TaskPriority.High,schedule:new(){Boundary=boundary,Target=a}); var a2=Add(a,"A2"); var b2=Add(b,"B2");
        blocker.Release(); await Task.WhenAll(a1,b1,trigger,a2,b2).WaitAsync(Limit);
        string[] expected=boundary switch {OrderingBoundary.Global=>new[]{"A1","B1","Trigger","A2","B2"},OrderingBoundary.Target=>new[]{"A1","B2","Trigger","A2"},_=>new[]{"A2","B2","Trigger"}};
        Assert.Equal(expected,order);
    }
}
