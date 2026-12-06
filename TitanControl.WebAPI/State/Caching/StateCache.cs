using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Events;
using TitanControl.WebAPI.State.Snapshots;

namespace TitanControl.WebAPI.State.Caching
{
    internal sealed class StateCache<TKey, TValue>
        where TKey : notnull
        where TValue : notnull
    {
        private readonly object _sync = new();

        private readonly Dictionary<TKey, CacheEntry<TValue>>
            _entries = new();

        private readonly TimeProvider _timeProvider;

        private readonly int _capacity;

        private long _revision;
        private long _generation;
        private long _refreshSequence;
        private long _lastAcceptedRefresh;

        internal StateCache(
            int capacity = 1024,
            TimeProvider? timeProvider = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

            _capacity = capacity;

            _timeProvider =
                timeProvider ?? TimeProvider.System;
        }

        internal int Count
        {
            get
            {
                lock (_sync)
                {
                    return _entries.Count;
                }
            }
        }


        internal CacheEntry<TValue> Set(
            TKey key,
            TValue value)
        {
            ArgumentNullException.ThrowIfNull(value);

            lock (_sync)
            {
                if (!_entries.ContainsKey(key) &&
                    _entries.Count >= _capacity)
                {
                    EvictOldest();
                }

                var entry = new CacheEntry<TValue>(
                    value,
                    _timeProvider.GetUtcNow(),
                    _timeProvider.GetTimestamp(),
                    ++_revision);

                _entries[key] = entry;

                return entry;
            }
        }

        internal bool TrySet(
            TKey key,
            TValue value,
            RefreshStamp stamp,
            out CacheEntry<TValue>? previous,
            out CacheEntry<TValue>? current)
        {
            lock (_sync)
            {
                previous = null;
                current = null;

                if (stamp.Generation != _generation ||
                    stamp.Sequence < _lastAcceptedRefresh)
                {
                    return false;
                }

                _entries.TryGetValue(
                    key,
                    out previous);

                current = Set(key, value);

                _lastAcceptedRefresh = stamp.Sequence;

                return true;
            }
        }

        internal bool TryGet(
            TKey key,
            out CacheEntry<TValue>? entry)
        {
            lock (_sync)
            {
                return _entries.TryGetValue(
                    key,
                    out entry);
            }
        }

        internal CacheStatus GetStatus(
            TKey key,
            TimeSpan maximumAge,
            out CacheEntry<TValue>? entry)
        {
            if (maximumAge < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumAge));
            }

            lock (_sync)
            {
                if (!_entries.TryGetValue(
                    key,
                    out entry))
                {
                    return CacheStatus.Missing;
                }

                TimeSpan age =
                    _timeProvider.GetElapsedTime(
                        entry.Timestamp);

                return entry.Invalidated ||
                    age >= maximumAge
                        ? CacheStatus.Stale
                        : CacheStatus.Fresh;
            }
        }

        internal KeyValuePair<TKey, CacheEntry<TValue>>[] GetKeyedEntries()
        {
            lock (_sync)
            {
                return _entries.ToArray();
            }
        }

        internal RefreshStamp BeginRefresh()
        {
            lock (_sync)
            {
                return new RefreshStamp(
                    _generation,
                    ++_refreshSequence);
            }
        }

        internal bool Invalidate(TKey key)
        {
            lock (_sync)
            {
                _generation++;
                if (!_entries.TryGetValue(
                    key,
                    out var entry))
                {
                    return false;
                }

                _entries[key] = entry with
                {
                    Invalidated = true,

                    Revision = ++_revision
                };

                return true;
            }
        }

        internal void InvalidateAll()
        {
            lock (_sync)
            {
                _generation++;
                foreach (var key in _entries.Keys.ToArray())
                {
                    _entries[key] = _entries[key] with
                    {
                        Invalidated = true,

                        Revision = ++_revision
                    };
                }
            }
        }

        internal bool Remove(TKey key)
        {
            lock (_sync)
            {
                _generation++;
                return _entries.Remove(key);
            }
        }

        internal void Clear()
        {
            lock (_sync)
            {
                _generation++;
                _entries.Clear();
            }
        }

        internal CacheEntry<TValue>[] GetEntries()
        {
            lock (_sync)
            {
                return _entries.Values.ToArray();
            }
        }


        private void EvictOldest()
        {
            var oldest = _entries.MinBy(
                pair => pair.Value.Revision);

            _entries.Remove(oldest.Key);
        }


    }
}
