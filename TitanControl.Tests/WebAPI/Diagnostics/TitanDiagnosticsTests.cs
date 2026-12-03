using Xunit;
using TitanControl.WebAPI.Diagnostics;

namespace TitanControl.Tests.WebAPI.Diagnostics;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanDiagnosticsTests
{
    [Fact] public void EmptySnapshot_HasZeroSamples() {var d=new TitanDiagnostics();Assert.Equal(0,d.GetQueueLatency().SampleCount);Assert.Equal(0,d.GetHttpLatency().SampleCount);}
    [Fact] public void Record_QueuePercentiles_AreCalculated() {var d=new TitanDiagnostics();foreach(int ms in new[]{10,20,30,40,50})d.Record(new CommandMeasurement("Test",TimeSpan.FromMilliseconds(ms),TimeSpan.FromMilliseconds(5),CommandOutcome.Succeeded));var s=d.GetQueueLatency();Assert.Equal(5,s.SampleCount);Assert.Equal(30d,s.P50Ms,6);Assert.Equal(48d,s.P95Ms,6);}
    [Fact] public void Record_RollingBuffer_IsBounded() {var d=new TitanDiagnostics();for(int i=0;i<2100;i++)d.Record(new CommandMeasurement("Test",TimeSpan.FromMilliseconds(i),TimeSpan.Zero,CommandOutcome.Succeeded));Assert.Equal(2048,d.GetQueueLatency().SampleCount);}
    [Fact] public void Record_PerQueueSnapshot_Filters() {var d=new TitanDiagnostics();d.Record(new CommandMeasurement("A",TimeSpan.FromMilliseconds(10),TimeSpan.Zero,CommandOutcome.Succeeded,"Control"));d.Record(new CommandMeasurement("B",TimeSpan.FromMilliseconds(100),TimeSpan.Zero,CommandOutcome.Succeeded,"Background"));Assert.Equal(10d,d.GetQueueLatency("Control").P95Ms,6);Assert.Equal(100d,d.GetQueueLatency("Background").P95Ms,6);}
}
