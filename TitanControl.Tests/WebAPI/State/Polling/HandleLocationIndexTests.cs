
using global::TitanControl.WebAPI.State.Polling;
using global::TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Data.Model;
using Xunit;

namespace TitanControl.Tests.WebAPI.State.Polling;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class HandleLocationIndexTests
{
    private static Handle Model(
        int id,
        string group = "RollerA",
        int page = 0,
        int index = 0) => new()
        {
            TitanId = id,
            Location = new HandleLocation
            {
                Group = group,
                Page = page,
                Index = index
            }
        };

    [Fact]
    public void Replace_PreservesMultipleLocations()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(2754, page: 0),
        Model(2754, page: 1)
        ]);

        Assert.Equal(2, index.GetLocations(2754).Length);
    }

    [Fact]
    public void Replace_DeduplicatesIdenticalLocations()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(2754),
        Model(2754)
        ]);

        Assert.Single(index.GetLocations(2754));
    }

    [Fact]
    public void Replace_UpdatesRelocatedHandle()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(2754, page: 0)
        ]);

        index.Replace(TitanEndpoint.Normal,
        [
            Model(2754, page: 3)
        ]);

        var location = Assert.Single(index.GetLocations(2754));

        Assert.Equal(3, location.Page);
    }

    [Fact]
    public void Replace_RemovesMissingHandles()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal, [Model(2754)]);

        index.Replace(TitanEndpoint.Normal, []);

        Assert.Empty(index.GetLocations(2754));
    }

    [Fact]
    public void Replace_IgnoresInvalidLocations()
    {
        var index = new HandleLocationIndex();

        index.Replace(TitanEndpoint.Normal,
        [
            Model(2754, page: -1),
        Model(2755, group: ""),
        Model(2756, index: -1),
        Model(2757)
        ]);

        Assert.Empty(index.GetLocations(2754));
        Assert.Empty(index.GetLocations(2755));
        Assert.Empty(index.GetLocations(2756));
        Assert.Single(index.GetLocations(2757));
    }

    [Fact]
    public void Replace_IsolatesEndpoints()
    {
        var index = new HandleLocationIndex();

        index.Replace(
            TitanEndpoint.Normal,
            [Model(2754, page: 0)]);

        index.Replace(
            TitanEndpoint.Interactive,
            [Model(2754, page: 3)]);

        Assert.Equal(0,
            Assert.Single(index.GetLocations(2754)).Page);

        Assert.Equal(3,
            Assert.Single(index.GetLocations(
                2754, TitanEndpoint.Interactive)).Page);
    }
}

