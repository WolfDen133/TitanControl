using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TitanControl.WebAPI.Transport
{
    public sealed class TitanTransportOptions
    {
        public TimeSpan CommandTimeout { get; init; }
            = TimeSpan.FromMilliseconds(500);

        public TimeSpan QueryTimeout { get; init; }
            = TimeSpan.FromSeconds(3);

        public TimeSpan ConnectionTimeout { get; init; }
            = TimeSpan.FromSeconds(2);

        public TimeSpan PooledConnectionIdleTimeout { get; init; }
            = TimeSpan.FromMinutes(5);

        public int MaxConnectionsPerServer { get; init; } = 2;

        public bool EnableInteractiveEndpoint
        {
            get;
            init;
        } = false;

        public bool UseTcpNoDelay
        {
            get;
            init;
        } = true;

        public bool UseProxy
        {
            get;
            init;
        } = false;

        public TimeSpan PooledConnectionLifetime
        {
            get;
            init;
        } = Timeout.InfiniteTimeSpan;

        public int InteractiveMaxConnectionsPerServer
        {
            get;
            init;
        } = 1;
    }
}
