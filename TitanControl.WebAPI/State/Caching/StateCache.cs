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
        private readonly Dictionary<TKey, long> _keyFences = new();

        private readonly int _capacity;

        private long _revision;
        private long _generation;
        private long _refreshSequence;

        private long _acceptedRefreshes;

        private long _rejectedGeneration;

        private long _rejectedSequence;

        internal long AcceptedRefreshes =>
            Interlocked.Read(ref _acceptedRefreshes);

        internal long RejectedGeneration =>
            Interlocked.Read(ref _rejectedGeneration);

        internal long RejectedSequence =>
            Interlocked.Read(ref _rejectedSequence);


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


        internal CacheEntry<TValue> Set(TKey key, TValue value)
        {
            ArgumentNullException.ThrowIfNull(value);

            lock (_sync)
            {
                AdvanceKeyFence(
                    key,
                    ++_refreshSequence);

                return WriteEntry(key, value);
            }
        }

        internal bool TrySet(
            TKey key,
            TValue value,
            RefreshStamp stamp,
            out CacheEntry<TValue>? previous,
            out CacheEntry<TValue>? current)
        {
            ArgumentNullException.ThrowIfNull(value);

            lock (_sync)
            {
                previous = null;
                current = null;

                if (stamp.Generation != _generation)
                {
                    Interlocked.Increment(
                        ref _rejectedGeneration);

                    return false;
                }

                if (_keyFences.TryGetValue(
                        key, out long fence) &&
                    stamp.Sequence <= fence)
                {
                    Interlocked.Increment(
                        ref _rejectedSequence);

                    return false;
                }

                _entries.TryGetValue(key, out previous);

                AdvanceKeyFence(key, stamp.Sequence);

                current = WriteEntry(key, value);

                Interlocked.Increment(ref _acceptedRefreshes);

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

        private CacheEntry<TValue> WriteEntry(TKey key, TValue value)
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

        private void AdvanceKeyFence(TKey key, long sequence)
        {
            if (!_keyFences.ContainsKey(key) &&
                _keyFences.Count >= _capacity)
            {
                // Conservatively reject outstanding responses
                // before forgetting any ordering history.
                _generation++;
                _keyFences.Clear();
            }

            _keyFences[key] = sequence;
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
                AdvanceKeyFence(
                    key,
                    ++_refreshSequence);

                return MarkInvalidated(key);
            }
        }

        internal void InvalidateAll()
        {
            lock (_sync)
            {
                _generation++;

                _keyFences.Clear();

                foreach (var key in _entries.Keys.ToArray())
                {
                    MarkInvalidated(key);
                }
            }
        }

        internal int InvalidateWhere(Func<TKey, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            lock (_sync)
            {
                var keys = _entries.Keys
                    .Where(predicate)
                    .ToArray();

                // Protect against outstanding responses containing
                // matching keys that have not been cached yet.
                _generation++;
                _keyFences.Clear();

                foreach (var key in keys)
                {
                    MarkInvalidated(key);
                }

                return keys.Length;
            }
        }

        private bool MarkInvalidated(TKey key)
        {
            if (!_entries.TryGetValue(
                key, out var entry))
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


        internal bool Remove(TKey key)
        {
            lock (_sync)
            {
                AdvanceKeyFence(
                    key,
                    ++_refreshSequence);

                return _entries.Remove(key);
            }
        }

        internal void Clear()
        {
            lock (_sync)
            {
                _generation++;

                _entries.Clear();
                _keyFences.Clear();
            }
        }

        internal CacheEntry<TValue>[] GetEntries()
        {
            lock (_sync)
            {
                return _entries.Values.ToArray();
            }
        }

        internal CacheRefreshStatistics GetRefreshStatistics()
        {
            lock (_sync)
            {
                return new CacheRefreshStatistics(
                    _acceptedRefreshes,
                    _rejectedGeneration,
                    _rejectedSequence);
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
