using TitanControl.WebAPI.Queue;
namespace TitanControl.Tests.WebAPI.Helpers;
internal sealed class QueueBlocker : IDisposable
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
    private readonly TaskCompletionSource<bool> _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Completion { get; }
    public QueueBlocker(PriorityTaskQueue queue)
    {
        Completion = queue.Enqueue(async token => {
            _started.TrySetResult(true);
            await _release.Task.WaitAsync(token);
        }, priority: TaskPriority.High);
    }
    public Task Started => _started.Task.WaitAsync(Limit);
    public void Release() => _release.TrySetResult(true);
    public void Dispose() => Release();
}
