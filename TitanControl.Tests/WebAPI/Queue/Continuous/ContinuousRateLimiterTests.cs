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
public class ContinuousRateLimiterTests
{
    private static readonly ContinuousControlKey A=new("Playbacks","A","Level"), B=new("Playbacks","B","Level");
    [Fact] public void GetRemainingDelay_EnforcesInterval() {var clock=new TestClock();var limiter=new ContinuousRateLimiter(10,clock);Assert.Equal(TimeSpan.Zero,limiter.GetRemainingDelay(A));limiter.RecordStart(A);Assert.Equal(TimeSpan.FromMilliseconds(100),limiter.GetRemainingDelay(A));clock.Advance(TimeSpan.FromMilliseconds(40));Assert.Equal(TimeSpan.FromMilliseconds(60),limiter.GetRemainingDelay(A));clock.Advance(TimeSpan.FromMilliseconds(60));Assert.Equal(TimeSpan.Zero,limiter.GetRemainingDelay(A));}
    [Fact] public void GetRemainingDelay_KeysIndependent() {var limiter=new ContinuousRateLimiter(10,new TestClock());limiter.RecordStart(A);Assert.Equal(TimeSpan.Zero,limiter.GetRemainingDelay(B));}
    [Fact] public void GetRemainingDelay_Unlimited() {var limiter=new ContinuousRateLimiter(0,new TestClock());limiter.RecordStart(A);Assert.Equal(TimeSpan.Zero,limiter.GetRemainingDelay(A));}
    [Theory] [InlineData(-1.0)] [InlineData(double.NaN)] [InlineData(double.PositiveInfinity)] [InlineData(double.NegativeInfinity)] public void Constructor_InvalidFrequency_Throws(double hz)=>Assert.Throws<ArgumentOutOfRangeException>(()=>new ContinuousRateLimiter(hz));
    [Fact] public void Clear_RemovesHistory() {var limiter=new ContinuousRateLimiter(10,new TestClock());limiter.RecordStart(A);limiter.Clear();Assert.Equal(TimeSpan.Zero,limiter.GetRemainingDelay(A));}
    [Fact] public void RecordStart_ResetsInterval() {var clock=new TestClock();var limiter=new ContinuousRateLimiter(10,clock);limiter.RecordStart(A);clock.Advance(TimeSpan.FromMilliseconds(70));limiter.RecordStart(A);Assert.Equal(TimeSpan.FromMilliseconds(100),limiter.GetRemainingDelay(A));}
}
