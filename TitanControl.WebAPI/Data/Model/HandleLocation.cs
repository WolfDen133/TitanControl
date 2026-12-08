using System.Text.Json.Serialization;

namespace TitanControl.WebAPI.Data.Model;

public sealed record HandleLocation
{
    [JsonPropertyName("group")]
    public string Group { get; init; } = string.Empty;

    [JsonPropertyName("page")]
    public int Page { get; init; } = -1;

    [JsonPropertyName("index")]
    public int Index { get; init; } = -1;

    [JsonIgnore]
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Group) &&
        Page >= 0 &&
        Index >= 0;
}