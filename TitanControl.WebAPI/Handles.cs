using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Transport;
using TitanControl.WebAPI.Dispatching;

namespace TitanControl.WebAPI
{
    public class Handles
    {
        private TitanHttpTransport _transport;
        private TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="HandleWorlds"/> class.
        /// </summary>
        /// <param name="http">The HTTP.</param>
        internal Handles(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        #region Handles
        
        public Task<Handle[]?> GetHandles(string handleGroupId = "", int pageIndex = -1, bool verbose = false, bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                if (string.IsNullOrEmpty(handleGroupId))
                    return await _transport.GetJsonAsync<Handle[]>($"titan/handles{(verbose ? "?verbose=true" : "")}", token);
                
                if (pageIndex > 0)
                    return await _transport.GetJsonAsync<Handle[]>($"titan/handles/{handleGroupId}{(verbose ? "?verbose=true" : "")}", token);
                
                return await _transport.GetJsonAsync<Handle[]>($"titan/handles/{handleGroupId}/{pageIndex}{(verbose ? "?verbose=true" : "")}", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandles)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        public Task<int[]?> GetAllTitanIds(bool includeUnassigned = true, bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<int[]>($"/titan/script/2/Handles/GetAllTitanIds?includeUnassigned={includeUnassigned}", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetAllTitanIds)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        /// <summary>
        /// Gets the handle information for a handle using the user number of the playback handle.
        /// </summary>
        /// <param name="userNumber">The playback user number to search for.</param>
        /// <returns>The handle information for the requested playback handle.</returns>
        public Task<Handle?> GetHandleFromUserNumber(int userNumber, string handleType = "playbackHandle", bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<Handle?>($"titan/script/2/Handles/GetHandleFromUserNumber?handleXmlNodeName={handleType}&userNumber={userNumber}", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandleFromUserNumber)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        public Task<Handle?> GetHandleFromTitanId(int titanId, string handleType = "handle", bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<Handle?>($"titan/script/2/Handles/GetHandleFromId?handleXmlNodeName={handleType}&id={titanId}", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(GetHandleFromTitanId)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        #endregion

        #region Handle Worlds

        public Task SetHandleWorld(Guid worldId, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand($"titan/script/2/Handles/SetHandleWorld?worldId={worldId}", TaskPriority.High, cancellationToken);
        }

        public Task RenameHandleWorld(Guid worldId, string worldLegend, CancellationToken cancellationToken = default)
        {
            return EnqueueCommand($"titan/script/2/Handles/RenameHandleWorld?worldId={worldId}&worldLegend={worldLegend}", TaskPriority.High, cancellationToken);
        }

        public Task<string?> CurrentWorldId(bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<string?>($"titan/get/2/Handles/CurrentWorldId", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(CurrentWorldId)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        public Task<string?> CurrentWorldName(bool ordered = true, CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                return await _transport.GetJsonAsync<string?>($"titan/get/2/Handles/CurrentWorldName", token);
            },
            priority: TaskPriority.Normal,
            operationName: $"{nameof(Handles)}.{nameof(CurrentWorldName)}",
            category: nameof(Handles),
            cancellationToken: cancellationToken,
            lane: ordered
                ? CommandLane.Stateful
                : CommandLane.Background);
        }

        #endregion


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
                operationName: $"{nameof(Handles)}.{operationName}",
                category: nameof(Handles),
                cancellationToken: cancellationToken);
        }
    }
}
