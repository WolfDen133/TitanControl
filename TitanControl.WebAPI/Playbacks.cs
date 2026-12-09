using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Conversion;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Recovery;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI
{
    /// <summary>
    /// Implements WebAPI methods related to controlling playbacks.
    /// </summary>
    public class Playbacks
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;
        private readonly TitanStateCache _state;

        private enum InvalidationScope
        {
            All,
            Runtime,
            RuntimeTarget
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Playbacks"/> class.
        /// </summary>
        internal Playbacks(
            TitanHttpTransport transport,
            TitanCommandDispatcher dispatcher,
            TitanStateCache state)
        {
            _transport = transport;

            _dispatcher = dispatcher;

            _state = state;
        }

        public MomentaryControl CreateFlashControl(
            HandleReference handle,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return new MomentaryControl(
                press: token => FlashDown(
                    handle,
                    endpoint: endpoint,
                    cancellationToken: token),

                release: token => FlashUp(
                    handle,
                    endpoint: endpoint,
                    cancellationToken: token));
        }

        /// <summary>
        /// Gets the playback information given the titan ID for the playback.
        /// </summary>
        /// <param name="playbackId">The playback ID of the cue list containing the cue.</param>
        /// <returns>The playback information for the specified playback.</returns>
        public Task<Playback?> GetPlayback(int playbackId, bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var stamp = _state.BeginPlaybackRefresh();

                var result = await _transport
                    .GetJsonAsync<JsonInformation<Playback>>(
                        $"titan/playback/{playbackId}",
                        token, endpoint: endpoint)
                    .ConfigureAwait(false);

                var playback = result?.Information;

                if (playback is not null)
                    _state.UpdatePlayback(
                        playback,
                        endpoint,
                        stamp);

                return playback;

            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(Playbacks)}.{nameof(GetPlayback)}",
            category: nameof(Playbacks),
            schedule: new CommandScheduleOptions
            {
                Boundary = ordered || endpoint == TitanEndpoint.Interactive
                    ? OrderingBoundary.Global
                    : OrderingBoundary.None
            },
            lane: ordered || endpoint == TitanEndpoint.Interactive
                ? CommandLane.Stateful
                : CommandLane.Background,
            cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Fires the specified playback at full.
        /// </summary>
        /// <param name="userNumber">The user number of the playback to fire.</param>
        public Task Fire(
            HandleReference handle,
            double? level = 1d,
            CancellationToken cancellationToken = default,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            CommandScheduleOptions? schedule = null)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FirePlaybackAtLevel?{handle.ToQueryArgument("handle")}&level={level}&alwaysRefire=false"),
                schedule: schedule,
                endpoint: endpoint,
                cancellationToken: cancellationToken,
                invalidation: InvalidationScope.RuntimeTarget,
                titanId: (handle as TitanId)?.Id);
        }

        public Task<ContinuousUpdateResult> Play(
            HandleReference handle,
            double level,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            CancellationToken cancellationToken = default)
        {
            string target =
                handle.ToQueryArgument("handle");

            int? titanId = (handle as TitanId)?.Id;

            var key = new ContinuousControlKey(
                nameof(Playbacks),
                target,
                "Level",
                endpoint);

            string requestPath = FormattableString.Invariant(
                $"/titan/script/2/Playbacks/PlayPlayback?{target}&level_level={level}&accuracy=0.01");

            return _dispatcher.EnqueueLatest(
                key,
                async token =>
                {
                    try
                    {
                        await _transport.ExecuteCommandAsync(
                            requestPath,
                            token,
                            endpoint: endpoint)
                            .ConfigureAwait(false);
                    }
                    finally
                    {
                        _state.InvalidateRuntimeCommand(titanId);
                    }
                },
                operationName: $"{nameof(Playbacks)}.{nameof(Play)}",
                category: nameof(Playbacks),
                cancellationToken: cancellationToken);
        }

        public Task FlashDown(
            HandleReference handle,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FlashPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint,
                invalidation: InvalidationScope.Runtime,
                cancellationToken: cancellationToken);
        }

        public Task FlashUp(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ClearFlashPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint, invalidation: InvalidationScope.Runtime, cancellationToken: cancellationToken);
        }

        public Task TimedFlashDown(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FlashTimedPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint, invalidation: InvalidationScope.Runtime, cancellationToken: cancellationToken);
        }

        public Task TimedFlashUp(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ClearFlashTimedPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint, cancellationToken: cancellationToken);
        }

        public Task ToggleLatch(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ToggleLatchPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Kills the specified playback aithout releasing.
        /// </summary>
        /// <param name="userNumber">The user number of the playback to kill.</param>
        public Task Kill(
            HandleReference handle,
            CancellationToken cancellationToken = default,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/KillPlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint,
                cancellationToken: cancellationToken,
                invalidation: InvalidationScope.RuntimeTarget,
                titanId: (handle as TitanId)?.Id);
        }

        public Task Release(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ReleasePlayback?{handle.ToQueryArgument("handle")}"),
                endpoint: endpoint,
                invalidation: InvalidationScope.Runtime,
                cancellationToken: cancellationToken);
        }

        public Task TapTempo(HandleReference handle, DateTime dateTime, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/TapTempo?{handle.ToQueryArgument("handle")}&dateTime={Uri.EscapeDataString(dateTime.ToString("o"))}"), endpoint: endpoint, invalidation: InvalidationScope.Runtime, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Kills all running playbacks without releasing.
        /// </summary>
        public Task KillAll(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                "titan/script/2/Playbacks/KillAllPlaybacks",
                endpoint: endpoint, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Records a single cue on a playback. The new cue is created using the information in the programmer and the current record mode.
        /// </summary>
        /// <param name="group">The handle group the new cue is to be recorded on.</param>
        /// <param name="index">The handle ID in the group the cue is to be recorded on.</param>
        /// <param name="updateOnly">if set to true [update only].</param>
        public Task StoreCue(
            string group,
            int index,
            bool updateOnly = false,
            CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/StoreCue?group={Uri.EscapeDataString(group)}&index={index}&updateOnly={updateOnly}"),
                lane: CommandLane.Stateful, endpoint: endpoint, cancellationToken: cancellationToken);
        }

        private Task EnqueueCommand(
            string requestPath,
            TaskPriority priority = TaskPriority.High,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            CancellationToken cancellationToken = default,
            CommandScheduleOptions? schedule = null,
            CommandLane lane = CommandLane.Live,
            InvalidationScope invalidation =
                InvalidationScope.All,
            int? titanId = null,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                async token =>
                {
                    try
                    {
                        await _transport.ExecuteCommandAsync(
                            requestPath,
                            token,
                            endpoint: endpoint)
                            .ConfigureAwait(false);
                    }
                    finally
                    {
                        switch (invalidation)
                        {
                            case InvalidationScope.All:
                                _state.InvalidateAll();
                                break;

                            case InvalidationScope.Runtime:
                                _state.InvalidateRuntimeState();
                                break;

                            case InvalidationScope.RuntimeTarget:
                                _state.InvalidateRuntimeCommand(
                                    titanId);
                                break;
                        }
                    }
                },
                priority: priority,
                operationName:
                    $"{nameof(Playbacks)}.{operationName}",
                category: nameof(Playbacks),
                cancellationToken: cancellationToken,
                lane: lane,
                schedule: schedule);
        }
    }
}
