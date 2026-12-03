using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Dispatching.Scheduling
{
    public sealed class CommandExpiredException : TimeoutException
    {
        public string OperationName { get; } = string.Empty;

        public TimeSpan QueueAge { get; }

        public TimeSpan MaximumQueueAge { get; }

        public CommandExpiredException(
            string operationName,
            TimeSpan queueAge,
            TimeSpan maximumQueueAge)
            : base(
                $"Operation '{operationName}' expired " +
                $"after waiting {queueAge.TotalMilliseconds:F1}ms.")
        {
            OperationName = operationName;
            QueueAge = queueAge;
            MaximumQueueAge = maximumQueueAge;
        }
    }
}
