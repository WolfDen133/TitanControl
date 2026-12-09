using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Polling
{
    public sealed class TitanPollingService : IAsyncDisposable
    {
        private readonly object _sync = new();

        private readonly Dictionary<PollingKey, PollingRegistration> _registrations = new();

        private readonly Dictionary<int, int> _liveSubscriptions = new();

        private readonly Dictionary<HandlePageKey, IDisposable> _livePageSubscriptions = new();

        private readonly Titan _titan;

        private readonly TitanPollingOptions _options;

        private readonly TimeProvider _timeProvider;

        private readonly CancellationTokenSource _shutdown = new();
        private readonly HandleLocationIndex _locationIndex = new();

        private IDisposable? _liveDiscoverySubscription;
        private Task? _worker;

        private Task? _disposeTask;

        private bool _stopping;

        private long _dispatchSequence;
        private bool _livePlanPending;
        private long _liveDiscoveryGeneration;


        internal TitanPollingService(
            Titan titan,
            TitanPollingOptions options,
            TimeProvider? timeProvider = null)
        {
            ArgumentNullException.ThrowIfNull(titan);
            ArgumentNullException.ThrowIfNull(options);

            if (options.PlaybackInterval <= TimeSpan.Zero ||
                options.HandleInterval <= TimeSpan.Zero ||
                options.SchedulerInterval <= TimeSpan.Zero ||
                options.MinimumRequestSpacing < TimeSpan.Zero ||
                options.MaximumFailureBackoff <= TimeSpan.Zero ||
                options.LivePlaybackInterval <= TimeSpan.Zero ||
                options.LiveLocationDiscoveryInterval <= TimeSpan.Zero ||
                options.ConnectionCheckInterval <= TimeSpan.Zero ||
                options.ControlQueuePressureThreshold <= 0 ||
                options.MaximumLiveSubscriptions <= 0 ||
                options.MaximumSubscriptions <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(options));
            }

            _titan = titan;
            _options = options;

            _timeProvider =
                timeProvider ?? TimeProvider.System;
        }

        public int ActiveRegistrations
        {
            get
            {
                lock (_sync)
                {
                    return _registrations.Count;
                }
            }
        }

        public int ActiveLiveSubscriptions
        {
            get
            {
                lock (_sync)
                {
                    return _liveSubscriptions.Count;
                }
            }
        }

        public int ActiveLivePages
        {
            get
            {
                lock (_sync)
                {
                    return _livePageSubscriptions.Count;
                }
            }
        }

        public bool LivePlanPending
        {
            get
            {
                lock (_sync)
                {
                    return _livePlanPending;
                }
            }
        }

        #region Subscription
        public IDisposable WatchConnection()
        {
            var key = new PollingKey(
                PollingKind.Connection,
                TitanEndpoint.Normal);

            return Register(key, _options.ConnectionCheckInterval,
                async token =>
                {
                    var result = await _titan.CheckConnectionAsync(
                        token)
                        .ConfigureAwait(false);

                    if (!result.IsConnected)
                    {
                        throw new InvalidOperationException(
                            $"Titan unavailable: {result.Status}. " +
                            result.Message);
                    }
                });
        }
        public IDisposable WatchPlayback(int titanId, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            if (titanId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(titanId));
            }

            ValidateEndpoint(endpoint);

            var key = new PollingKey(
                PollingKind.Playback,
                endpoint,
                TitanId: titanId);

            return Register(
                key,
                _options.PlaybackInterval,
                async token =>
                {
                    var playback = await _titan.Playbacks
                        .GetPlayback(
                            titanId,
                            ordered: false,
                            cancellationToken: token,
                            endpoint: endpoint)
                        .ConfigureAwait(false);

                    if (playback is null)
                    {
                        throw new InvalidOperationException(
                            $"Playback {titanId} was unavailable.");
                    }
                });
        }

        /// <summary>
        /// Subscribes to live playback information for a Titan ID.
        /// The underlying handle location is resolved automatically.
        /// </summary>
        public IDisposable WatchLivePlayback(int titanId, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(titanId);

            ValidateEndpoint(endpoint);

            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_stopping, this);

                if (!_options.Enabled)
                {
                    throw new InvalidOperationException(
                        "Titan polling is disabled.");
                }

                if (_liveSubscriptions.TryGetValue(
                    titanId, out int references))
                {
                    _liveSubscriptions[titanId] = references + 1;

                    return new PollingSubscription(
                        () => UnwatchLivePlayback(titanId));
                }

                if (_liveSubscriptions.Count >=
                    _options.MaximumLiveSubscriptions)
                {
                    throw new InvalidOperationException(
                        "Maximum live playback subscriptions reached.");
                }

                _liveDiscoverySubscription ??=
                    WatchHandleDiscovery(endpoint);

                _liveSubscriptions.Add(titanId, 1);

                ReconcileLivePages();

                return new PollingSubscription(
                    () => UnwatchLivePlayback(titanId));
            }
        }

        public IDisposable WatchHandles(
            string handleGroupId = "",
            int pageIndex = -1,
            bool verbose = false,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            ValidateEndpoint(endpoint);

            ArgumentNullException.ThrowIfNull(handleGroupId);

            if (pageIndex < -1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageIndex));
            }

            if (handleGroupId.Length == 0)
                pageIndex = -1;

            var key = new PollingKey(
                PollingKind.Handles,
                endpoint,
                HandleGroupId: handleGroupId,
                PageIndex: pageIndex,
                Verbose: verbose);

            var interval = verbose &&
                           handleGroupId.Length > 0 &&
                           pageIndex >= 0
                ? _options.LivePlaybackInterval
                : _options.HandleInterval;

            return Register(
                key,
                interval,
                            async token =>
                {
                    var handles = await _titan.Handles
                        .GetHandles(
                            handleGroupId: handleGroupId,
                            pageIndex: pageIndex,
                            verbose: verbose,
                            ordered: false,
                            cancellationToken: token,
                            endpoint: endpoint)
                        .ConfigureAwait(false);

                    if (handles is null)
                    {
                        throw new InvalidOperationException(
                            "Handle information was unavailable.");
                    }
                });
        }


        private IDisposable Register(
            PollingKey key,
            TimeSpan interval,
            Func<CancellationToken, Task> refresh)
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(
                    _stopping, this);

                if (!_options.Enabled)
                {
                    throw new InvalidOperationException(
                        "Titan polling is disabled.");
                }

                if (_registrations.TryGetValue(
                    key, out var existing))
                {
                    existing.ReferenceCount++;

                    return new PollingSubscription(
                        () => Unregister(existing));
                }

                if (_registrations.Count >=
                    _options.MaximumSubscriptions)
                {
                    throw new InvalidOperationException(
                        "Maximum polling registrations reached.");
                }

                var registration = new PollingRegistration(
                    key,
                    interval,
                    refresh);

                _registrations.Add(key, registration);

                return new PollingSubscription(
                    () => Unregister(registration));
            }
        }

        private void Unregister(PollingRegistration registration)
        {
            lock (_sync)
            {
                if (!_registrations.TryGetValue(
                    registration.Key, out var current) ||
                    !ReferenceEquals(current, registration))
                {
                    return;
                }

                current.ReferenceCount--;

                if (current.ReferenceCount <= 0)
                {
                    _registrations.Remove(
                        registration.Key);
                }
            }
        }
        private void UnwatchLivePlayback(int titanId)
        {
            lock (_sync)
            {
                if (_stopping)
                    return;

                if (!_liveSubscriptions.TryGetValue(
                    titanId, out int references))
                {
                    return;
                }

                if (references > 1)
                {
                    _liveSubscriptions[titanId] = references - 1;
                    return;
                }

                _liveSubscriptions.Remove(titanId);

                if (_liveSubscriptions.Count == 0)
                {
                    ClearLiveSubscriptions();
                    return;
                }

                ReconcileLivePages();
            }
        }
        private void ClearLiveSubscriptions()
        {
            lock (_sync)
            {
                foreach (var subscription in
                    _livePageSubscriptions.Values)
                {
                    subscription.Dispose();
                }

                _livePageSubscriptions.Clear();

                _liveDiscoverySubscription?.Dispose();
                _liveDiscoverySubscription = null;

                _liveSubscriptions.Clear();

                _liveDiscoveryGeneration++;

                _locationIndex.Clear();

                _livePlanPending = false;
            }
        }
        private void ReconcileLivePages()
        {
            lock (_sync)
            {
                if (_stopping)
                    return;

                var requiredPages = LivePlaybackPagePlanner
                    .Build(
                        _liveSubscriptions.Keys,
                        _locationIndex,
                        TitanEndpoint.Normal)
                    .ToHashSet();

                // Remove pages that are no longer required.
                foreach (var page in
                    _livePageSubscriptions.Keys.ToArray())
                {
                    if (requiredPages.Contains(page))
                        continue;

                    _livePageSubscriptions[page].Dispose();

                    _livePageSubscriptions.Remove(page);
                }

                _livePlanPending = false;

                // Register newly required pages.
                foreach (var page in requiredPages
                    .OrderBy(page => page.Group, StringComparer.Ordinal)
                    .ThenBy(page => page.Page))
                {
                    if (_livePageSubscriptions.ContainsKey(page))
                        continue;

                    var key = new PollingKey(
                        PollingKind.Handles,
                        page.Endpoint,
                        HandleGroupId: page.Group,
                        PageIndex: page.Page,
                        Verbose: true);

                    bool alreadyRegistered =
                        _registrations.ContainsKey(key);

                    if (!alreadyRegistered &&
                        _registrations.Count >=
                        _options.MaximumSubscriptions)
                    {
                        _livePlanPending = true;
                        continue;
                    }

                    var subscription =
                        WatchLivePlaybackPage(page);

                    _livePageSubscriptions.Add(
                        page,
                        subscription);
                }

                // Some Titan IDs may not currently have a known location.
                if (_liveSubscriptions.Keys.Any(id =>
                    _locationIndex.GetLocations(id).IsEmpty))
                {
                    _livePlanPending = true;
                }
            }
        }

        internal IDisposable WatchLivePlaybackPage(HandlePageKey page)
        {
            ValidateEndpoint(page.Endpoint);

            if (string.IsNullOrWhiteSpace(page.Group) ||
                page.Page < 0)
            {
                throw new ArgumentException(
                    "Invalid handle page.", nameof(page));
            }

            return WatchHandles(
                handleGroupId: page.Group,
                pageIndex: page.Page,
                verbose: true,
                endpoint: page.Endpoint);
        }
        internal IDisposable WatchHandleDiscovery(TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            ValidateEndpoint(endpoint);

            var key = new PollingKey(
                PollingKind.HandleDiscovery,
                endpoint);

            return Register(
                key,
                _options.LiveLocationDiscoveryInterval,
                async token =>
                {
                    long generation = BeginLiveDiscovery();

                    var handles = await _titan.Handles.GetHandles(
                        verbose: false,
                        ordered: false,
                        cancellationToken: token,
                        endpoint: endpoint)
                        .ConfigureAwait(false);

                    if (handles is null)
                    {
                        throw new InvalidOperationException(
                            "Handle location discovery failed.");
                    }

                    ApplyLiveDiscovery(
                        endpoint,
                        handles,
                        generation);

                });
        }
        internal void ApplyLiveDiscovery(TitanEndpoint endpoint, IEnumerable<Handle> handles, long? generation = null)
        {
            lock (_sync)
            {
                if (_stopping)
                    return;

                if (generation.HasValue &&
                    generation.Value != _liveDiscoveryGeneration)
                {
                    return;
                }

                _locationIndex.Replace(endpoint, handles);

                ReconcileLivePages();
            }
        }
        internal HandlePageKey[] GetRequiredLivePages(IEnumerable<int> titanIds, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return LivePlaybackPagePlanner.Build(
                titanIds,
                _locationIndex,
                endpoint);
        }
        #endregion

        #region Life cycle
        internal void Start()
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(
                    _stopping, this);

                if (!_options.Enabled ||
                    _worker is not null)
                {
                    return;
                }

                _worker = Task.Run(
                    () => RunAsync(_shutdown.Token));
            }
        }
        private async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (!CanPoll())
                    {
                        _titan.Diagnostics
                            .RecordPollingDeferral();

                        await Task.Delay(
                            _options.SchedulerInterval,
                            _timeProvider,
                            cancellationToken);

                        continue;
                    }

                    var registration =
                        TakeDueRegistration();

                    if (registration is null)
                    {
                        await Task.Delay(
                            _options.SchedulerInterval,
                            _timeProvider,
                            cancellationToken);

                        continue;
                    }

                    await RefreshAsync(
                        registration,
                        cancellationToken)
                        .ConfigureAwait(false);

                    await Task.Delay(
                        _options.MinimumRequestSpacing,
                        _timeProvider,
                        cancellationToken)
                        .ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }
        }

        private long BeginLiveDiscovery()
        {
            lock (_sync)
            {
                return _liveDiscoveryGeneration;
            }
        }
        private async Task RefreshAsync(PollingRegistration registration, CancellationToken cancellationToken)
        {
            bool succeeded = false;

            try
            {
                await registration.Refresh(cancellationToken)
                    .ConfigureAwait(false);

                succeeded = true;

                _titan.Diagnostics
                    .RecordPollingSuccess();
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _titan.Diagnostics
                    .RecordPollingFailure();

                Log.Error(
                    ex,
                    $"Polling failed: {registration.Key}",
                    "Polling");
            }
            finally
            {
                lock (_sync)
                {
                    registration.LastCompletedTimestamp =
                        _timeProvider.GetTimestamp();

                    if (succeeded)
                    {
                        registration.ConsecutiveFailures = 0;

                        registration.NextInterval =
                            registration.Interval;
                    }
                    else
                    {
                        registration.ConsecutiveFailures++;

                        registration.NextInterval =
                            CalculateBackoff(registration);
                    }
                }
            }
        }

        private PollingRegistration? TakeDueRegistration()
        {
            lock (_sync)
            {
                if (_stopping)
                    return null;

                var registration = _registrations.Values
                    .Where(item =>
                        item.LastCompletedTimestamp is null ||
                        _timeProvider.GetElapsedTime(
                            item.LastCompletedTimestamp.Value)
                            >= item.NextInterval)
                    .OrderBy(item =>
                        item.LastDispatchSequence)
                    .FirstOrDefault();

                if (registration is not null)
                {
                    registration.LastDispatchSequence =
                        ++_dispatchSequence;
                }

                return registration;
            }
        }
        private TimeSpan CalculateBackoff(PollingRegistration registration)
        {
            double multiplier = Math.Pow(
                2,
                Math.Min(
                    registration.ConsecutiveFailures,
                    10));

            double delay = Math.Min(
                registration.Interval.TotalMilliseconds
                    * multiplier,
                _options.MaximumFailureBackoff
                    .TotalMilliseconds);

            return TimeSpan.FromMilliseconds(delay);
        }

        public ValueTask DisposeAsync()
        {
            lock (_sync)
            {
                if (_disposeTask is null)
                {
                    _stopping = true;

                    _disposeTask = Task.Run(
                        DisposeCoreAsync);
                }

                return new ValueTask(_disposeTask);
            }
        }
        private async Task DisposeCoreAsync()
        {
            try
            {
                _shutdown.Cancel();

                if (_worker is not null)
                {
                    await _worker.ConfigureAwait(false);
                }
            }
            finally
            {
                lock (_sync)
                {
                    ClearLiveSubscriptions();

                    _registrations.Clear();
                }

                _shutdown.Dispose();
            }
        }

        #endregion

        #region Helpers
        private bool CanPoll()
        {
            return _titan.PendingControlCommands <
                _options.ControlQueuePressureThreshold;
        }
        private static void ValidateEndpoint(TitanEndpoint endpoint)
        {
            if (endpoint != TitanEndpoint.Normal)
            {
                throw new NotSupportedException(
                    "Automatic polling currently supports " +
                    "the Normal endpoint only.");
            }
        }
        #endregion

    }
}
