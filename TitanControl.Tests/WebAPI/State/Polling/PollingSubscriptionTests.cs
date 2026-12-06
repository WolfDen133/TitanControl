using Xunit;
using TitanControl.WebAPI.State.Polling;
namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class PollingSubscriptionTests
{
    [Fact]
    public void Dispose_InvokesUnsubscribeOnce()
    {
        int calls = 0;
        var subscription = new PollingSubscription(() => calls++);
        subscription.Dispose();
        subscription.Dispose();
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Dispose_ConcurrentCalls_UnsubscribesOnce()
    {
        int calls = 0;
        var subscription = new PollingSubscription(() => Interlocked.Increment(ref calls));
        Parallel.For(0, 100, _ => subscription.Dispose());
        Assert.Equal(1, calls);
    }
}
