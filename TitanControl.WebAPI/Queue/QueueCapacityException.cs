using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Queue
{
    public sealed class QueueCapacityException : InvalidOperationException
    {
        public string QueueName { get; }

        public int Capacity { get; }

        public QueueCapacityException(
            string queueName,
            int capacity)
            : base(
                $"The '{queueName}' queue has reached " +
                $"its admission capacity of {capacity} commands.")
        {
            QueueName = queueName;
            Capacity = capacity;
        }
    }
}
