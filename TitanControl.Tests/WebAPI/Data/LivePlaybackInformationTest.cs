using System.Text.Json;
using TitanControl.WebAPI.Data.Model;
using Xunit;

namespace TitanControl.Tests.WebAPI.Data;

[Trait("Project", "WebAPI")]
[Trait("Category", "Unit")]
public class LivePlaybackInformationTests
{
    private static Handle CreateHandle(string json)
    {
        return new Handle
        {
            TitanId = 2754,
            Information =
                JsonSerializer.Deserialize<JsonElement[]>(json)
        };
    }

    [Fact]
    public void GetLivePlaybackInformation_ValidInformation_ReturnsModel()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": 2754,
                    "Level": 0.5,
                    "State": 1,
                    "LiveCue": 2755,
                    "Stream": 0
                }
            ]
            """);

        var result = handle.GetLivePlaybackInformation();

        Assert.NotNull(result);
        Assert.Equal(2754, result.Id);
        Assert.Equal(0.5f, result.Level);
        Assert.Equal(2755, result.LiveCue);
    }

    [Fact]
    public void GetLivePlaybackInformation_NoInformation_ReturnsNull()
    {
        var handle = new Handle
        {
            TitanId = 2754
        };

        Assert.Null(handle.GetLivePlaybackInformation());
    }

    [Fact]
    public void GetLivePlaybackInformation_ProgrammedInformation_ReturnsNull()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": 2754,
                    "Priority": 50,
                    "Cues": [2755]
                }
            ]
            """);

        Assert.Null(handle.GetLivePlaybackInformation());
    }

    [Fact]
    public void GetLivePlaybackInformation_DifferentTitanId_ReturnsNull()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": 9999,
                    "Level": 0.5,
                    "State": 1,
                    "LiveCue": 2755,
                    "Stream": 0
                }
            ]
            """);

        Assert.Null(handle.GetLivePlaybackInformation());
    }

    [Fact]
    public void GetLivePlaybackInformation_MalformedId_ReturnsNull()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": "invalid",
                    "Level": 0.5,
                    "State": 1,
                    "LiveCue": 2755,
                    "Stream": 0
                }
            ]
            """);

        Assert.Null(handle.GetLivePlaybackInformation());
    }

    [Fact]
    public void GetLivePlaybackInformation_MalformedEntry_SkipsToValidEntry()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": 2754,
                    "Level": 0.8,
                    "State": 1,
                    "LiveCue": 2755,
                    "Stream": 0,
                    "FadeDuration": "invalid"
                },
                {
                    "Id": 2754,
                    "Level": 0.5,
                    "State": 1,
                    "LiveCue": 2755,
                    "Stream": 0
                }
            ]
            """);

        var result = handle.GetLivePlaybackInformation();

        Assert.NotNull(result);
        Assert.Equal(0.5f, result.Level);
    }

    [Fact]
    public void LiveLevel_ZeroLevel_ReturnsZero()
    {
        var handle = CreateHandle("""
            [
                {
                    "Id": 2754,
                    "Level": 0,
                    "State": 0,
                    "LiveCue": -1,
                    "Stream": 0
                }
            ]
            """);

        Assert.NotNull(handle.LiveLevel);
        Assert.Equal(0f, handle.LiveLevel.Value);
    }
}