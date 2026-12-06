using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;

namespace TitanControl.WebAPI.State.Snapshots
{
    public sealed record HandleSnapshot(
        int TitanId,
        string UserNumber,
        HandleType Type,
        string? Legend,
        string Notes,
        string? Halo,
        string? Icon,
        bool Selected,
        bool Active,
        ImmutableDictionary<string, string> Properties,
        ImmutableArray<string> Links)
    {
        internal static HandleSnapshot FromModel(Handle handle)
        {
            ArgumentNullException.ThrowIfNull(handle);

            return new HandleSnapshot(
                handle.TitanId,

                handle.UserNumber,

                handle.Type,

                handle.Legend,

                handle.Notes,

                handle.Halo,

                handle.Icon,

                handle.Selected,

                handle.Active,

                handle.Properties?.ToImmutableDictionary()
                    ?? ImmutableDictionary<string, string>.Empty,

                handle.Links?.ToImmutableArray()
                    ?? ImmutableArray<string>.Empty);
        }

        public bool ContentEquals(HandleSnapshot? other)
        {
            return other is not null &&
                TitanId == other.TitanId &&
                UserNumber == other.UserNumber &&
                Type == other.Type &&
                Legend == other.Legend &&
                Notes == other.Notes &&
                Halo == other.Halo &&
                Icon == other.Icon &&
                Selected == other.Selected &&
                Active == other.Active &&

                Links.SequenceEqual(other.Links) &&

                Properties.Count == other.Properties.Count &&

                Properties.All(pair =>
                    other.Properties.TryGetValue(
                        pair.Key,
                        out var value) &&
                    value == pair.Value);
        }
    }
}
