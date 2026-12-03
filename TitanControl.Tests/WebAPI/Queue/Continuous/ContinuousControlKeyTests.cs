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
public class ContinuousControlKeyTests
{
    [Fact] public void Equality_UsesAllFields() { var key = new ContinuousControlKey("Playbacks","1","Level"); Assert.Equal(key,new ContinuousControlKey("Playbacks","1","Level")); Assert.NotEqual(key,new ContinuousControlKey("Masters","1","Level")); Assert.NotEqual(key,new ContinuousControlKey("Playbacks","2","Level")); Assert.NotEqual(key,new ContinuousControlKey("Playbacks","1","Other")); }
}
