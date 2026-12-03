using Xunit;
using TitanControl.WebAPI.Data;

namespace TitanControl.Tests.WebAPI.Data;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class HandleReferenceTests
{
    [Fact] public void FromTitanId_FormatsArgument() => Assert.Equal("handle_titanId=42", HandleReference.FromTitanId(42).ToQueryArgument("handle"));
    [Fact] public void FromUserNumber_FormatsArgument() => Assert.Equal("handle_userNumber=7", HandleReference.FromUserNumber(7).ToQueryArgument("handle"));
    [Fact] public void FromAny_PrefersTitanId() => Assert.Equal("handle_titanId=42", HandleReference.FromAny(42, 7).ToQueryArgument("handle"));
    [Fact] public void FromAny_FallsBackToUserNumber() => Assert.Equal("handle_userNumber=7", HandleReference.FromAny(0, 7).ToQueryArgument("handle"));
    [Fact] public void FromTitanIds_FormatsList() => Assert.Equal("handles_titanIdList=1,2,3", HandleReference.FromTitanIds(new[]{1,2,3}).ToQueryArgument("handles"));
}
