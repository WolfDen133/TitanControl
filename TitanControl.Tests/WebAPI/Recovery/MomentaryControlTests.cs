using TitanControl.WebAPI.Recovery;
using TitanControl.WebAPI.Transport;
using Xunit;

namespace TitanControl.Tests.WebAPI.Recovery;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class MomentaryControlTests
{
    [Fact]
    public async Task SuccessfulPressAndRelease()
    {
        var control = new MomentaryControl(
            _ => Task.CompletedTask,
            _ => Task.CompletedTask);

        Assert.Equal(
            MomentaryControlState.Released,
            control.State);

        await control.PressAsync();

        Assert.Equal(
            MomentaryControlState.Pressed,
            control.State);

        await control.ReleaseAsync();

        Assert.Equal(
            MomentaryControlState.Released,
            control.State);
    }

    [Fact]
    public async Task DuplicatePress_OnlyExecutesOnce()
    {
        int presses = 0;

        var control = new MomentaryControl(
            _ =>
            {
                presses++;
                return Task.CompletedTask;
            },
            _ => Task.CompletedTask);

        await control.PressAsync();
        await control.PressAsync();

        Assert.Equal(1, presses);
    }

    [Fact]
    public async Task FailedPress_RequiresRelease()
    {
        var control = new MomentaryControl(
            _ => Task.FromException(
                new HttpRequestException()),
            _ => Task.CompletedTask);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => control.PressAsync());

        Assert.Equal(
            MomentaryControlState.ReleaseRequired,
            control.State);
    }

    [Fact]
    public async Task FailedRelease_RetainsRecoveryObligation()
    {
        var control = new MomentaryControl(
            _ => Task.CompletedTask,
            _ => Task.FromException(
                new HttpRequestException()));

        await control.PressAsync();

        await Assert.ThrowsAsync<HttpRequestException>(
            () => control.ReleaseAsync());

        Assert.Equal(
            MomentaryControlState.ReleaseRequired,
            control.State);
    }

    [Fact]
    public async Task SubsequentRelease_RecoversControl()
    {
        int attempts = 0;

        var control = new MomentaryControl(
            _ => Task.CompletedTask,
            _ =>
            {
                attempts++;

                return attempts == 1
                    ? Task.FromException(
                        new HttpRequestException())
                    : Task.CompletedTask;
            });

        await control.PressAsync();

        await Assert.ThrowsAsync<HttpRequestException>(
            () => control.ReleaseAsync());

        // Explicitly authorised recovery.
        await control.ReleaseAsync();

        Assert.Equal(2, attempts);

        Assert.Equal(
            MomentaryControlState.Released,
            control.State);
    }

    [Fact]
    public async Task ReleasedControl_DoesNotSendRelease()
    {
        int releases = 0;

        var control = new MomentaryControl(
            _ => Task.CompletedTask,
            _ =>
            {
                releases++;
                return Task.CompletedTask;
            });

        await control.ReleaseAsync();

        Assert.Equal(0, releases);
    }

    [Fact]
    public async Task PendingRelease_PreventsAnotherPress()
    {
        var control = new MomentaryControl(
            _ => Task.FromException(
                new HttpRequestException()),
            _ => Task.CompletedTask);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => control.PressAsync());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => control.PressAsync());
    }

    [Fact]
    public async Task ConcurrentPresses_AreSerialised()
    {
        int presses = 0;

        var control = new MomentaryControl(
            async token =>
            {
                Interlocked.Increment(ref presses);

                await Task.Delay(20, token);
            },
            _ => Task.CompletedTask);

        await Task.WhenAll(
            Enumerable.Range(0, 20)
                .Select(_ => control.PressAsync()));

        Assert.Equal(1, presses);
    }
}