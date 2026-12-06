using Xunit;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class PollingKeyTests
{
    private static PollingKey Key(int page = 0, TitanEndpoint endpoint = TitanEndpoint.Normal) =>
        new(PollingKind.Handles, endpoint, HandleGroupId: "Playbacks", PageIndex: page);

    [Fact] public void DifferentPages_AreNotEqual() => Assert.NotEqual(Key(0), Key(1));
    [Fact] public void IdenticalQueries_AreEqual() => Assert.Equal(Key(), Key());
    [Fact] public void DifferentEndpoints_AreNotEqual() => Assert.NotEqual(Key(), Key(endpoint: TitanEndpoint.Interactive));
}
