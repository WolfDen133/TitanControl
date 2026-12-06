using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Transport;
using System.Runtime.CompilerServices;
using TitanControl.WebAPI.Queue;

namespace TitanControl.WebAPI
{
    public class Macros
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Macros"/> class.
        /// </summary>
        internal Macros(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Gets the macro ids for macros in the current show.
        /// </summary>
        /// <param name="includeUnassignedHandles">if set to <c>true</c> [include unassigned handles].</param>
        /// <returns></returns>
        public Task<IEnumerable<string>?> GetMacroIds(bool includeUnassignedHandles = false, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<IEnumerable<string>>(
                    FormattableString.Invariant($"titan/script/2/UserMacros/GetAllMacroIds?includeUnassignedHandles={includeUnassignedHandles}"), token, endpoint: endpoint).ConfigureAwait(false);
                return result;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(Macros)}.GetMacroIds", category: nameof(Macros),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        /// <summary>
        /// Exports the macro the specified macro from the show and return the macro as XML.
        /// </summary>
        /// <param name="macroId">The ID of the macro to export.</param>
        /// <returns>THe macro in XML format.</returns>
        public Task<string?> ExportMacro(string macroId, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(async token =>
            {
                var result = await _transport.GetJsonAsync<string>(
                    FormattableString.Invariant($"titan/script/2/UserMacros/ExportXml?macroId={Uri.EscapeDataString(macroId)}"), token, endpoint: endpoint).ConfigureAwait(false);
                return result;
            }, priority: TaskPriority.High,
               operationName: $"{nameof(Macros)}.ExportMacro", category: nameof(Macros),
               cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        private class ImportArguments
        {
            public string Script { get; set; } = null!;
        }

        /// <summary>
        /// Imports the XML macro script into the current show so it can be used in that show.
        /// </summary>
        /// <param name="macroScript">The XML macro script containing the macro to be imported.</param>
        public Task ImportMacro(string macroScript, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return _dispatcher.Enqueue(
                token => _transport.PostJsonCommandAsync(
                    "titan/script/2/UserMacros/ImportXml",
                    new ImportArguments { Script = macroScript }, token, endpoint: endpoint),
                priority: TaskPriority.High, operationName: $"{nameof(Macros)}.{nameof(ImportMacro)}",
                category: nameof(Macros), cancellationToken: cancellationToken, lane: CommandLane.Stateful);
        }

        /// <summary>
        /// Recalls the macro adn runs it within the current show.
        /// </summary>
        /// <param name="macroId">The ID of the macro to recall and run.</param>
        public Task RecallMacro(string macroId, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/UserMacros/RecallMacroById?macroId={Uri.EscapeDataString(macroId)}"),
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
                operationName: $"{nameof(Macros)}.{operationName}",
                category: nameof(Macros),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
