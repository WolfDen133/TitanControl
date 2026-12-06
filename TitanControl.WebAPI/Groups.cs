using TitanControl.WebAPI.Queue.Continuous;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using System.Runtime.CompilerServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TitanControl.WebAPI.Data;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI
{
    public class Groups
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        internal Groups(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        public Task Level(HandleReference handle, float value, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Group/SetGroupHandleFaderLevel?{handle.ToQueryArgument("handle")}&value={value}&accuracy=1.00"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Optional latest-value scheduling for a group fader. Use only when intermediate
        /// values have no meaningful side effects on the desk.
        /// </summary>
        public Task<ContinuousUpdateResult> LevelLatest(
            HandleReference handle, float value,
            CancellationToken cancellationToken = default,
            TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            string target = handle.ToQueryArgument("handle");
            var key = new ContinuousControlKey(nameof(Groups), target, "Level", endpoint);
            string path = FormattableString.Invariant(
                $"titan/script/2/Group/SetGroupHandleFaderLevel?{target}&value={value}&accuracy=1.00");
            return _dispatcher.EnqueueLatest(key,
                token => _transport.ExecuteCommandAsync(path, token, endpoint: endpoint),
                operationName: $"{nameof(Groups)}.{nameof(LevelLatest)}",
                category: nameof(Groups), cancellationToken: cancellationToken);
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
                operationName: $"{nameof(Groups)}.{operationName}",
                category: nameof(Groups),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
