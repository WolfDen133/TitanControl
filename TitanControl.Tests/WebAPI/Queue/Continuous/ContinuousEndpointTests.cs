using Xunit;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.Tests.WebAPI.Helpers;
using static TitanControl.Tests.WebAPI.Helpers.QueueBlocker;

namespace TitanControl.Tests.WebAPI.Queue.Continuous;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class ContinuousEndpointTests
{

    [Fact]
    public async Task EnqueueLatest_DifferentEndpoints_DoNotCoalesce()
    {
        await using var queue = new PriorityTaskQueue(continuousUpdatesPerSecond: 0);
        queue.Start();
        using var blocker = new QueueBlocker(queue);
        await blocker.Started;
        var a = new ContinuousControlKey("Playbacks", "100", "Level", TitanEndpoint.Normal);
        var b = a with { Endpoint = TitanEndpoint.Interactive };
        var order = new List<string>();
        Task<ContinuousUpdateResult> Add(ContinuousControlKey key, string value) => queue.EnqueueLatest(key, _ => { order.Add(value); return Task.CompletedTask; }, "Test");
        var first = Add(a, "Normal");
        var second = Add(b, "Interactive");
        blocker.Release();
        var results = await Task.WhenAll(first, second).WaitAsync(Limit);
        Assert.All(results, result => Assert.Equal(ContinuousUpdateResult.Sent, result));
        Assert.Equal(new[] { "Normal", "Interactive" }, order);
    }

    [Fact]
    public async Task Enqueue_TargetBoundary_SealsBothEndpoints()
    {
        await using var queue = new PriorityTaskQueue(continuousUpdatesPerSecond: 0);
        queue.Start();
        using var blocker = new QueueBlocker(queue);
        await blocker.Started;
        var a = new ContinuousControlKey("Playbacks", "100", "Level", TitanEndpoint.Normal);
        var b = a with { Endpoint = TitanEndpoint.Interactive };
        var order = new List<string>();
        Task<ContinuousUpdateResult> Add(ContinuousControlKey key, string value) => queue.EnqueueLatest(key, _ => { order.Add(value); return Task.CompletedTask; }, "Test");
        var a1 = Add(a, "A1");
        var b1 = Add(b, "B1");
        var trigger = queue.Enqueue(_ => { order.Add("Trigger"); return Task.CompletedTask; }, priority: TaskPriority.High, schedule: new() { Boundary = OrderingBoundary.Target, Target = a });
        var a2 = Add(a, "A2");
        var b2 = Add(b, "B2");
        blocker.Release();
        await Task.WhenAll(a1, b1, trigger, a2, b2).WaitAsync(Limit);
        Assert.Equal(new[] { "A1", "B1", "Trigger", "A2", "B2" }, order);
        Assert.All(new[] { await a1, await b1, await a2, await b2 }, result => Assert.Equal(ContinuousUpdateResult.Sent, result));
    }

}
