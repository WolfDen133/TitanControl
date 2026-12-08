using System.Collections.Immutable;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.WebAPI.State.Snapshots
{
    /// <summary>
    /// Represents an immutable observation of a playback's
    /// runtime state.
    /// </summary>
    public sealed record LivePlaybackSnapshot
    {
        public required int TitanId { get; init; }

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

        public ImmutableArray<int> ActiveCues { get; init; }
            = ImmutableArray<int>.Empty;

        /// <summary>
        /// Creates an immutable snapshot from a live playback
        /// information transport model.
        /// </summary>
        internal static LivePlaybackSnapshot FromModel(
            LivePlaybackInformation information)
        {
            ArgumentNullException.ThrowIfNull(information);

            return new LivePlaybackSnapshot
            {
                TitanId = information.Id,

                Level = information.Level,

                State = information.State,

                LiveCue = information.LiveCue,

                NextCue = information.NextCue,

                CueProgress = information.CueProgress,

                EffectRateMultiplier =
                    information.EffectRateMultiplier,

                ManualCrossfadeLevel =
                    information.ManualCrossfadeLevel,

                FadeDuration = information.FadeDuration,

                FadePosition = information.FadePosition,

                Stream = information.Stream,

                TimeStamp = information.TimeStamp,

                ActiveCues =
                    information.ActiveCues?.ToImmutableArray()
                    ?? ImmutableArray<int>.Empty
            };
        }

        /// <summary>
        /// Determines whether another snapshot represents
        /// the same meaningful playback state.
        /// </summary>
        public bool ContentEquals(LivePlaybackSnapshot? other)
        {
            if (other is null)
                return false;

            if (ReferenceEquals(this, other))
                return true;

            return
                TitanId == other.TitanId &&
                Stream == other.Stream &&
                Level.Equals(other.Level) &&
                State == other.State &&
                LiveCue == other.LiveCue &&
                NextCue == other.NextCue &&
                CueProgress.Equals(other.CueProgress) &&
                EffectRateMultiplier.Equals(
                    other.EffectRateMultiplier) &&
                ManualCrossfadeLevel.Equals(
                    other.ManualCrossfadeLevel) &&
                FadeDuration == other.FadeDuration &&
                FadePosition == other.FadePosition &&
                ActiveCues.AsSpan().SequenceEqual(
                    other.ActiveCues.AsSpan());
        }
    }
}