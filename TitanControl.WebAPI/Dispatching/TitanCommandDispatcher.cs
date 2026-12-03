using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;

namespace TitanControl.WebAPI.Dispatching
{
    public sealed class TitanCommandDispatcher : IDisposable, IAsyncDisposable
    {
        private readonly PriorityTaskQueue _controlQueue;
        private readonly PriorityTaskQueue? _backgroundQueue;
        private readonly TitanDispatcherOptions _options;
        private readonly object _disposeLock = new();

        private Task? _disposeTask;

        public bool IsRunning =>
            _controlQueue.IsRunning &&
            (_backgroundQueue?.IsRunning ?? true);

        public bool ConcurrentBackgroundEnabled => _backgroundQueue is not null;
        public int PendingControlCommands => _controlQueue.PendingCount;
        public int PendingBackgroundCommands => _backgroundQueue?.PendingCount ?? 0;
        public int PendingCommands =>
            PendingControlCommands +
            PendingBackgroundCommands;
        public int PendingContinuousControls =>_controlQueue.PendingContinuousControls;

        internal TitanCommandDispatcher(
            TitanDiagnostics diagnostics,
            TitanDispatcherOptions options)
        {
            ArgumentNullException.ThrowIfNull(diagnostics);
            ArgumentNullException.ThrowIfNull(options);

            _options = options;

            _controlQueue = new PriorityTaskQueue(
                diagnostics,
                name: "Control",
                capacity: options.ControlQueueCapacity,
                reservedSlots: options.ReservedControlSlots,
                continuousUpdatesPerSecond:
                    options.ContinuousUpdatesPerSecond);

            if (options.EnableConcurrentBackgroundQueries)
            {
                _backgroundQueue = new PriorityTaskQueue(
                    diagnostics,
                    name: "Background",
                    capacity: options.BackgroundQueueCapacity);
            }
        }


        public void Start()
        {
            _controlQueue.Start();

            _backgroundQueue?.Start();
        }

        public void Stop()
        {
            StopAsync().GetAwaiter().GetResult();
        }

        public Task StopAsync()
        {
            Task controlStop =
                _controlQueue.StopAsync();

            Task backgroundStop =
                _backgroundQueue?.StopAsync()
                ?? Task.CompletedTask;

            return Task.WhenAll(
                controlStop,
                backgroundStop);
        }

        internal Task<TResult> Enqueue<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            TaskPriority priority = TaskPriority.Normal,
            string? operationName = null,
            string category = "Dispatcher",
            CommandLane lane = CommandLane.Stateful,
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            if (lane == CommandLane.Continuous)
            {
                throw new ArgumentException(
                    "Use EnqueueLatest for continuous operations.",
                    nameof(lane));
            }

            return ResolveQueue(lane).Enqueue(
                work,
                priority,
                operationName,
                category,
                schedule,
                cancellationToken);
        }

        internal Task Enqueue(
            Func<CancellationToken, Task> work,
            TaskPriority priority = TaskPriority.Normal,
            string? operationName = null,
            string category = "Dispatcher",
            CommandLane lane = CommandLane.Stateful,
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            if (lane == CommandLane.Continuous)
            {
                throw new ArgumentException(
                    "Use EnqueueLatest for continuous operations.",
                    nameof(lane));
            }

            return ResolveQueue(lane).Enqueue(
                work,
                priority,
                operationName,
                category,
                schedule,
                cancellationToken);
        }

        internal Task<ContinuousUpdateResult> EnqueueLatest(
            ContinuousControlKey key,
            Func<CancellationToken, Task> work,
            string operationName,
            string category = "ContinuousControl",
            CommandScheduleOptions? schedule = null,
            CancellationToken cancellationToken = default)
        {
            return _controlQueue.EnqueueLatest(
                key,
                work,
                operationName,
                category,
                cancellationToken);
        }

        private PriorityTaskQueue ResolveQueue(CommandLane lane)
        {
            return lane switch
            {
                CommandLane.Background =>
                    _backgroundQueue ?? _controlQueue,

                CommandLane.Live => _controlQueue,

                CommandLane.Continuous => _controlQueue,

                CommandLane.Stateful => _controlQueue,

                _ => throw new ArgumentOutOfRangeException(
                    nameof(lane))
            };
        }

        public void Dispose()
        {
            DisposeAsync()
                .AsTask()
                .GetAwaiter()
                .GetResult();
        }

        public ValueTask DisposeAsync()
        {
            lock (_disposeLock)
            {
                return new ValueTask(
                    _disposeTask ??= DisposeCoreAsync());
            }
        }

        private async Task DisposeCoreAsync()
        {
            try
            {
                await StopAsync().ConfigureAwait(false);
            }
            finally
            {
                try
                {
                    await _controlQueue.DisposeAsync()
                        .ConfigureAwait(false);
                }
                finally
                {
                    if (_backgroundQueue is not null)
                    {
                        await _backgroundQueue.DisposeAsync()
                            .ConfigureAwait(false);
                    }
                }
            }
        }
    }
}
