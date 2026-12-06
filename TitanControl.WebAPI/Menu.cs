using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using System.Runtime.CompilerServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI
{
    public class Menu
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Menu"/> class.
        /// </summary>
        internal Menu(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Inject an input to the menu system. Inputs are button hardware actions such as button presses and fader movements and pseudo actions such as fixture handle press or palette key press
        /// </summary>
        /// <param name="type">Type of the input. (OnButtonDown, OnButtonUp, etc)</param>
        /// <param name="id">The id of the input.</param>
        /// <param name="group">The panel group or region of the input.</param>
        /// <param name="index">The index of the input in that group.</param>
        public Task InjectInput(string type, string id, string group, int index, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Menu/InjectInput?type={Uri.EscapeDataString(type)}&id={Uri.EscapeDataString(id)}&group={Uri.EscapeDataString(group)}&index={index}"),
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
                operationName: $"{nameof(Menu)}.{operationName}",
                category: nameof(Menu),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
