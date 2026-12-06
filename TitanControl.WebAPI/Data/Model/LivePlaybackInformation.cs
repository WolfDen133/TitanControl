using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Data.Model
{
    public sealed class LivePlaybackInformation
    {
        public int Id { get; init; }

        public float Level { get; init; }

        public int State { get; init; }

        public int LiveCue { get; init; }

        public int NextCue { get; init; }

        public float CueProgress { get; init; }

        public float EffectRateMultiplier { get; init; }

        public float ManualCrossfadeLevel { get; init; }

        public TimeSpan FadeDuration { get; init; }

        public TimeSpan FadePosition { get; init; }

        public int Stream { get; init; }

        public string? TimeStamp { get; init; }

        public int[]? ActiveCues { get; init; }
    }
}
