using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Caching;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI
{
    public class Handles
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;
        private readonly TitanStateCache _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="Handles"/> class.
        /// </summary>
        internal Handles(TitanHttpTransport transport, TitanCommandDispatcher dispatcher, TitanStateCache state)
        {
            _transport = transport;
            _dispatcher = dispatcher;
            _state = state;
        }

        #region Handles

        public Task<Handle[]?> GetHandles(string handleGroupId = "", int pageIndex = -1, bool verbose = false, bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                string path = string.IsNullOrEmpty(handleGroupId)
                    ? "titan/handles"
                    : pageIndex < 0
                        ? $"titan/handles/{Uri.EscapeDataString(handleGroupId)}"
                        : $"titan/handles/{Uri.EscapeDataString(handleGroupId)}/{pageIndex}";
                if (verbose) path += "?verbose=true";
                var stamp = _state.BeginHandleRefresh();

                var liveStamp = verbose
                    ? _state.BeginLivePlaybackRefresh()
                    : (RefreshStamp?)null;

                var handles = await _transport
                    .GetJsonAsync<Handle[]>(
                        path,
                        token,
                        endpoint: endpoint)
                    .ConfigureAwait(false);

                if (handles is not null)
                {
                    _state.UpdateHandles(
                        handles,
                        endpoint,
                        stamp);

                    if (verbose)
                    {
                        foreach (var handle in handles)
                        {
                            var information =
                                handle.GetLivePlaybackInformation();

                            if (information is not null)
                            {
                                _state.UpdateLivePlayback(
                                    information,
                                    endpoint,
                                    liveStamp);
                            }
                        }
                    }
                }

                return handles;
            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandles)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered || endpoint == TitanEndpoint.Interactive
                ? CommandLane.Stateful
                : CommandLane.Background,
            schedule: new CommandScheduleOptions { Boundary = ordered || endpoint == TitanEndpoint.Interactive ? OrderingBoundary.Global : OrderingBoundary.None });
        }

        public Task<int[]?> GetAllTitanIds(bool includeUnassigned = true, bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<int[]>($"/titan/script/2/Handles/GetAllTitanIds?includeUnassigned={includeUnassigned}", token, endpoint: endpoint);
            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetAllTitanIds)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered || endpoint == TitanEndpoint.Interactive
                ? CommandLane.Stateful
                : CommandLane.Background,
            schedule: new CommandScheduleOptions { Boundary = ordered || endpoint == TitanEndpoint.Interactive ? OrderingBoundary.Global : OrderingBoundary.None });
        }

        /// <summary>
        /// Gets the handle information for a handle using the user number of the playback handle.
        /// </summary>
        /// <param name="userNumber">The playback user number to search for.</param>
        /// <returns>The handle information for the requested playback handle.</returns>
        public Task<Handle?> GetHandleFromUserNumber(int userNumber, string handleType = "playbackHandle", bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var stamp = _state.BeginHandleRefresh();
                var handle = await _transport.GetJsonAsync<Handle>($"titan/script/2/Handles/GetHandleFromUserNumber?handleXmlNodeName={Uri.EscapeDataString(handleType)}&userNumber={userNumber}", token, endpoint: endpoint).ConfigureAwait(false);
                if (handle is not null)
                    _state.UpdateHandle(
                        handle,
                        endpoint,
                        stamp);
                return handle;
            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandleFromUserNumber)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered || endpoint == TitanEndpoint.Interactive
                ? CommandLane.Stateful
                : CommandLane.Background,
            schedule: new CommandScheduleOptions { Boundary = ordered || endpoint == TitanEndpoint.Interactive ? OrderingBoundary.Global : OrderingBoundary.None });
        }

        public Task<Handle?> GetHandleFromTitanId(int titanId, string handleType = "handle", bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var handle = await _transport.GetJsonAsync<Handle>($"titan/script/2/Handles/GetHandleFromId?handleXmlNodeName={Uri.EscapeDataString(handleType)}&id={titanId}", token, endpoint: endpoint).ConfigureAwait(false);
                if (handle is not null) _state.UpdateHandle(handle, endpoint);
                return handle;
            },
            priority: ordered || endpoint == TitanEndpoint.Interactive ? TaskPriority.High : TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandleFromTitanId)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered || endpoint == TitanEndpoint.Interactive
                ? CommandLane.Stateful
                : CommandLane.Background,
            schedule: new CommandScheduleOptions { Boundary = ordered || endpoint == TitanEndpoint.Interactive ? OrderingBoundary.Global : OrderingBoundary.None });
        }

        #endregion

        #region Handle Worlds

        public Task SetHandleWorld(Guid worldId, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand($"titan/script/2/Handles/SetHandleWorld?worldId={worldId}", TaskPriority.High, cancellationToken, endpoint);
        }

        public Task RenameHandleWorld(Guid worldId, string worldLegend, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand($"titan/script/2/Handles/RenameHandleWorld?worldId={worldId}&worldLegend={Uri.EscapeDataString(worldLegend)}", TaskPriority.High, cancellationToken, endpoint);
        }

        public Task<string?> CurrentWorldId(bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<string?>($"titan/get/2/Handles/CurrentWorldId", token, endpoint: endpoint);
            },
            priority: TaskPriority.High,
            operationName: $"{nameof(Handles)}.{nameof(CurrentWorldId)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: CommandLane.Stateful,
            schedule: new CommandScheduleOptions { Boundary = OrderingBoundary.Global });
        }

        public Task<string?> CurrentWorldName(bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<string?>($"titan/get/2/Handles/CurrentWorldName", token, endpoint: endpoint);
            },
            priority: TaskPriority.High,
            operationName: $"{nameof(Handles)}.{nameof(CurrentWorldName)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: CommandLane.Stateful,
            schedule: new CommandScheduleOptions { Boundary = OrderingBoundary.Global });
        }

        #endregion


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
                operationName: $"{nameof(Handles)}.{operationName}",
                category: nameof(Handles),
                cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }
    }
}
