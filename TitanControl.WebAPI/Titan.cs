using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.Transport;
using static System.Net.WebRequestMethods;

namespace TitanControl.WebAPI
{
    public class Titan : IDisposable, IAsyncDisposable
    {
        public const int NormalPort = 4430;
        public const int InteractivePort = 4431;

        private readonly HttpClient _http;
        private readonly SocketsHttpHandler _httpHandler;
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        private int _disposed;

        public TitanDiagnostics Diagnostics { get; } = new();
        public IPAddress LocalInterface { get; }
        public TitanTransportOptions TransportOptions { get; }
        public TitanDispatcherOptions DispatcherOptions { get; }

        public IPAddress Address => IPAddress.Parse(_http.BaseAddress?.Host ?? "0.0.0.0");
        public int Port => _http.BaseAddress?.Port ?? -1;
        public int PortInteractive => _http.BaseAddress?.Port ?? -1;
        public int PendingCommands =>
            _dispatcher.PendingCommands;

        public int PendingContinuousControls =>
            _dispatcher.PendingContinuousControls;

        public int PendingControlCommands =>
            _dispatcher.PendingControlCommands;

        public int PendingBackgroundCommands =>
            _dispatcher.PendingBackgroundCommands;

        public bool ConcurrentBackgroundEnabled =>
            _dispatcher.ConcurrentBackgroundEnabled;

        public Titan(IPAddress consoleAddress) : this(consoleAddress, NormalPort)
        {
        }

        public Titan(string consoleAddress) : this(IPAddress.Parse(consoleAddress), NormalPort)
        {

        }

        public Titan(
            IPAddress consoleAddress, 
            int port, 
            bool https = false, 
            IPAddress? localInterfaceAddress = null, 
            TitanTransportOptions? transportOptions = null,
            TitanDispatcherOptions? dispatcherOptions = null)
        {
            ArgumentNullException.ThrowIfNull(consoleAddress);
            localInterfaceAddress ??= GetDefaultIPv4Address();

            if (consoleAddress.AddressFamily != localInterfaceAddress.AddressFamily)
            {
                throw new ArgumentException(
                    "The console address and local interface address " +
                    "must use the same address family.");
            }

            LocalInterface = localInterfaceAddress;

            TransportOptions =
                transportOptions ?? new TitanTransportOptions();
            
            DispatcherOptions =
                dispatcherOptions ?? new TitanDispatcherOptions();

            if (DispatcherOptions.EnableConcurrentBackgroundQueries &&
                TransportOptions.MaxConnectionsPerServer < 2)
            {
                throw new ArgumentException(
                    "Concurrent background execution requires " +
                    "at least two HTTP connections per server.");
            }

            string protocol = https ? "https" : "http";

            _httpHandler = CreateHandler(localInterfaceAddress, TransportOptions);

            var timingHandler = new TimingHandler(Diagnostics)
            {
                InnerHandler = _httpHandler
            };

            _http = new HttpClient(timingHandler) 
            { 
                BaseAddress = new Uri($"{protocol}://{consoleAddress}:{port}"),
                Timeout = Timeout.InfiniteTimeSpan
            };

            _transport = new TitanHttpTransport(_http, TransportOptions, Diagnostics);
            _dispatcher = new TitanCommandDispatcher(
                Diagnostics,
                DispatcherOptions);

            CueLists = new CueLists(_transport, _dispatcher);
            // Dmx = new Dmx(_http, _queue);
            // Fixtures = new Fixtures(_http, _queue); 
            // Groups = new Groups(_http, _queue);
            Handles = new Handles(_transport, _dispatcher);
            // Macros = new Macros(_http, _queue);
            Masters = new Masters(_transport, _dispatcher);
            // Menu = new Menu(_http, _queue);
            // Palettes = new Palettes(_http, _queue);
            Playbacks = new Playbacks(_transport, _dispatcher);
            // Programmer = new Programmer(_http, _queue);
            // SelectIf = new SelectIf(_http, _queue);
            // Selection = new Selection(_http, _queue);
            // SetList = new SetList(_http, _queue);
        }

        private static SocketsHttpHandler CreateHandler(
            IPAddress localInterfaceAddress,
            TitanTransportOptions options)
        {
            return new SocketsHttpHandler
            {
                ConnectTimeout = options.ConnectionTimeout,
                MaxConnectionsPerServer = options.MaxConnectionsPerServer,
                PooledConnectionIdleTimeout = options.PooledConnectionIdleTimeout,

                ConnectCallback = async (
                    context,
                    cancellationToken) =>
                {
                    var socket = new Socket(
                        localInterfaceAddress.AddressFamily,
                        SocketType.Stream,
                        ProtocolType.Tcp)
                    {
                        NoDelay = true
                    };

                    try
                    {
                        // Port 0 means Windows chooses an available
                        // ephemeral source port.
                        socket.Bind(
                            new IPEndPoint(
                                localInterfaceAddress,
                                0));

                        await socket.ConnectAsync(
                            context.DnsEndPoint,
                            cancellationToken);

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

        public void Start()
        {
            _dispatcher.Start();
        }

        public void Stop()
        {
            _dispatcher.Stop();
        }

        public Task StopAsync()
        {
            return _dispatcher.StopAsync();
        }

        public Device? ConnectedDevice { get; set; }

        public CueLists CueLists { get; private set; }
        public Dmx Dmx { get; private set; }
        public Fixtures Fixtures { get; private set; }
        public Groups Groups { get; private set; }
        public Handles Handles { get; private set; }
        public Macros Macros { get; private set; }
        public Masters Masters { get; private set; }
        public Menu Menu { get; private set; }
        public Palettes Palettes { get; private set; }
        public Playbacks Playbacks { get; private set; }
        public Programmer Programmer { get; private set; }
        public SelectIf SelectIf { get; private set; }
        public Selection Selection { get; private set; }
        public SetList SetList { get; private set; }

        public Task<bool> IsConnected(CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue(async token =>
            {
                try
                {
                    ConnectedDevice =
                        await _transport.GetJsonAsync<Device>(
                            "titan/get/2/Titan/DeviceInfo",
                            token,
                            timeout: TimeSpan.FromSeconds(2))
                        .ConfigureAwait(false);

                    return ConnectedDevice is not null;
                }
                catch (HttpRequestException)
                {
                    ConnectedDevice = null;
                    return false;
                }
                catch (TitanRequestTimeoutException)
                {
                    ConnectedDevice = null;
                    return false;
                }

            }, priority: TaskPriority.Low,
               operationName: $"{nameof(Titan)}.{nameof(IsConnected)}",
               category: nameof(Titan),
               schedule: new() { Boundary = OrderingBoundary.None },
               cancellationToken: cancellationToken,
               lane: CommandLane.Background);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                _dispatcher.Dispose();
            }
            finally
            {
                _http.Dispose();
            }

            GC.SuppressFinalize(this);
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                await _dispatcher.DisposeAsync()
                    .ConfigureAwait(false);
            }
            finally
            {
                _http.Dispose();
            }

            GC.SuppressFinalize(this);
        }

        public static IPAddress GetDefaultIPv4Address()
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

            socket.Connect("8.8.8.8", 53);

            return ((IPEndPoint)socket.LocalEndPoint!).Address;
        }
    }
}
