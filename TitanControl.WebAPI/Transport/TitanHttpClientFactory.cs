using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using TitanControl.WebAPI.Diagnostics;

namespace TitanControl.WebAPI.Transport
{
    internal static class TitanHttpClientFactory
    {
        internal static HttpClient Create(
            IPAddress consoleAddress,
            IPAddress localInterface,
            int port,
            bool https,
            TitanTransportOptions options,
            TitanDiagnostics diagnostics,
            TitanEndpoint endpoint)
        {
            var handler = CreateHandler(
                consoleAddress,
                localInterface,
                options,
                diagnostics,
                endpoint);

            var timingHandler = new TimingHandler(
                diagnostics,
                endpoint)
            {
                InnerHandler = handler
            };

            var address = new UriBuilder(
                https ? "https" : "http",
                consoleAddress.ToString(),
                port).Uri;

            return new HttpClient(timingHandler)
            {
                BaseAddress = address,

                Timeout = Timeout.InfiniteTimeSpan,

                DefaultRequestVersion =
                    HttpVersion.Version11,

                DefaultVersionPolicy =
                    HttpVersionPolicy.RequestVersionExact
            };
        }

        private static SocketsHttpHandler CreateHandler(
            IPAddress consoleAddress,
            IPAddress localInterface,
            TitanTransportOptions options,
            TitanDiagnostics diagnostics,
            TitanEndpoint endpoint)
        {
            return new SocketsHttpHandler
            {
                UseProxy = options.UseProxy,

                AllowAutoRedirect = false,

                ConnectTimeout = options.ConnectionTimeout,

                PooledConnectionIdleTimeout =
                    options.PooledConnectionIdleTimeout,

                PooledConnectionLifetime =
                    options.PooledConnectionLifetime,

                MaxConnectionsPerServer =
                    endpoint == TitanEndpoint.Interactive
                        ? options.InteractiveMaxConnectionsPerServer
                        : options.MaxConnectionsPerServer,

                ConnectCallback = async (context, token) =>
                {
                    var socket = new Socket(
                        consoleAddress.AddressFamily,
                        SocketType.Stream,
                        ProtocolType.Tcp);

                    try
                    {
                        socket.NoDelay = options.UseTcpNoDelay;

                        socket.Bind(
                            new IPEndPoint(localInterface, 0));

                        await socket.ConnectAsync(
                            context.DnsEndPoint,
                            token).ConfigureAwait(false);

                        diagnostics.RecordConnectionCreated(endpoint);

                        return new NetworkStream(
                            socket,
                            ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                }
            };
        }
    }
}
