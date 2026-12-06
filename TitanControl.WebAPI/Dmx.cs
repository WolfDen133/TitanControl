using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using System.Runtime.CompilerServices;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI
{
    /// <summary>
    /// Implements WebAPI methods related to the DMX output.
    /// </summary>
    public class Dmx
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Dmx"/> class.
        /// </summary>
        internal Dmx(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Sets the streaming ACN merge priority.
        /// </summary>
        /// <param name="mergePriority">The merge priority where a higher priority will take presidence over a lower priority.</param>
        public Task SetMergePriority(int mergePriority = 100, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Dmx/SetMergePriority?mergePriority={mergePriority}"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Allow the user to enable or disable DMX output.
        /// </summary>
        /// <param name="freeze">If set to true freeze the output.</param>
        public Task FreezeDmx(bool freeze, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Dmx/FreezeDmx?freeze={freeze}"),
                cancellationToken, endpoint, CommandLane.Stateful);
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
                operationName: $"{nameof(Dmx)}.{operationName}",
                category: nameof(Dmx),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
