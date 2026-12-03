using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Conversion;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Transport;
using static System.Net.WebRequestMethods;

namespace TitanControl.WebAPI
{
    /// <summary>
    /// Implements WebAPI methods related to controlling playbacks.
    /// </summary>
    public class Playbacks
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Playbacks"/> class.
        /// </summary>
        /// <param name="http">The HTTP.</param>
        internal Playbacks(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Gets the playback information given the titan ID for the playback.
        /// </summary>
        /// <param name="playbackId">The playback ID of the cue list containing the cue.</param>
        /// <returns>The playback information for the specified playback.</returns>
        public Task<Playback?> GetPlayback(int playbackId, bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport
                    .GetJsonAsync<JsonInformation<Playback>>(
                        $"titan/playback/{playbackId}",
                        token)
                    .ConfigureAwait(false);

                return result?.Information;

            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Playbacks)}.{nameof(GetPlayback)}",
            category: nameof(Playbacks),
            schedule: new CommandScheduleOptions
            {
                Boundary = ordered
                    ? OrderingBoundary.Global
                    : OrderingBoundary.None
            },
            lane: ordered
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
            CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FirePlaybackAtLevel?{handle.ToQueryArgument("handle")}&level={level}&alwaysRefire=false"),
                cancellationToken: cancellationToken);
        }

        public Task<ContinuousUpdateResult> Play(
            HandleReference handle,
            double level,
            CancellationToken cancellationToken = default)
        {
            string target =
                handle.ToQueryArgument("handle");

            var key = new ContinuousControlKey(
                nameof(Playbacks),
                target,
                "Level");

            string requestPath = FormattableString.Invariant(
                $"/titan/script/2/Playbacks/PlayPlayback?{target}&level_level={level}&accuracy=0.01");

            return _dispatcher.EnqueueLatest(
                key,
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token),

                operationName: $"{nameof(Playbacks)}.{nameof(Play)}",
                category: nameof(Playbacks),
                cancellationToken: cancellationToken);
        }

        public Task FlashDown(
            HandleReference handle,
            CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FlashPlayback?{handle.ToQueryArgument("handle")}"), 
                cancellationToken: cancellationToken);
        }

        public Task FlashUp(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ClearFlashPlayback?{handle.ToQueryArgument("handle")}"), 
                cancellationToken: cancellationToken);
        }

        public Task TimedFlashDown(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/FlashTimedPlayback?{handle.ToQueryArgument("handle")}"),
                cancellationToken: cancellationToken);
        }

        public Task TimedFlashUp(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ClearFlashTimedPlayback?{handle.ToQueryArgument("handle")}"),
                cancellationToken: cancellationToken);
        }

        public Task ToggleLatch(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ToggleLatchPlayback?{handle.ToQueryArgument("handle")}"),
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Kills the specified playback aithout releasing.
        /// </summary>
        /// <param name="userNumber">The user number of the playback to kill.</param>
        public Task Kill(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/KillPlayback?{handle.ToQueryArgument("handle")}"),
                cancellationToken: cancellationToken);
        }

        public Task Release(HandleReference handle, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/ReleasePlayback?{handle.ToQueryArgument("handle")}"),
                cancellationToken: cancellationToken);
        }

        public Task TapTempo(HandleReference handle, DateTime dateTime)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/TapTempo?{handle.ToQueryArgument("handle")}&dateTime={dateTime.ToString("o")}"));
        }

        /// <summary>
        /// Kills all running playbacks without releasing.
        /// </summary>
        public Task KillAll(CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                "titan/script/2/Playbacks/KillAllPlaybacks",
                cancellationToken: cancellationToken);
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
            CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                FormattableString.Invariant(
                    $"titan/script/2/Playbacks/StoreCue?group={group}&index={index}&updateOnly={updateOnly}"),
                cancellationToken: cancellationToken);
        }

        private Task EnqueueCommand(
            string requestPath,
            TaskPriority priority = TaskPriority.High,
            CancellationToken cancellationToken = default,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token),

                priority: priority,
                operationName: $"{nameof(Playbacks)}.{operationName}",
                category: nameof(Playbacks),
                cancellationToken: cancellationToken);
        }
    }
}
