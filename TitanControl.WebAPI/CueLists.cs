using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Conversion;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI
{
    public class CueLists
    {
        private readonly TitanCommandDispatcher _dispatcher;
        private readonly TitanHttpTransport _transport;

        /// <summary>
        /// Initializes a new instance of the <see cref="CueLists"/> class.
        /// </summary>
        internal CueLists(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Gets the cue information given for a cue in a cue list using the titan ID.
        /// </summary>
        /// <param name="playbackId">The playback ID of the cue list containing the cue.</param>
        /// <param name="cueId">The ID of the cue to get information about.</param>
        /// <returns>The cue information for the specified cue.</returns>
        public Task<Cue?> GetCue(int playbackId, int cueId, bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport
                    .GetJsonAsync<JsonInformation<Cue>>(
                        $"titan/playback/{playbackId}/cue/{cueId}",
                        token, endpoint: endpoint)
                    .ConfigureAwait(false);

                return result?.Information;

            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(CueLists)}.{nameof(GetCue)}",
            category: nameof(CueLists),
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
        /// Gets or sets the live cue number of the connected cueList.
        /// </summary>
        /// <returns>The live cue number of the connected cueList.</returns>
        public Task<float> LiveCueNumber(bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport
                    .GetJsonAsync<float>(
                        $"titan/get/2/CueLists/LiveCueNumber",
                        token, endpoint: endpoint)
                    .ConfigureAwait(false);

                return result;
            },
           priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
           operationName: $"{nameof(CueLists)}.{nameof(LiveCueNumber)}",
           category: nameof(CueLists),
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
        /// Sets the next cue for the specified cue list.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        /// <param name="cueNumber">The cue number.</param>
        public Task SetNextCue(HandleReference handle, float cueNumber, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/SetNextCue?{handle.ToQueryArgument("handle")}&stepNumber={cueNumber}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Plays the given playback. If it's paused it continues, if it's running it starts the next step
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task Play(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/Play?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Plays the given playback but overides the fade time with the supplied value.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        /// <param name="fadeInTime">The fade in time.</param>
        public Task PlayWithTime(HandleReference handle, TimeSpan fadeInTime, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/PlayWithTime?{handle.ToQueryArgument("handle")}&time={fadeInTime.TotalSeconds}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Pauses the given playback, or optionally, if the playback is already paused, goes back.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        /// <param name="goBackIfPaused">Whether to perform the go back / cancel link functionality instead if the playback is already paused.</param>
        public Task Pause(HandleReference handle, bool goBackIfPaused = false, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/Pause?{handle.ToQueryArgument("handle")}&goBackIfPaused={goBackIfPaused}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Un-pauses a paused cue list if paused.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        /// <param name="time">An optional override time.</param>
        public Task Resume(HandleReference handle, TimeSpan? time = null, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/Resume?{handle.ToQueryArgument("handle")}&time={time?.TotalSeconds ?? 0}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Reviews the live cue of the supplied playback. This snaps to the previous cue then runs the live cue again.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task Review(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/Review?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Snaps back on the supplied playback. This snaps (fires without fades) to the cue previous to the live one.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task SnapBack(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/SnapBack?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }


        /// <summary>
        /// Plays back on the supplied playback. Fires the cue previous to the live one.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task GoBack(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/GoBack?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        /// <summary>
        /// Cuts the next step to live, that is runs it without fade times. Operates on the supplied playback.
        /// </summary>
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task CutNextCueToLive(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/CutNextCueToLive?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }


        /// <summary>
        /// Plays the next cue in the specified chase or cue list.
        /// <param name="handle">The handle reference for the CueList.</param>
        public Task NextStep(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/CueLists/NextStep?{handle.ToQueryArgument("handle")}"),
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        private Task EnqueueCommand(
            string requestPath,
            TaskPriority priority = TaskPriority.High,
            CancellationToken cancellationToken = default,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token, endpoint: endpoint),

                priority: priority,
                operationName: $"{nameof(CueLists)}.{operationName}",
                category: nameof(CueLists),
                cancellationToken: cancellationToken, lane: CommandLane.Live);
        }
    }
}
