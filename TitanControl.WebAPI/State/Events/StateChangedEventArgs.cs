using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Events
{
    public sealed class StateChangedEventArgs<TValue>
    {
        public TitanEndpoint Endpoint { get; }

        public int TitanId { get; }

        public CacheEntry<TValue>? Previous { get; }

        public CacheEntry<TValue> Current { get; }

        public StateChangedEventArgs(
            TitanEndpoint endpoint,
            int titanId,
            CacheEntry<TValue>? previous,
            CacheEntry<TValue> current)
        {
            Endpoint = endpoint;
            TitanId = titanId;
            Previous = previous;
            Current = current;
        }
    }
}
