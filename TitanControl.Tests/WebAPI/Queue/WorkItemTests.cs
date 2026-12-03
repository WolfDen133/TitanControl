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
public class WorkItemTests
{
    private static WorkItem<int> Item(Func<CancellationToken, Task<int>> work, CancellationToken token = default) => new(work, "Test", "Tests", 0, token);
    [Fact] public async Task ExecuteAsync_ReturnsResult() { var item = Item(_ => Task.FromResult(42)); await item.ExecuteAsync(default).WaitAsync(Limit); Assert.Equal(42, await item.Task.WaitAsync(Limit)); }
    [Fact] public async Task ExecuteAsync_PropagatesFailure() { var item = Item(_ => Task.FromException<int>(new InvalidOperationException())); await item.ExecuteAsync(default).WaitAsync(Limit); await Assert.ThrowsAsync<InvalidOperationException>(() => item.Task); }
    [Fact] public async Task ExecuteAsync_CallerCancelled_DoesNotRun() { using var cts = new CancellationTokenSource(); cts.Cancel(); var item = Item(_ => throw new Exception("Executed"), cts.Token); await item.ExecuteAsync(default); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => item.Task); }
    [Fact] public async Task TryComplete_CompletesWithoutExecuting() { var item = Item(_ => throw new Exception("Executed")); Assert.True(item.TryComplete(99)); Assert.Equal(99, await item.Task); Assert.False(item.TryComplete(100)); }
    [Fact] public async Task TryComplete_CancelledCaller_CancelsTask() { using var cts = new CancellationTokenSource(); var item = Item(_ => Task.FromResult(0), cts.Token); cts.Cancel(); item.TryComplete(99); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => item.Task); }
    [Fact] public async Task Fail_PropagatesException() { var item = Item(_ => Task.FromResult(0)); item.Fail(new InvalidOperationException()); await Assert.ThrowsAsync<InvalidOperationException>(() => item.Task); }
}
