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
    public class Selection
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Selection"/> class.
        /// </summary>
        internal Selection(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Allows you to select a range fixture in the editor, when you select a fixture you can modify values for the selected fixtures.
        /// </summary>
        /// <param name="handle">The handle.</param>
        public Task SelectFixturesFromHandles(IEnumerable<HandleReference> handle, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Selection/Context/Programmer/SelectFixturesFromHandles?{handle.ToQueryArgument("handleList")}"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        public Task<int[]?> GetSelectedFixtureIds(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<int[]>(
                    FormattableString.Invariant($"titan/script/2/Selection/Context/Programmer/GetSelectedFixtureIds"), token, endpoint: endpoint).ConfigureAwait(false);
                return result;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(Selection)}.GetSelectedFixtureIds", category: nameof(Selection),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        public Task NextFixture(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Selection/PatternNext"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        public Task PreviousFixture(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Selection/PatternPrevious"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        public Task ClearPattern(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Selection/ClearPatternSelect"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }


        /// <summary>
        /// Clears the current selection and creates a restore point.
        /// </summary>
        public Task Clear(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Selection/Context/Programmer/Clear"),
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
                operationName: $"{nameof(Selection)}.{operationName}",
                category: nameof(Selection),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
