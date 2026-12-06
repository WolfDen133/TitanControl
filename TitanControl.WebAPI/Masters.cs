using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI
{
    public sealed class Masters
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        internal Masters(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Performs a native tempo tap on the specified BPM master.
        /// The timestamp is generated internally by Titan.
        /// </summary>
        /// <param name="handle">The Handle Reference of the BPM master.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="endpoint">The Titan WebAPI endpoint.</param>
        /// <returns>A task representing the tap command.</returns>
        public Task TapTempo(
            HandleReference handle,
            CancellationToken cancellationToken = default,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            string requestPath =
                $"titan/script/Masters/TapTempo?" +
                $"{handle.ToQueryArgument("handle")}&" +
                "timestamp=Math.GetCurrentTimeStamp()";

            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token,
                    endpoint: endpoint),

                priority: TaskPriority.High,

                operationName:
                    $"{nameof(Masters)}.{nameof(TapTempo)}",

                category: nameof(Masters),

                cancellationToken: cancellationToken,

                lane: CommandLane.Live);
        }

        /// <summary>
        /// Fires the specified playback at the specified level..
        /// </summary>
        /// <param name="userNumber">The user number of the playback to fire.</param>
        /// <param name="level">The level to fire the playback at where 1 is full and 0 is off.</param>
        public Task<ContinuousUpdateResult> Level(
            HandleReference handle,
            float level,
            CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            string target =
                handle.ToQueryArgument("handle");

            var key = new ContinuousControlKey(
                nameof(Masters),
                target,
                "Level", endpoint);

            string requestPath = FormattableString.Invariant(
                $"titan/script/2/Masters/SetMaster?{target}&value={level}");

            return _dispatcher.EnqueueLatest(
                key,
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token, endpoint: endpoint),

                operationName: $"{nameof(Masters)}.{nameof(Level)}",
                category: nameof(Masters),
                cancellationToken: cancellationToken);
        }


        public Task<float> GetBPM(
            HandleReference? handle = null,
            MasterTypes type = MasterTypes.None,
            bool ordered = true,
            CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                if (handle == null)
                {
                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/ClearHandleOptionsFilter",
                        token, endpoint: endpoint).ConfigureAwait(false);

                    return await _transport.GetJsonAsync<float>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/BPM",
                        token, endpoint: endpoint).ConfigureAwait(false);
                }

                if (type != MasterTypes.BPM)
                    return -1f;

                try
                {
                    await _transport.ExecuteCommandAsync(
                        $"titan/script/2/Handles/SetSourceHandleFromHandle?{handle.ToQueryArgument("handle")}",
                        token, endpoint: endpoint).ConfigureAwait(false);

                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/FilterHandleOptions",
                        token, endpoint: endpoint).ConfigureAwait(false);

                    return await _transport.GetJsonAsync<float>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/BPM",
                        token, endpoint: endpoint).ConfigureAwait(false);
                }
                finally
                {
                    await ClearHandleOptionsSafelyAsync(endpoint)
                        .ConfigureAwait(false);
                }

            }, priority: TaskPriority.High,
               operationName: $"{nameof(Masters)}.{nameof(GetBPM)}",
               category: nameof(Masters),
               cancellationToken: cancellationToken,
               lane: CommandLane.Stateful);
        }

        private async Task ClearHandleOptionsSafelyAsync(TitanEndpoint endpoint)
        {
            try
            {
                await _transport.ExecuteCommandAsync(
                    "titan/script/2/Handles/ClearHandleOptionsFilter",
                    CancellationToken.None,
                    timeout: TimeSpan.FromMilliseconds(500), endpoint: endpoint)
                    .ConfigureAwait(false);
            }
            catch (System.Exception exception)
            {
                Log.Error(
                    exception,
                    "Failed to clear Titan handle options filter.",
                    category: nameof(Masters));
            }
        }

        public Task ClearHandleOptions(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                "titan/script/2/Handles/ClearHandleOptionsFilter",
                priority: TaskPriority.High,
                cancellationToken: cancellationToken, endpoint: endpoint);
        }

        public Task<int> GetRange (HandleReference? handle = null, MasterTypes type = MasterTypes.None, bool ordered = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                if (handle == null ||
                    type == MasterTypes.None)
                    return -1;

                try
                {
                    await _transport.ExecuteCommandAsync(
                        $"titan/script/2/Handles/SetSourceHandleFromHandle?{handle.ToQueryArgument("handle")}",
                        token, endpoint: endpoint).ConfigureAwait(false);


                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/FilterHandleOptions",
                        token, endpoint: endpoint).ConfigureAwait(false);

                    int value = await _transport.GetJsonAsync<int>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/Range",
                        token, endpoint: endpoint).ConfigureAwait(false);

                    return value;
                }
                finally
                {
                    await ClearHandleOptionsSafelyAsync(endpoint)
                        .ConfigureAwait(false);
                }


            }, priority: TaskPriority.High,
               operationName: $"{nameof(Masters)}.{nameof(GetRange)}",
               category: nameof(Masters),
               cancellationToken: cancellationToken,
               lane: CommandLane.Stateful);
        }

        public Task SetSourceFromHandle(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                $"titan/script/2/Handles/SetSourceHandleFromHandle?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        public Task Flash(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                $"titan/script/2/Masters/Flash?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        public Task ClearFlash(HandleReference handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                $"titan/script/2/Masters/ClearFlash?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        public Task FilterHandleOptions(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                "titan/script/2/Handles/FilterHandleOptions",
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        public Task ClearHandleOptionsFilter (CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                "titan/script/2/Handles/ClearHandleOptionsFilter",
                priority: TaskPriority.High, cancellationToken: cancellationToken, endpoint: endpoint);
        }

        private static string ToQArgument(MasterTypes type)
        {
            return type switch
            {
                MasterTypes.Size => "Scaleable",
                MasterTypes.Rate => "Scaleable",
                MasterTypes.BPM => "Bpm",
                _ => RateMasterTypes.None
            };
        }

        private Task EnqueueCommand(
            string requestPath,
            TaskPriority priority = TaskPriority.High,
            TitanEndpoint endpoint = TitanEndpoint.Normal,
            CancellationToken cancellationToken = default,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token,
                    endpoint: endpoint),

                priority: priority,
                operationName: $"{nameof(Masters)}.{operationName}",
                category: nameof(Masters),
                cancellationToken: cancellationToken);
        }
    }
}
