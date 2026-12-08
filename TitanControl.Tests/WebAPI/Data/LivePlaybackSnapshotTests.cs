using Xunit;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Snapshots;

namespace TitanControl.Tests.WebAPI.State.Snapshots;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackSnapshotTests
{
    private static LivePlaybackInformation Model() => new()
    {
        Id = 2754,
        Level = 0.5f,
        State = 1,

        LiveCue = 2755,
        NextCue = 2756,

        CueProgress = 0.75f,
        EffectRateMultiplier = 1.5f,
        ManualCrossfadeLevel = 0.25f,

        FadeDuration = TimeSpan.FromSeconds(2),
        FadePosition = TimeSpan.FromSeconds(1.5),

        Stream = 0,
        TimeStamp = "739954.21:22:16.0876273",

        ActiveCues = [2755, 2756]
    };

    [Fact]
    public void FromModel_CopiesAllProperties()
    {
        var model = Model();

        var snapshot = LivePlaybackSnapshot.FromModel(model);

        Assert.Equal(model.Id, snapshot.TitanId);
        Assert.Equal(model.Level, snapshot.Level);
        Assert.Equal(model.State, snapshot.State);

        Assert.Equal(model.LiveCue, snapshot.LiveCue);
        Assert.Equal(model.NextCue, snapshot.NextCue);

        Assert.Equal(model.CueProgress, snapshot.CueProgress);

        Assert.Equal(
            model.EffectRateMultiplier,
            snapshot.EffectRateMultiplier);

        Assert.Equal(
            model.ManualCrossfadeLevel,
            snapshot.ManualCrossfadeLevel);

        Assert.Equal(model.FadeDuration, snapshot.FadeDuration);
        Assert.Equal(model.FadePosition, snapshot.FadePosition);

        Assert.Equal(model.Stream, snapshot.Stream);
        Assert.Equal(model.TimeStamp, snapshot.TimeStamp);

        Assert.Equal(
            model.ActiveCues!,
            snapshot.ActiveCues.ToArray());
    }

    [Fact]
    public void FromModel_NullModel_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => LivePlaybackSnapshot.FromModel(null!));
    }

    [Fact]
    public void FromModel_SourceArrayChanged_DoesNotModifySnapshot()
    {
        var model = Model();

        var snapshot = LivePlaybackSnapshot.FromModel(model);

        model.ActiveCues![0] = 9999;

        Assert.Equal(
            new[] { 2755, 2756 },
            snapshot.ActiveCues.ToArray());
    }

    [Fact]
    public void FromModel_NullActiveCues_ReturnsEmptyCollection()
    {
        var model = new LivePlaybackInformation
        {
            Id = 2754,
            ActiveCues = null
        };

        var snapshot = LivePlaybackSnapshot.FromModel(model);

        Assert.False(snapshot.ActiveCues.IsDefault);
        Assert.Empty(snapshot.ActiveCues);
    }

    [Fact]
    public void ContentEquals_IdenticalValues_ReturnsTrue()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());
        var second = LivePlaybackSnapshot.FromModel(Model());

        Assert.True(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_NullSnapshot_ReturnsFalse()
    {
        var snapshot = LivePlaybackSnapshot.FromModel(Model());

        Assert.False(snapshot.ContentEquals(null));
    }

    [Fact]
    public void ContentEquals_DifferentTimestamp_ReturnsTrue()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            TimeStamp = "739954.21:22:17.0876273"
        };

        Assert.True(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentActiveCues_ReturnsFalse()
    {
        var model = Model();

        var first = LivePlaybackSnapshot.FromModel(model);

        model.ActiveCues![0] = 9999;

        var second = LivePlaybackSnapshot.FromModel(model);

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentCueOrder_ReturnsFalse()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            ActiveCues = [2756, 2755]
        };

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentLevel_ReturnsFalse()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            Level = 0.75f
        };

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentStream_ReturnsFalse()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            Stream = 1
        };

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentTitanId_ReturnsFalse()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            TitanId = 9999
        };

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DifferentLiveCue_ReturnsFalse()
    {
        var first = LivePlaybackSnapshot.FromModel(Model());

        var second = first with
        {
            LiveCue = 2756
        };

        Assert.False(first.ContentEquals(second));
    }

    [Fact]
    public void ContentEquals_DefaultAndEmptyArrays_ReturnsTrue()
    {
        var first = new LivePlaybackSnapshot
        {
            TitanId = 2754,
            ActiveCues = default
        };

        var second = new LivePlaybackSnapshot
        {
            TitanId = 2754
        };

        Assert.True(first.ContentEquals(second));
    }

    [Fact]
    public void WithExpression_DoesNotModifyOriginalSnapshot()
    {
        var original = LivePlaybackSnapshot.FromModel(Model());

        var updated = original with
        {
            Level = 1.0f,
            ActiveCues = [9999]
        };

        Assert.Equal(0.5f, original.Level);
        Assert.Equal(
            new[] { 2755, 2756 },
            original.ActiveCues.ToArray());

        Assert.Equal(1.0f, updated.Level);
        Assert.Equal(
            new[] { 9999 },
            updated.ActiveCues.ToArray());
    }
}