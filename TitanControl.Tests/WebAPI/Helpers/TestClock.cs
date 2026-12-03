namespace TitanControl.Tests.WebAPI.Helpers;
internal sealed class TestClock : TimeProvider
{
    private long _timestamp;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => Interlocked.Read(ref _timestamp);
    public void Advance(TimeSpan duration) => Interlocked.Add(ref _timestamp, duration.Ticks);
}
