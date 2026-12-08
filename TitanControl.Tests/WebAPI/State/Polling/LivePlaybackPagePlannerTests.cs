using Xunit;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;

namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackPagePlannerTests
{
    private static Handle Model(
        int id,
        int page = 0,
        string group = "RollerA") => new()
        {
            TitanId = id,
            Location = new HandleLocation
            {
                Group = group,
                Page = page,
                Index = 0
            }
        };

    [Fact]
    public void Build_SamePage_ReturnsOnePage()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(100),
            Model(101),
            Model(102)
        ]);

        var pages = LivePlaybackPagePlanner.Build(
            [100, 101, 102], index);

        Assert.Single(pages);
    }

    [Fact]
    public void Build_DifferentPages_ReturnsBothPages()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(100, page: 0),
            Model(101, page: 1)
        ]);

        var pages = LivePlaybackPagePlanner.Build(
            [100, 101], index);

        Assert.Equal(2, pages.Length);
    }

    [Fact]
    public void Build_DuplicateLocations_SelectsHighestCoverage()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(100, page: 0),
            Model(100, page: 1),
            Model(101, page: 1),
            Model(102, page: 1)
        ]);

        var pages = LivePlaybackPagePlanner.Build(
            [100, 101, 102], index);

        var page = Assert.Single(pages);

        Assert.Equal(1, page.Page);
    }

    [Fact]
    public void Build_UnknownTitanIds_IgnoresUnknownIds()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(100)
        ]);

        var pages = LivePlaybackPagePlanner.Build(
            [100, 999], index);

        Assert.Single(pages);
    }

    [Fact]
    public void Build_DuplicateSubscriptions_Deduplicates()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(100)
        ]);

        var pages = LivePlaybackPagePlanner.Build(
            [100, 100, 100], index);

        Assert.Single(pages);
    }

    [Fact]
    public void Build_NoSubscriptions_ReturnsEmpty()
    {
        var index = new HandleLocationIndex();

        Assert.Empty(
            LivePlaybackPagePlanner.Build([], index));
    }

    [Fact]
    public void Build_DifferentEndpoints_RemainIsolated()
    {
        var index = new HandleLocationIndex();

        index.Replace(
            TitanEndpoint.Interactive,
            [Model(100)]);

        Assert.Empty(
            LivePlaybackPagePlanner.Build(
                [100], index, TitanEndpoint.Normal));

        Assert.Single(
            LivePlaybackPagePlanner.Build(
                [100], index, TitanEndpoint.Interactive));
    }
}