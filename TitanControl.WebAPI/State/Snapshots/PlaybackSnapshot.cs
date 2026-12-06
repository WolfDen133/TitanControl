using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.WebAPI.State.Snapshots
{
    public sealed record PlaybackSnapshot(
        int Id,
        int IconId,
        string Legend,
        bool Loaded,
        int Priority,
        ImmutableArray<int> Cues)
    {
        internal static PlaybackSnapshot FromModel(Playback playback)
        {
            ArgumentNullException.ThrowIfNull(playback);

            return new PlaybackSnapshot(
                playback.Id,

                playback.IconId,

                playback.Legend ?? string.Empty,

                playback.Loaded,

                playback.Priority,

                playback.Cues?.ToImmutableArray()
                    ?? ImmutableArray<int>.Empty);
        }

        public bool ContentEquals(PlaybackSnapshot? other)
        {
            return other is not null &&
                Id == other.Id &&
                IconId == other.IconId &&
                Legend == other.Legend &&
                Loaded == other.Loaded &&
                Priority == other.Priority &&
                Cues.SequenceEqual(other.Cues);
        }
    }
}
