using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.State.Caching
{
    public sealed record CacheEntry<TValue>(
        TValue Value,
        DateTimeOffset UpdatedAt,
        long Timestamp,
        long Revision,
        bool Invalidated = false);
}
