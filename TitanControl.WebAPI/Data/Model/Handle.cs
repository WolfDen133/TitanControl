using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using TitanControl.WebAPI.Data.Conversion;

namespace TitanControl.WebAPI.Data.Model
{
    public class Handle
    {
        /// <summary>
        /// Gets or sets the titan ID for the item linked to this handle..
        /// </summary>
        public int TitanId { get; set; }

        [JsonPropertyName("userNumber")]
        public string UserNumber { get; set; } = string.Empty;

        [JsonPropertyName("properties")]
        public Dictionary<string, string> Properties { get; set; } = null!;

        /// <summary>
        /// Gets or sets the type of this handle such a fixtureHandle, cueListHandle etc.
        /// </summary>
        [JsonConverter(typeof(HandleTypeConverter))]
        public HandleType Type { get; set; }

        /// <summary>
        /// Gets or sets the legend of the item linked to this handle.
        /// </summary>
        public string? Legend { get; set; }

        /// <summary>
        /// Gets or sets the notes related to this handle.
        /// </summary>
        public string Notes { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the halo colour for this handle in the form #AARRGGBB
        /// </summary>
        /// <remarks>
        /// The halo colour is represented as a hex number in the form #AARRGGBB with Alpha, Red, Green and Blue components.
        /// 
        /// Please take note that CSS colours are in the form #RRGGBBAA and so the halo string
        /// will require converting when used with CSS.
        /// </remarks>
        public string? Halo { get; set; }

        /// <summary>
        /// Gets the icon for this handle.
        /// </summary>
        public string? Icon { get; set; }

        /// <summary>
        /// Gets whether this handle has been selected.
        /// </summary>
        /// <remarks>
        /// This will indicate whether the handle is selected by WebAPI not nesaserily by the console.
        /// </remarks>
        public bool Selected { get; set; }

        /// <summary>
        /// Gets whether this handle is considered active such as with a playback whether it is loaded.
        /// </summary>
        public bool Active { get; set; }

        [JsonPropertyName("Links")]
        public string[] Links { get; set; } = new string[0];

        [JsonPropertyName("information")]
        public JsonElement[]? Information { get; set; }

        [JsonPropertyName("handleLocation")]
        public HandleLocation? Location { get; set; }

        [JsonIgnore]
        public float? LiveLevel =>
            GetLivePlaybackInformation()?.Level;

        public LivePlaybackInformation? GetLivePlaybackInformation()
        {
            if (Information is null)
                return null;

            foreach (var item in Information)
            {
                if (!IsLivePlaybackInformation(item))
                    continue;

                try
                {
                    return item.Deserialize<LivePlaybackInformation>();
                }
                catch (JsonException)
                {
                    // An invalid information entry should not prevent
                    // subsequent entries from being processed.
                    continue;
                }
            }

            return null;
        }

        private bool IsLivePlaybackInformation(JsonElement item)
        {
            if (item.ValueKind != JsonValueKind.Object)
                return false;

            return
                item.TryGetProperty("Id", out var id) &&
                id.ValueKind == JsonValueKind.Number &&
                id.TryGetInt32(out int playbackId) &&
                playbackId == TitanId &&

                item.TryGetProperty("Level", out var level) &&
                level.ValueKind == JsonValueKind.Number &&
                level.TryGetSingle(out float levelValue) &&
                float.IsFinite(levelValue) &&

                item.TryGetProperty("LiveCue", out var liveCue) &&
                liveCue.ValueKind == JsonValueKind.Number &&
                liveCue.TryGetInt32(out _) &&

                item.TryGetProperty("State", out var state) &&
                state.ValueKind == JsonValueKind.Number &&
                state.TryGetInt32(out _) &&

                item.TryGetProperty("Stream", out var stream) &&
                stream.ValueKind == JsonValueKind.Number &&
                stream.TryGetInt32(out _);
        }
    }
}
