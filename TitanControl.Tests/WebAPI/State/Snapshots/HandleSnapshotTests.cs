using Xunit;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Snapshots;

namespace TitanControl.Tests.WebAPI.State.Snapshots;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class HandleSnapshotTests
{
    private static Handle Model() => new Handle { TitanId = 100, UserNumber = "1", Type = HandleType.Cue, Legend = "Test", Notes = "Notes", Halo = "#FF000000", Icon = "Icon", Selected = true, Active = true, Properties = new() { ["key"] = "value" }, Links = new[] { "link" } };

    [Fact]
    public void FromModel_CopiesAllProperties()
    {
        var h = HandleSnapshot.FromModel(Model());
        Assert.Equal(100, h.TitanId);
        Assert.Equal("1", h.UserNumber);
        Assert.Equal(HandleType.Cue, h.Type);
        Assert.Equal("Test", h.Legend);
        Assert.Equal("Notes", h.Notes);
        Assert.Equal("#FF000000", h.Halo);
        Assert.Equal("Icon", h.Icon);
        Assert.True(h.Selected);
        Assert.True(h.Active);
        Assert.Equal("value", h.Properties["key"]);
        Assert.Equal(new[] { "link" }, h.Links.ToArray());
    }

    [Fact]
    public void FromModel_PropertiesChanged_DoesNotModifySnapshot()
    {
        var model = Model();
        var h = HandleSnapshot.FromModel(model);
        model.Properties["key"] = "changed";
        model.Links[0] = "changed";
        Assert.Equal("value", h.Properties["key"]);
        Assert.Equal("link", h.Links[0]);
    }

    [Fact]
    public void ContentEquals_IdenticalProperties_ReturnsTrue()
    {
        Assert.True(HandleSnapshot.FromModel(Model()).ContentEquals(HandleSnapshot.FromModel(Model())));
    }

    [Fact]
    public void ContentEquals_SelectionChanged_ReturnsFalse()
    {
        var model = Model();
        var h = HandleSnapshot.FromModel(model);
        model.Selected = false;
        Assert.False(h.ContentEquals(HandleSnapshot.FromModel(model)));
    }

}
