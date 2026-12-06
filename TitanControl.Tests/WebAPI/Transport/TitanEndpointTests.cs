using Xunit;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Transport;

namespace TitanControl.Tests.WebAPI.Transport;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class TitanEndpointTests
{

    [Fact]
    public void ContinuousControlKey_DifferentEndpoints_AreNotEqual()
    {
        var a = new ContinuousControlKey("Playbacks", "100", "Level");
        Assert.NotEqual(a, a with { Endpoint = TitanEndpoint.Interactive });
    }

    [Fact]
    public void ContinuousControlKey_DefaultEndpoint_IsNormal()
    {
        Assert.Equal(TitanEndpoint.Normal, new ContinuousControlKey("Playbacks", "100", "Level").Endpoint);
    }

    [Fact]
    public void ContinuousControlKey_SameEndpoint_AreEqual()
    {
        Assert.Equal(new ContinuousControlKey("Playbacks", "100", "Level", TitanEndpoint.Interactive), new ContinuousControlKey("Playbacks", "100", "Level", TitanEndpoint.Interactive));
    }

}
