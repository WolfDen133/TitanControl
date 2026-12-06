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
    public class Palettes
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Palettes"/> class.
        /// </summary>
        internal Palettes(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Applies a palette to the current fixture selection or if not fixtures are selected all fixtures.
        /// </summary>
        /// <param name="handle">The handle for the palette you want to apply.</param>
        /// <param name="withTimes">Whether the palette should snap or run with the current palette fade times.</param>
        /// <returns></returns>
        public Task ApplyPalette(HandleReference handle, bool withTimes = true, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Palette/ApplyPalette?{handle.ToQueryArgument("handle")}&usePaletteTimes={withTimes}"),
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
                operationName: $"{nameof(Palettes)}.{operationName}",
                category: nameof(Palettes),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
