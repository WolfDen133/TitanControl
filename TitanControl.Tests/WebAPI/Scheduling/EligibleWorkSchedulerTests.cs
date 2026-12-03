using Xunit;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;
using TitanControl.WebAPI.Queue.Scheduling;

namespace TitanControl.Tests.WebAPI.Scheduling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class EligibleWorkSchedulerTests
{
    private static IWorkItem Item(string name)=>new WorkItem<bool>(_=>Task.FromResult(true),name,"Tests",0,default);
    [Fact] public void Enqueue_PriorityAndSequence_SortsCorrectly() { var s=new EligibleWorkScheduler(); var a=Item("A");var b=Item("B");var c=Item("C");s.Enqueue(c,(1,0));s.Enqueue(b,(0,2));s.Enqueue(a,(0,1));Assert.Same(a,s.Dequeue());Assert.Same(b,s.Dequeue());Assert.Same(c,s.Dequeue());Assert.Equal(0,s.Count); }
    [Fact] public void TryDequeueEligible_DelayedHead_SelectsReady() {var s=new EligibleWorkScheduler();var a=Item("A");var b=Item("B");s.Enqueue(a,(0,1));s.Enqueue(b,(0,2));Assert.True(s.TryDequeueEligible(x=>ReferenceEquals(x,a)?TimeSpan.FromSeconds(1):TimeSpan.Zero,out var item,out _));Assert.Same(b,item);Assert.Same(a,s.Dequeue());}
    [Fact] public void TryDequeueEligible_AllDelayed_ReturnsMinimum() {var s=new EligibleWorkScheduler();s.Enqueue(Item("A"),(0,1));s.Enqueue(Item("B"),(0,2));Assert.False(s.TryDequeueEligible(x=>TimeSpan.FromMilliseconds(x.OperationName=="A"?100:20),out var item,out var delay));Assert.Null(item);Assert.Equal(TimeSpan.FromMilliseconds(20),delay);Assert.Equal(2,s.Count);}
    [Fact] public void TryDequeueEligible_Empty_ReturnsInfinite() {var s=new EligibleWorkScheduler();Assert.False(s.TryDequeueEligible(_=>TimeSpan.Zero,out var item,out var delay));Assert.Null(item);Assert.Equal(Timeout.InfiniteTimeSpan,delay);Assert.Throws<InvalidOperationException>(()=>s.Dequeue());}
}
