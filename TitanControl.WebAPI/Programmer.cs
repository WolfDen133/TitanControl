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
    public class Programmer
    {
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        /// <summary>
        /// Initializes a new instance of the <see cref="Programmer"/> class.
        /// </summary>
        internal Programmer(TitanHttpTransport transport, TitanCommandDispatcher dispatcher)
        {
            _transport = transport;
            _dispatcher = dispatcher;
        }

        /// <summary>
        /// Sets all attributes in the selected fixtures to their locate values. For a moving head this is normally straight down and open white.
        /// </summary>
        public Task LocateSelectedFixtures(CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/LocateSelectedFixtures?allAttributes=true"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Sets the dimmer level of the selected fixtures to the given level.
        /// </summary>
        /// <param name="level">The level as a percentage.</param>
        public Task SetDimmerLevel(double level, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/SetDimmerLevel?level={level}"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Sets the attribute current value of all currently selected fixtures.
        /// </summary>
        /// <param name="controlName">Name of the control.</param>
        /// <param name="functionName">Name of the function.</param>
        /// <param name="value">The value to set the control to where 1 is full and 0 is off..</param>
        public Task SetControlValue(string controlName, string functionName, double value, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/SetControlValueByName?controlName={Uri.EscapeDataString(controlName)}&functionName={Uri.EscapeDataString(functionName)}&value={value}&programmer=true&createRestorePoint=false"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        public Task SetControlValueById(int controlId, int functionId, float value, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/SetControlValueById?controlId={controlId}&functionId={functionId}&value={value}&programmer=true&createRestorePoint=true"), cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Sets the selected fixture colour mix channels to levels to recreate the specified HSI value.
        /// </summary>
        /// <param name="hue">The hue.</param>
        /// <param name="saturation">The saturation.</param>
        /// <param name="intensity">The intensity.</param>
        public Task SetColourControlHSI(double hue, double saturation, double intensity, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/SetColourControlValues?hsi={hue},{saturation},{intensity}&programmer=true&createRestorePoint=false"),
                cancellationToken, endpoint, CommandLane.Stateful);
        }

        /// <summary>
        /// Sets the selected dimmer x fade.
        /// </summary>
        /// <param name="xFadeOn">if set to true [x fade on].</param>
        public Task SetSelectedDimmerxFade(bool xFadeOn, CancellationToken cancellationToken = default, TitanEndpoint endpoint = TitanEndpoint.Normal)
        {
            return EnqueueCommand(
                FormattableString.Invariant($"titan/script/2/Programmer/Editor/Fixtures/SetSelectedDimmerxFade?xFadeOn={xFadeOn}"),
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
                operationName: $"{nameof(Programmer)}.{operationName}",
                category: nameof(Programmer),
                cancellationToken: cancellationToken,
                lane: lane);
        }
    }
}
