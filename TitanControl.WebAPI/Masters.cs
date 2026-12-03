using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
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
        private TitanHttpTransport _transport;
        private TitanCommandDispatcher _dispatcher;

        public Masters(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Fires the specified playback at the specified level..
        /// </summary>
        /// <param name="userNumber">The user number of the playback to fire.</param>
        /// <param name="level">The level to fire the playback at where 1 is full and 0 is off.</param>
        public Task<ContinuousUpdateResult> Level(
            HandleReference handle,
            float level,
            CancellationToken cancellationToken = default)
        {
            string target =
                handle.ToQueryArgument("handle");

            var key = new ContinuousControlKey(
                nameof(Masters),
                target,
                "Level");

            string requestPath = FormattableString.Invariant(
                $"titan/script/2/Masters/SetMaster?{target}&value={level}");

            return _dispatcher.EnqueueLatest(
                key,
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token),

                operationName: $"{nameof(Masters)}.{nameof(Level)}",
                category: nameof(Masters),
                cancellationToken: cancellationToken);
        }

        /* Broken :(
        public async Task TapTempo (HandleReference handle, DateTime dateTime)
        {
            var responce = http.GetAsync($"titan/script/2/Masters/TapTempo?{handle.ToQueryArgument("handle")}&panelTimeStamp={dateTime}").Result;
        }*/

        public Task<float> GetBPM(
            HandleReference? handle = null,
            MasterTypes type = MasterTypes.None,
            bool ordered = true,
            CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                if (handle == null)
                {
                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/ClearHandleOptionsFilter",
                        token).ConfigureAwait(false);

                    return await _transport.GetJsonAsync<float>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/BPM",
                        token).ConfigureAwait(false);
                }

                if (type != MasterTypes.BPM)
                    return -1f;

                try
                {
                    await _transport.ExecuteCommandAsync(
                        $"titan/script/2/Handles/SetSourceHandleFromHandle?{handle.ToQueryArgument("handle")}",
                        token).ConfigureAwait(false);

                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/FilterHandleOptions",
                        token).ConfigureAwait(false);

                    return await _transport.GetJsonAsync<float>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/BPM",
                        token).ConfigureAwait(false);
                }
                finally
                {
                    await ClearHandleOptionsSafelyAsync()
                        .ConfigureAwait(false);
                }

            }, priority: TaskPriority.Low,
               operationName: $"{nameof(Masters)}.{nameof(GetBPM)}",
               category: nameof(Masters),
               cancellationToken: cancellationToken,
               lane: CommandLane.Stateful);
        }

        private async Task ClearHandleOptionsSafelyAsync()
        {
            try
            {
                await _transport.ExecuteCommandAsync(
                    "titan/script/2/Handles/ClearHandleOptionsFilter",
                    CancellationToken.None,
                    timeout: TimeSpan.FromMilliseconds(500))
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

        public Task ClearHandleOptions(CancellationToken cancellationToken = default)
        {
            return EnqueueCommand(
                "titan/script/2/Handles/ClearHandleOptionsFilter",
                priority: TaskPriority.Low,
                cancellationToken: cancellationToken);
        }

        public Task<int> GetRange (HandleReference? handle = null, MasterTypes type = MasterTypes.None, bool ordered = true, CancellationToken cancellationToken = default)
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
                        token).ConfigureAwait(false);


                    await _transport.ExecuteCommandAsync(
                        "titan/script/2/Handles/FilterHandleOptions",
                        token).ConfigureAwait(false);

                    int value = await _transport.GetJsonAsync<int>(
                        $"titan/get/2/HandleOptions/Masters/{ToQArgument(type)}/Range",
                        token).ConfigureAwait(false);

                    return value;
                }
                finally
                {
                    await ClearHandleOptionsSafelyAsync()
                        .ConfigureAwait(false);
                }
                 

            }, priority: TaskPriority.Low,
               operationName: $"{nameof(Masters)}.{nameof(GetRange)}",
               category: nameof(Masters),
               cancellationToken: cancellationToken,
               lane: CommandLane.Stateful);
        }

        public Task SetSourceFromHandle(HandleReference handle)
        {
            return EnqueueCommand(
                $"titan/script/2/Handles/SetSourceHandleFromHandle?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.Low);
        }

        public Task Flash(HandleReference handle)
        {
            return EnqueueCommand(
                $"titan/script/2/Masters/Flash?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.High);
        }

        public Task ClearFlash(HandleReference handle)
        {
            return EnqueueCommand(
                $"titan/script/2/Masters/ClearFlash?{handle.ToQueryArgument("handle")}",
                priority: TaskPriority.High);
        }

        public Task FilterHandleOptions()
        {
            return EnqueueCommand(
                "titan/script/2/Handles/FilterHandleOptions",
                priority: TaskPriority.Low);
        }

        public Task ClearHandleOptionsFilter ()
        {
            return EnqueueCommand(
                "titan/script/2/Handles/ClearHandleOptionsFilter",
                priority: TaskPriority.Low);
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
            CancellationToken cancellationToken = default,
            [CallerMemberName] string operationName = "")
        {
            return _dispatcher.Enqueue(
                token => _transport.ExecuteCommandAsync(
                    requestPath,
                    token),

                priority: priority,
                operationName: $"{nameof(Masters)}.{operationName}",
                category: nameof(Masters),
                cancellationToken: cancellationToken);
        }
    }
}
