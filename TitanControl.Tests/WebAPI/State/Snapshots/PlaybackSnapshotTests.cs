using Xunit;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Snapshots;

namespace TitanControl.Tests.WebAPI.State.Snapshots;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class PlaybackSnapshotTests
{
    private static Playback Model() => new Playback { Id = 100, IconId = 2, Legend = "Test", Loaded = true, Priority = 3, Cues = new[] { 1, 2 } };

    [Fact]
    public void FromModel_CopiesAllProperties()
    {
        var p = PlaybackSnapshot.FromModel(Model());
        Assert.Equal(100, p.Id);
        Assert.Equal(2, p.IconId);
        Assert.Equal("Test", p.Legend);
        Assert.True(p.Loaded);
        Assert.Equal(3, p.Priority);
        Assert.Equal(new[] { 1, 2 }, p.Cues.ToArray());
    }

    [Fact]
    public void FromModel_CueArrayChanged_DoesNotModifySnapshot()
    {
        var model = Model();
        var p = PlaybackSnapshot.FromModel(model);
        model.Cues[0] = 999;
        model.Legend = "Changed";
        Assert.Equal(new[] { 1, 2 }, p.Cues.ToArray());
        Assert.Equal("Test", p.Legend);
    }

    [Fact]
    public void ContentEquals_IdenticalValues_ReturnsTrue()
    {
        Assert.True(PlaybackSnapshot.FromModel(Model()).ContentEquals(PlaybackSnapshot.FromModel(Model())));
    }

    [Fact]
    public void ContentEquals_DifferentCueIds_ReturnsFalse()
    {
        var model = Model();
        var p = PlaybackSnapshot.FromModel(model);
        model.Cues[0] = 999;
        Assert.False(p.ContentEquals(PlaybackSnapshot.FromModel(model)));
    }

}
