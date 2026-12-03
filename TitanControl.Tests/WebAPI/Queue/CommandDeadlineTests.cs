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
public class CommandDeadlineTests
{
    [Fact] public async Task Enqueue_ExpiredCommand_DoesNotExecute()
    {
        var diagnostics = new TitanDiagnostics(); await using var queue = new PriorityTaskQueue(diagnostics); queue.Start(); using var blocker = new QueueBlocker(queue); await blocker.Started;
        var expired=queue.Enqueue(_=>throw new Exception("Executed"),priority:TaskPriority.High,schedule:new(){MaxQueueAge=TimeSpan.FromMilliseconds(20)});
        await Task.Delay(100); blocker.Release(); await Assert.ThrowsAsync<CommandExpiredException>(()=>expired.WaitAsync(Limit)); Assert.Equal(1L,diagnostics.ExpiredCommands);
    }
}
