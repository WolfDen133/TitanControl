using TitanControl.WebAPI.Data;

namespace TitanControl.Helper
{
    public class HandleHelper
    {
        public static string ToFormattedString(HandleType type)
        {
            return type switch
            {
                HandleType.Fixture => "Fixture",
                HandleType.Group => "Group",
                HandleType.Cue => "Cue",
                HandleType.CueList => "Cue List",
                HandleType.Chase => "Chase",
                HandleType.Track => "Track",
                HandleType.Palette => "Pallet",
                HandleType.Macro => "Macro",
                HandleType.Master => "Master",
                HandleType.Scene => "Scene",
                HandleType.Rate => "Rate",
                HandleType.PlaybackGroup => "Playback Group",
                _ => "Unknown"
            };
        }

        public static bool IsValidHandleType(HandleType type)
        {
            return
                type is HandleType.Cue ||
                type is HandleType.CueList ||
                type is HandleType.Chase ||
                type is HandleType.Group ||
                type is HandleType.Macro ||
                type is HandleType.Master ||
                type is HandleType.Rate ||
                type is HandleType.Palette;
        }
    }
}
