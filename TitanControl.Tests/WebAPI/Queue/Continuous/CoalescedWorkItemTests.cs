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
public class CoalescedWorkItemTests
{
    [Fact] public async Task Replace_CompletesOldAndExecutesNew()
    {
        int executions = 0;
        WorkItem<ContinuousUpdateResult> Make() => new(_ => { executions++; return Task.FromResult(ContinuousUpdateResult.Sent); }, "Test", "Tests", 0, default);
        var old = Make(); var next = Make(); var slot = new CoalescedWorkItem(new("Playbacks","1","Level"),old);
        Assert.True(slot.Replace(next)); Assert.Equal(ContinuousUpdateResult.Superseded,await old.Task);
        await slot.ExecuteAsync(default).WaitAsync(Limit); Assert.Equal(ContinuousUpdateResult.Sent,await next.Task); Assert.Equal(1,executions);
    }
}
