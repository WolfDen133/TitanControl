using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Diagnostics
{
    public readonly record struct CommandMeasurement(
        string OperationName, 
        TimeSpan QueueDuration,
        TimeSpan ExecutionDuration,
        CommandOutcome Outcome,
        string QueueName = "Control")
    {
        public TimeSpan TotalDuration =>
            QueueDuration + ExecutionDuration;
    }

    public enum CommandOutcome
    {
        Succeeded,
        Failed,
        Cancelled,
        TimedOut,
        Expired
    }
}
