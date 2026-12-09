using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.State.Events;
using TitanControl.WebAPI.State.Snapshots;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State
{
    public sealed class TitanStateCache
    {
        private readonly StateCache
            <(TitanEndpoint Endpoint, int TitanId), PlaybackSnapshot> 
                _playbacks;

        private readonly StateCache<
            (TitanEndpoint Endpoint, int TitanId),
            HandleSnapshot> _handles;

        private readonly StateCache<
            (TitanEndpoint Endpoint, int TitanId, int Stream),
            LivePlaybackSnapshot> _livePlaybacks;

        private readonly TitanStateOptions _options;
        private readonly TimeProvider _timeProvider;

        public int CachedPlaybackCount =>
            _playbacks.Count;

        public int CachedHandleCount =>
            _handles.Count;

        public int CachedLivePlaybackCount =>
            _livePlaybacks.Count;

        public event EventHandler<
            StateChangedEventArgs<PlaybackSnapshot>>?
            PlaybackChanged;

        public event EventHandler<
            StateChangedEventArgs<HandleSnapshot>>?
            HandleChanged;

        public event EventHandler<
            StateChangedEventArgs<LivePlaybackSnapshot>>?
            LivePlaybackChanged;


        internal TitanStateCache(
            TitanStateOptions options,
            TimeProvider? timeProvider = null)
        {
            ArgumentNullException.ThrowIfNull(options);

            if (options.PlaybackMaximumAge <= TimeSpan.Zero ||
                options.HandleMaximumAge <= TimeSpan.Zero ||
                options.LivePlaybackMaximumAge <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }

            _options = options;
            _timeProvider = timeProvider ?? TimeProvider.System;

            _playbacks = new(
                options.PlaybackCacheCapacity,
                timeProvider);

            _handles = new(
                options.HandleCacheCapacity,
                timeProvider);

            _livePlaybacks = new(
                options.LivePlaybackCacheCapacity,
                timeProvider);
        }

        internal void InvalidateAll()
        {
            _playbacks.InvalidateAll();
            _handles.InvalidateAll();
            _livePlaybacks.InvalidateAll();
        }

        internal void Clear()
        {
            _playbacks.Clear();
            _handles.Clear();
            _livePlaybacks.Clear();
        }

        internal RefreshStamp BeginPlaybackRefresh()
        {
            return _playbacks.BeginRefresh();
        }

        internal RefreshStamp BeginLivePlaybackRefresh()
        {
            return _livePlaybacks.BeginRefresh();
        }

        internal RefreshStamp BeginHandleRefresh()
        {
            return _handles.BeginRefresh();
        }


        private void PublishChange<TValue>(
            EventHandler<StateChangedEventArgs<TValue>>? handler,
            StateChangedEventArgs<TValue> args)
        {
            if (handler is null)
                return;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                foreach (var subscriber in
                    handler.GetInvocationList())
                {
                    try
                    {
                        var callback =
                            (EventHandler<StateChangedEventArgs<TValue>>)
                            subscriber;

                        callback(this, args);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(
                            ex,
                            "State change subscriber failed.",
                            nameof(TitanStateCache));
                    }
                }
            });
        }

        internal void InvalidateControlTarget(int titanId)
        {
            foreach (var endpoint in
                Enum.GetValues<TitanEndpoint>())
            {
                InvalidatePlayback(titanId, endpoint);

                InvalidateHandle(titanId, endpoint);
                InvalidateLivePlaybackTarget(titanId);
            }
        }

        internal void InvalidatePlaybacks()
        {
            _playbacks.InvalidateAll();
        }

        internal void InvalidateHandles()
        {
            _handles.InvalidateAll();
        }

        internal void InvalidateLivePlaybackTarget(int titanId)
        {
            _livePlaybacks.InvalidateWhere(
                key => key.TitanId == titanId);
        }

        internal void InvalidateRuntimeState()
        {
            _livePlaybacks.InvalidateAll();

            // HandleSnapshot also contains Active and Selected.
            _handles.InvalidateAll();
        }

        internal void InvalidateRuntimeTarget(int titanId)
        {
            foreach (var endpoint in
                Enum.GetValues<TitanEndpoint>())
            {
                InvalidateHandle(titanId, endpoint);
            }

            InvalidateLivePlaybackTarget(titanId);
        }

        internal void InvalidateRuntimeCommand(int? titanId)
        {
            if (_options.RuntimeInvalidationMode ==
                    RuntimeInvalidationMode.Targeted &&
                titanId is > 0)
            {
                InvalidateRuntimeTarget(titanId.Value);
            }
            else
            {
                InvalidateRuntimeState();
            }
        }

        public CacheRefreshStatistics GetPlaybackRefreshStatistics()
        {
            return _playbacks.GetRefreshStatistics();
        }

        public CacheRefreshStatistics GetHandleRefreshStatistics()
        {
            return _handles.GetRefreshStatistics();
        }

        public CacheRefreshStatistics GetLivePlaybackRefreshStatistics()
        {
            return _livePlaybacks.GetRefreshStatistics();
        }

        #region Playbacks

        public PlaybackSnapshot[] GetPlaybacks()
        {
            return _playbacks.GetEntries()
                .Select(entry => entry.Value)
                .ToArray();
        }

        internal void UpdatePlayback(
            Playback playback,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            RefreshStamp? stamp = null)
        {
            var snapshot =
                PlaybackSnapshot.FromModel(playback);

            if (!_playbacks.TrySet(
                (endpoint, snapshot.Id),
                snapshot,
                stamp ?? _playbacks.BeginRefresh(),
                out var previous,
                out var current))
            {
                return;
            }

            if (previous is null ||
                previous.Invalidated ||
                !snapshot.ContentEquals(previous.Value))
            {
                PublishChange(
                    PlaybackChanged,
                    new StateChangedEventArgs<PlaybackSnapshot>(
                        endpoint,
                        snapshot.Id,
                        previous,
                        current!));
            }
        }

        public PlaybackSnapshot? GetPlayback(
            int titanId,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _playbacks.TryGet(
                (endpoint, titanId),
                out var entry)
                    ? entry?.Value
                    : null;
        }

        public CacheStatus GetPlaybackStatus(
            int titanId,
            out CacheEntry<PlaybackSnapshot>? entry,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _playbacks.GetStatus(
                (endpoint, titanId),
                _options.PlaybackMaximumAge,
                out entry);
        }


        internal void InvalidatePlayback(
            int titanId,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            _playbacks.Invalidate(
                (endpoint, titanId));
        }

        #endregion

        #region Live Playbacks

        internal bool UpdateLivePlayback(
            LivePlaybackInformation information,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            RefreshStamp? stamp = null)
        {
            ArgumentNullException.ThrowIfNull(information);

            var snapshot =
                LivePlaybackSnapshot.FromModel(information);

            if (!_livePlaybacks.TrySet(
                (endpoint, snapshot.TitanId, snapshot.Stream),
                snapshot,
                stamp ?? _livePlaybacks.BeginRefresh(),
                out var previous,
                out var current))
            {
                return false;
            }

            if (previous is null ||
                previous.Invalidated ||
                _timeProvider.GetElapsedTime(previous.Timestamp) >=
                    _options.LivePlaybackMaximumAge ||
                !snapshot.ContentEquals(previous.Value))
            {
                PublishChange(
                    LivePlaybackChanged,
                    new StateChangedEventArgs<LivePlaybackSnapshot>(
                        endpoint,
                        snapshot.TitanId,
                        previous,
                        current!));
            }

            return true;
        }

        public LivePlaybackSnapshot? GetLivePlayback(
            int titanId,
            int stream = 0,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _livePlaybacks.TryGet(
                (endpoint, titanId, stream),
                out var entry)
                    ? entry?.Value
                    : null;
        }

        public LivePlaybackSnapshot[] GetLivePlaybacks(
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _livePlaybacks.GetKeyedEntries()
                .Where(pair => pair.Key.Endpoint == endpoint)
                .Select(pair => pair.Value.Value)
                .ToArray();
        }

        public CacheStatus GetLivePlaybackStatus(
            int titanId,
            out CacheEntry<LivePlaybackSnapshot>? entry,
            int stream = 0,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _livePlaybacks.GetStatus(
                (endpoint, titanId, stream),
                _options.LivePlaybackMaximumAge,
                out entry);
        }

        internal void InvalidateLivePlayback(
            int titanId,
            int stream = 0,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            _livePlaybacks.Invalidate(
                (endpoint, titanId, stream));
        }

        internal void InvalidateLivePlaybacks()
        {
            _livePlaybacks.InvalidateAll();
        }

        #endregion

        #region Handles

        public HandleSnapshot[] GetHandles(TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _handles.GetKeyedEntries()
                .Where(pair => pair.Key.Endpoint == endpoint)
                .Select(pair => pair.Value.Value)
                .ToArray();
        }

        internal void UpdateHandle(
            Handle handle,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            RefreshStamp? stamp = null)
        {
            var snapshot =
                HandleSnapshot.FromModel(handle);

            if (!_handles.TrySet(
                (endpoint, snapshot.TitanId),
                snapshot,
                stamp ?? _handles.BeginRefresh(),
                out var previous,
                out var current))
            {
                return;
            }

            if (previous is null ||
                previous.Invalidated ||
                !snapshot.ContentEquals(previous.Value))
            {
                PublishChange(
                    HandleChanged,
                    new StateChangedEventArgs<HandleSnapshot>(
                        endpoint,
                        snapshot.TitanId,
                        previous,
                        current!));
            }
        }

        internal void UpdateHandles(
            IEnumerable<Handle> handles,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            RefreshStamp? stamp = null)
        {
            ArgumentNullException.ThrowIfNull(handles);

            var refresh =
                stamp ?? _handles.BeginRefresh();

            foreach (var handle in handles)
            {
                UpdateHandle(
                    handle,
                    endpoint,
                    refresh);
            }
        }

        public HandleSnapshot? GetHandle(
            int titanId,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _handles.TryGet(
                (endpoint, titanId),
                out var entry)
                    ? entry?.Value
                    : null;
        }

        public CacheStatus GetHandleStatus(
            int titanId,
            out CacheEntry<HandleSnapshot>? entry,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _handles.GetStatus(
                (endpoint, titanId),
                _options.HandleMaximumAge,
                out entry);
        }

        internal void InvalidateHandle(
            int titanId,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            _handles.Invalidate(
                (endpoint, titanId));
        }

        #endregion
    }
}
