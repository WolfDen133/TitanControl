using TitanControl.WebAPI.Dispatching;

namespace TitanControl.WebAPI.Recovery;

public sealed class MomentaryControl
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    private readonly Func<CancellationToken, Task> _press;
    private readonly Func<CancellationToken, Task> _release;

    private int _state;

    public MomentaryControlState State =>
        (MomentaryControlState)Volatile.Read(ref _state);

    public MomentaryControl(
        Func<CancellationToken, Task> press,
        Func<CancellationToken, Task> release)
    {
        ArgumentNullException.ThrowIfNull(press);
        ArgumentNullException.ThrowIfNull(release);

        _press = press;
        _release = release;
    }

    public async Task PressAsync(
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            if (State == MomentaryControlState.Pressed)
                return;

            if (State == MomentaryControlState.ReleaseRequired)
            {
                throw new InvalidOperationException(
                    "The previous control must be released first.");
            }

            SetState(MomentaryControlState.ReleaseRequired);

            try
            {
                await _press(cancellationToken)
                    .ConfigureAwait(false);

                SetState(MomentaryControlState.Pressed);
            }
            catch (Exception ex)
            {
                if (CommandFailureClassifier.Classify(ex) ==
                    CommandFailureDisposition.NotDispatched)
                {
                    SetState(MomentaryControlState.Released);
                }

                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ReleaseAsync(
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            if (State == MomentaryControlState.Released)
                return;

            SetState(MomentaryControlState.ReleaseRequired);

            await _release(cancellationToken)
                .ConfigureAwait(false);

            SetState(MomentaryControlState.Released);
        }
        finally
        {
            _gate.Release();
        }
    }

    private void SetState(MomentaryControlState state)
    {
        Volatile.Write(ref _state, (int)state);
    }
} 