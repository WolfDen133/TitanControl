namespace TitanControl.WebAPI.Connection;

public sealed class TitanConnectionChangedEventArgs : EventArgs
{
    public TitanConnectionResult Previous { get; }

    public TitanConnectionResult Current { get; }

    public TitanConnectionChangedEventArgs(
        TitanConnectionResult previous,
        TitanConnectionResult current)
    {
        Previous = previous;
        Current = current;
    }
}