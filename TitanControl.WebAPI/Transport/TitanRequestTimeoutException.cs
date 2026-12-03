using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanRequestTimeoutException : TimeoutException
    {
        public string RequestPath { get; }

        public TimeSpan RequestTimeout { get; }

        public TitanRequestTimeoutException(
            string requestPath,
            TimeSpan timeout,
            Exception innerException)
            : base(
                $"Titan request exceeded its timeout " +
                $"of {timeout.TotalMilliseconds:F0}ms: {requestPath}",
                innerException)
        {
            RequestPath = requestPath;
            RequestTimeout = timeout;
        }
    }
}
