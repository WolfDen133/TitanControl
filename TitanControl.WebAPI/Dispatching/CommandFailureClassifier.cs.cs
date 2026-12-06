using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.Dispatching
{
    public sealed class CommandFailureClassifier
    {
        public static CommandFailureDisposition Classify(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            return exception switch
            {
                QueueCapacityException =>
                    CommandFailureDisposition.NotDispatched,

                CommandExpiredException =>
                    CommandFailureDisposition.NotDispatched,

                TitanEndpointUnavailableException =>
                    CommandFailureDisposition.NotDispatched,

                _ =>
                    CommandFailureDisposition.OutcomeUnknown
            };
        }
    }
}
