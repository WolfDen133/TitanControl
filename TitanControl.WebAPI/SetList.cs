using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using System.Runtime.CompilerServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data.Conversion;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI
{
    public class SetList
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="SetList"/> class.
        /// </summary>
        internal SetList(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Gets the information for the specified set list.
        /// </summary>
        /// <param name="setListId">The ID of the set list to return information for.</param>
        /// <returns>The set list information.</returns>
        public Task<Data.Model.SetList?> GetSetList(int setListId, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<JsonInformation<Data.Model.SetList>>(
                    FormattableString.Invariant($"titan/setlist/{setListId}"), token, endpoint: endpoint).ConfigureAwait(false);
                return result?.Information;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(SetList)}.GetSetList", category: nameof(SetList),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        /// <summary>
        /// Gets the set list track information for a track within a set list.
        /// </summary>
        /// <param name="setListId">The ID of the set list containing the track.</param>
        /// <param name="trackId">The ID of the track within the set list.</param>
        /// <returns>The set list track information.</returns>
        public Task<SetListTrack?> GetSetListTrack(int setListId, int trackId, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<JsonInformation<SetListTrack>>(
                    FormattableString.Invariant($"titan/setListId/{setListId}/track/{trackId}"), token, endpoint: endpoint).ConfigureAwait(false);
                return result?.Information;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(SetList)}.GetSetListTrack", category: nameof(SetList),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        /// <summary>
        /// Select the active set list.
        /// </summary>
        /// <param name="handle">The handle for the set list.</param>
        public Task SelectList(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/SetList/SelectListHandle?{handle.ToQueryArgument("setListHandle")}"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }


        /// <summary>
        /// Gets the handle for the active set list track.
        /// </summary>
        /// <returns>The track handle for the active track.</returns>
        public Task<Handle?> GetActiveTrack(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<Handle>(
                    FormattableString.Invariant($"titan/get/2/SetList/ActiveTrack"), token, endpoint: endpoint).ConfigureAwait(false);
                return result;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(SetList)}.GetActiveTrack", category: nameof(SetList),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        /// <summary>
        /// Fires the next track in the active list.
        /// </summary>
        public Task NextTrack(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/SetList/NextTrack"),
                cancellationToken, endpoint, CommandLane.Live);
        }

        /// <summary>
        /// Fires the previous track in the active list.
        /// </summary>
        public Task PreviousTrack(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/SetList/PreviousTrack"),
                cancellationToken, endpoint, CommandLane.Live);
        }

        /// <summary>
        /// Fires the track.
        /// </summary>
        /// <param name="handle">The handle of the track to fire.</param>
        public Task FireTrack(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/SetList/FireTrack?{handle.ToQueryArgument("trackHandle")}"),
                cancellationToken, endpoint, CommandLane.Live);
        }


        private Task EnqueueCommand(
            string requestPath,
            CancellationToken cancellationToken,
            TitanEndpoint endpoint,
            CommandLane lane,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(requestPath, token, endpoint: endpoint),
                priority: TaskPriority.High,
                operationName: $"{nameof(SetList)}.{operationName}",
                category: nameof(SetList),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
