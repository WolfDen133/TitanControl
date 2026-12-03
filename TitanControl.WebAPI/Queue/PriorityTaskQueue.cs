using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Queue.Scheduling;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Queue
{
    public sealed class PriorityTaskQueue : IDisposable, IAsyncDisposable
    {
        private readonly object _queueLock = new();

        private readonly EligibleWorkScheduler _queue = new();
        private readonly Dictionary<ContinuousControlKey, CoalescedWorkItem> _pendingContinuous = new();

        private readonly SemaphoreSlim _signal = new(0, 1);
        private readonly CancellationTokenSource _shutdownCts = new();
        private readonly object _lifecycleLock = new();

        private readonly TitanDiagnostics _diagnostics;
        private readonly ContinuousRateLimiter _rateLimiter;

        private Task? _stopTask;
        private Task? _worker;

        private int _started;
        private int _disposed;
        private long _sequence;
        private readonly int _capacity;

        private readonly int _reservedSlots;

        public string Name { get; }

        public int PendingCount
        {
            get
            {
                lock (_queueLock)
                {
                    return _queue.Count;
                }
            }
        }

        public int PendingContinuousControls
        {
            get
            {
                lock (_queueLock)
                {
                    return _pendingContinuous.Count;
                }
            }
        }

        public double QueueUtilisation
        {
            get
            {
                lock (_queueLock)
                {
                    return (double)_queue.Count /
                        _capacity * 100.0;
                }
            }
        }

        public int Capacity => _capacity;

        public bool IsRunning =>
            Volatile.Read(ref _started) == 1 &&
            !_shutdownCts.IsCancellationRequested;

        public PriorityTaskQueue(
            TitanDiagnostics? diagnostics = null,
            string name = "Control",
            int capacity = 256,
            int reservedSlots = 0,
            double continuousUpdatesPerSecond = 0)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

            if (reservedSlots < 0 || reservedSlots >= capacity)
                throw new ArgumentOutOfRangeException(nameof(reservedSlots));
            
            _diagnostics =
                diagnostics ?? new TitanDiagnostics();

            Name = name;

            _capacity = capacity;
            _reservedSlots = reservedSlots;
            _rateLimiter = new ContinuousRateLimiter(continuousUpdatesPerSecond);
        }

        private async void StartCoreAsync()
        {
            ThrowIfDisposed();

            if (_shutdownCts.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    "A stopped priority task queue cannot be restarted.");
            }

            if (Interlocked.CompareExchange(ref _started, 1, 0) != 0)
                return;

            Log.Information(
                "Priority task queue started.",
                category: "TaskQueue");

            _worker = Task.Run(ProcessQueueAsync);
        }

        public void Start()
        {
            lock (_lifecycleLock)
            {
                if(_stopTask != null)
                    throw new InvalidOperationException(
                        "The priority task queue cannot be restarted after it has been stopped.");

                StartCoreAsync();
            }
        }

        public Task<TResult> Enqueue<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            TaskPriority priority,
            string? operationName = null,
            string category = "TaskQueue",
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            return Enqueue(
                work,
                (int)priority,
                operationName,
                category,
                schedule,
                cancellationToken);
        }

        public Task Enqueue(
            Func<CancellationToken, Task> work,
            int priority = 2,
            string? operationName = null,
            string category = "TaskQueue",
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);

            return Enqueue(
                async token =>
                {
                    await work(token).ConfigureAwait(false);
                    return true;
                },
                priority,
                operationName,
                category,
                schedule,
                cancellationToken);
        }

        public Task Enqueue(
            Func<CancellationToken, Task> work,
            TaskPriority priority,
            string? operationName = null,
            string category = "TaskQueue",
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            return Enqueue(
                work,
                (int)priority,
                operationName,
                category,
                schedule,
                cancellationToken);
        }

        public Task<TResult> Enqueue<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            int priority = 2,
            string? operationName = null,
            string category = "TaskQueue",
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            ThrowIfDisposed();

            if (Volatile.Read(ref _started) == 0)
            {
                throw new InvalidOperationException(
                    "The priority task queue must be started before work can be enqueued.");
            }

            if (_shutdownCts.IsCancellationRequested)
            {
                return Task.FromCanceled<TResult>(
                    new CancellationToken(canceled: true));
            }

            if (cancellationToken.IsCancellationRequested)
                return Task.FromCanceled<TResult>(cancellationToken);

            if (schedule?.MaxQueueAge is TimeSpan maximum &&
                maximum <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(schedule),
                    "Maximum queue age must be positive.");
            }

            operationName ??= work.Method.Name;

            long queuedTimestamp = Stopwatch.GetTimestamp();

            var measuredWork = CreateMeasuredWork(
                work,
                operationName,
                queuedTimestamp,
                schedule?.MaxQueueAge);

            var item = new WorkItem<TResult>(
                measuredWork,
                operationName,
                category,
                priority,
                cancellationToken);

            lock (_queueLock)
            {
                if (_shutdownCts.IsCancellationRequested)
                {
                    item.Cancel(_shutdownCts.Token);
                    return item.Task;
                }

                if (!HasCapacity(useReservedSlots: priority == (int)TaskPriority.High))
                {
                    _diagnostics.RecordRejectedCommand();

                    return Task.FromException<TResult>(
                        new QueueCapacityException(
                            Name,
                            priority == (int)TaskPriority.High
                                ? _capacity
                                : _capacity - _reservedSlots));
                }

                long sequence = ++_sequence;

                ApplyOrderingBoundary(schedule);

                _queue.Enqueue(
                    item,
                    (priority, ++_sequence));

                NotifyWorker();
            }

            Log.Trace(
                $"Queued operation '{operationName}' with priority {priority}.",
                category);

            return item.Task;
        }



        public Task<ContinuousUpdateResult> EnqueueLatest(
            ContinuousControlKey key,
            Func<CancellationToken, Task> work,
            string operationName,
            string category = "ContinuousControl",
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);

            ThrowIfDisposed();

            if (cancellationToken.IsCancellationRequested)
            {
                return Task.FromCanceled<ContinuousUpdateResult>(
                    cancellationToken);
            }

            lock (_queueLock)
            {
                ThrowIfDisposed();

                if (_shutdownCts.IsCancellationRequested)
                {
                    return Task.FromCanceled<ContinuousUpdateResult>(
                        new CancellationToken(true));
                }

                if (!IsRunning)
                {
                    throw new InvalidOperationException(
                        "The priority task queue must be running.");
                }

                _diagnostics.RecordContinuousSubmission();

                long queuedTimestamp = Stopwatch.GetTimestamp();

                var measuredWork = CreateMeasuredWork(
                    async token =>
                    {
                        await work(token).ConfigureAwait(false);

                        return ContinuousUpdateResult.Sent;
                    },
                    operationName,
                    queuedTimestamp);

                var item = new WorkItem<ContinuousUpdateResult>(
                    measuredWork,
                    operationName,
                    category,
                    (int)TaskPriority.High,
                    cancellationToken);

                if (_pendingContinuous.TryGetValue(key, out var existing))
                {
                    if (existing.Replace(item))
                    {
                        _diagnostics.RecordSupersededCommand();
                    }

                    NotifyWorker();

                    return item.Task;
                }

                if (!HasCapacity(useReservedSlots: false))
                {
                    _diagnostics.RecordRejectedCommand();

                    return Task.FromException<ContinuousUpdateResult>(
                        new QueueCapacityException(
                            Name,
                            _capacity - _reservedSlots));
                }

                var slot = new CoalescedWorkItem(key, item);

                _pendingContinuous.Add(key, slot);

                _queue.Enqueue(
                    slot,
                    ((int)TaskPriority.High, ++_sequence));

                NotifyWorker();

                return item.Task;
            }
        }

        private Func<CancellationToken, Task<TResult>> CreateMeasuredWork<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            string operationName,
            long queuedTimestamp,
            TimeSpan? maxQueueAge = null)
        {
            return async token =>
            {
                long startedTimestamp = Stopwatch.GetTimestamp();

                TimeSpan queueAge = Stopwatch.GetElapsedTime(
                    queuedTimestamp,
                    startedTimestamp);

                CommandOutcome outcome = CommandOutcome.Succeeded;

                try
                {
                    token.ThrowIfCancellationRequested();

                    if (maxQueueAge is TimeSpan maximum &&
                        queueAge > maximum)
                    {
                        throw new CommandExpiredException(
                            operationName,
                            queueAge,
                            maximum);
                    }

                    return await work(token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                    when (token.IsCancellationRequested)
                {
                    outcome = CommandOutcome.Cancelled;
                    throw;
                }
                catch (TitanRequestTimeoutException)
                {
                    outcome = CommandOutcome.TimedOut;
                    throw;
                }
                catch (CommandExpiredException)
                {
                    outcome = CommandOutcome.Expired;
                    throw;
                }
                catch
                {
                    outcome = CommandOutcome.Failed;
                    throw;
                }
                finally
                {
                    long completedTimestamp = Stopwatch.GetTimestamp();

                    _diagnostics.Record(
                        new CommandMeasurement(
                            OperationName: operationName,
                            QueueDuration: Stopwatch.GetElapsedTime(
                                queuedTimestamp,
                                startedTimestamp),
                            ExecutionDuration: Stopwatch.GetElapsedTime(
                                startedTimestamp,
                                completedTimestamp),
                            Outcome: outcome,
                            QueueName: Name));
                }
            };
        }

        private void ApplyOrderingBoundary(CommandScheduleOptions? schedule)
        {
            var boundary = schedule?.Boundary
                ?? OrderingBoundary.Global;

            switch (boundary)
            {
                case OrderingBoundary.Global:

                    _pendingContinuous.Clear();
                    break;

                case OrderingBoundary.Target:

                    if (schedule?.Target is not
                        ContinuousControlKey target)
                    {
                        throw new ArgumentException(
                            "A target boundary requires a target.");
                    }

                    var matchingKeys = _pendingContinuous.Keys
                        .Where(key =>
                            key.Category == target.Category &&
                            key.Target == target.Target)
                        .ToArray();

                    foreach (var key in matchingKeys)
                    {
                        _pendingContinuous.Remove(key);
                    }

                    break;

                case OrderingBoundary.None:

                    break;

                default:

                    throw new ArgumentOutOfRangeException(
                        nameof(schedule));
            }
        }

   

        private IWorkItem? TakeEligibleWork(out TimeSpan nextDelay)
        {
            if (!_queue.TryDequeueEligible(
                GetRemainingDelay,
                out var item,
                out nextDelay))
            {
                return null;
            }

            if (item is CoalescedWorkItem continuous)
            {
                if (IsReplaceable(continuous))
                {
                    _pendingContinuous.Remove(
                        continuous.Key);
                }
                else if (_rateLimiter.GetRemainingDelay(
                    continuous.Key) > TimeSpan.Zero)
                {
                    _diagnostics.RecordRateLimitBypass();
                }

                _rateLimiter.RecordStart(
                    continuous.Key);
            }

            return item;
        }

        private async Task ProcessQueueAsync()
        {
            Log.Debug(
                "Priority task queue worker started.",
                category: "TaskQueue");

            try
            {
                while (!_shutdownCts.IsCancellationRequested)
                {
                    IWorkItem? item;

                    TimeSpan nextDelay;

                    lock (_queueLock)
                    {
                        item = TakeEligibleWork(
                            out nextDelay);
                    }

                    if (item is not null)
                    {
                        await ExecuteItemSafelyAsync(item)
                            .ConfigureAwait(false);

                        continue;
                    }

                    if (nextDelay == Timeout.InfiniteTimeSpan)
                    {
                        await _signal.WaitAsync(
                            _shutdownCts.Token)
                            .ConfigureAwait(false);
                    }
                    else
                    {
                        int waitMilliseconds = (int)Math.Clamp(
                            Math.Ceiling(nextDelay.TotalMilliseconds),
                            1,
                            int.MaxValue - 1);

                        _diagnostics.RecordRateLimitWait();

                        await _signal.WaitAsync(
                            waitMilliseconds,
                            _shutdownCts.Token)
                            .ConfigureAwait(false);
                    }
                }
            }
            catch (OperationCanceledException)
                when (_shutdownCts.IsCancellationRequested)
            {
                Log.Warning(
                    "Priority task queue worker was canceled during shutdown.",
                    category: "TaskQueue");
            }
            catch (Exception exception)
            {
                /*
                 * This indicates a failure in the queue infrastructure itself,
                 * rather than a normal exception from a queued operation.
                 */
                Log.Critical(
                    exception,
                    "The priority task queue worker terminated unexpectedly.",
                    category: "TaskQueue");

                _shutdownCts.Cancel();
            }
            finally
            {
                CancelPendingItems();

                Log.Debug(
                    "Priority task queue worker stopped.",
                    category: "TaskQueue");
            }
        }

        

        private async Task ExecuteItemSafelyAsync(IWorkItem item)
        {
            try
            {
                await item.ExecuteAsync(_shutdownCts.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                /*
                 * WorkItem.ExecuteAsync is expected to catch operation errors.
                 * Reaching this catch indicates an error in the queue or WorkItem
                 * implementation itself.
                 */
                Log.Error(
                    exception,
                    $"The queue failed while processing operation " +
                    $"'{item.OperationName}'.",
                    category: "TaskQueue");

                item.Fail(exception);
            }
        }

        public Task StopAsync()
        {
            lock (_lifecycleLock)
            {
                return _stopTask ??= StopCoreAsync();
            }
        }

        private async Task StopCoreAsync()
        {
            Interlocked.Exchange(ref _started, 0);

            var sw = Stopwatch.StartNew();

            Log.Information(
                "Stopping priority task queue.",
                "TaskQueue");

            _shutdownCts.Cancel();

            Task? worker = _worker;

            if (worker is not null)
            {
                try
                {
                    await worker.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                    when (_shutdownCts.IsCancellationRequested)
                {
                }
            }


            CancelPendingItems();

            await Log.FlushAsync().ConfigureAwait(false);;
        }

        public void Stop()
        {
            StopAsync().GetAwaiter().GetResult();
        }

        private void NotifyWorker()
        {
            if (_signal.CurrentCount == 0)
            {
                _signal.Release();
            }
        }

        private void CancelPendingItems()
        {
            List<IWorkItem> remainingItems = [];

            lock (_queueLock)
            {
                while (_queue.Count > 0)
                {
                    remainingItems.Add(
                        _queue.Dequeue());
                }

                _pendingContinuous.Clear();

                _rateLimiter.Clear();
            }

            foreach (IWorkItem item in remainingItems)
                item.Cancel(_shutdownCts.Token);

            if (remainingItems.Count > 0)
            {
                Log.Warning(
                    $"Canceled {remainingItems.Count} queued operation(s) " +
                    "during shutdown.",
                    category: "TaskQueue");
            }
        }

        private TimeSpan GetRemainingDelay(IWorkItem item)
        {
            if (item is not CoalescedWorkItem continuous)
                return TimeSpan.Zero;

            if (!IsReplaceable(continuous))
                return TimeSpan.Zero;

            return _rateLimiter.GetRemainingDelay(
                continuous.Key);
        }

        private bool HasCapacity(bool useReservedSlots)
        {
            int limit = useReservedSlots
                ? _capacity
                : _capacity - _reservedSlots;

            return _queue.Count < limit;
        }

        private bool IsReplaceable(CoalescedWorkItem item)
        {
            return _pendingContinuous.TryGetValue(
                item.Key, out var registered)
                && ReferenceEquals(registered, item);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                Stop();
            }
            finally
            {
                _shutdownCts.Dispose();
                _signal.Dispose();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                await StopAsync().ConfigureAwait(false);
            }
            finally
            {
                _shutdownCts.Dispose();
                _signal.Dispose();
            }

            GC.SuppressFinalize(this);
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(
                Volatile.Read(ref _disposed) != 0,
                this);
        }
    }

}
