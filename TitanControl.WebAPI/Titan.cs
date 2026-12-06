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
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TitanControl.Logging;
using TitanControl.WebAPI.Connection;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Dispatching;
using TitanControl.WebAPI.Dispatching.Scheduling;
using TitanControl.WebAPI.Queue;
using TitanControl.WebAPI.State;
using TitanControl.WebAPI.State.Polling;
using TitanControl.WebAPI.Transport;
using static System.Net.WebRequestMethods;

namespace TitanControl.WebAPI
{
    public class Titan : IDisposable, IAsyncDisposable
    {
        public const int NormalPort = 4430;
        public const int InteractivePort = 4431;

        private readonly HttpClient _http;
        private readonly HttpClient? _interactiveHttp;
        private readonly SocketsHttpHandler _httpHandler;
        private readonly TitanHttpTransport _transport;
        private readonly TitanCommandDispatcher _dispatcher;

        private int _disposed;

        private TitanConnectionResult _lastConnectionResult =
            new(TitanConnectionStatus.Unknown,
                DateTimeOffset.MinValue,
                TimeSpan.Zero);

        public TitanDiagnostics Diagnostics { get; } = new();
        public IPAddress LocalInterface { get; }
        public TitanTransportOptions TransportOptions { get; }
        public TitanDispatcherOptions DispatcherOptions { get; }
        public TitanStateOptions StateOptions { get; }
        public TitanPollingService Polling { get; }

        public TitanStateCache State { get; }


        public IPAddress Address => 
            IPAddress.Parse(_http.BaseAddress?.Host ?? "0.0.0.0");

        public int Port =>
            _http.BaseAddress!.Port;

        public int? PortInteractive =>
            _interactiveHttp?.BaseAddress?.Port;

        public bool InteractiveConfigured =>
            _transport.InteractiveConfigured;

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

        public TitanConnectionResult LastConnectionResult =>
            Volatile.Read(ref _lastConnectionResult);

        public Titan(IPAddress consoleAddress) : this(consoleAddress, NormalPort)
        {
        }

        public Titan(string consoleAddress) : this(IPAddress.Parse(consoleAddress), NormalPort)
        {

        }

        public Titan(
            IPAddress consoleAddress, 
            int port, 
            int interactivePort = -1,
            bool https = false, 
            IPAddress? localInterfaceAddress = null, 
            TitanTransportOptions? transportOptions = null,
            TitanDispatcherOptions? dispatcherOptions = null,
            TitanStateOptions? stateOptions = null)
        {
            ArgumentNullException.ThrowIfNull(consoleAddress);
            localInterfaceAddress ??= GetDefaultIPv4Address();

            if (consoleAddress.AddressFamily != localInterfaceAddress.AddressFamily)
            {
                throw new ArgumentException(
                    "The console address and local interface address " +
                    "must use the same address family.");
            }

            LocalInterface =
                localInterfaceAddress ??
                ResolveLocalInterface(consoleAddress, port);

            TransportOptions =
                transportOptions ?? new TitanTransportOptions();
            
            DispatcherOptions =
                dispatcherOptions ?? new TitanDispatcherOptions();

            StateOptions =
                stateOptions ?? new TitanStateOptions();

            State = new TitanStateCache(
                StateOptions);

            if (DispatcherOptions.EnableConcurrentBackgroundQueries &&
                TransportOptions.MaxConnectionsPerServer < 2)
            {
                throw new ArgumentException(
                    "Concurrent background execution requires " +
                    "at least two HTTP connections per server.");
            }

            string protocol = https ? "https" : "http";

            _httpHandler = CreateHandler(LocalInterface, TransportOptions);

            var timingHandler = new TimingHandler(Diagnostics)
            {
                InnerHandler = _httpHandler
            };

            _http = TitanHttpClientFactory.Create(
                consoleAddress,
                LocalInterface,
                port,
                https,
                TransportOptions,
                Diagnostics,
                TitanEndpoint.Normal);

            if (TransportOptions.EnableInteractiveEndpoint)
            {
                int resolvedPort = interactivePort == -1
                    ? InteractivePort
                    : interactivePort!;

                _interactiveHttp = TitanHttpClientFactory.Create(
                    consoleAddress,
                    LocalInterface,
                    resolvedPort,
                    https,
                    TransportOptions,
                    Diagnostics,
                    TitanEndpoint.Interactive);
            }

            _transport = new TitanHttpTransport(
                _http,
                TransportOptions,
                Diagnostics,
                _interactiveHttp);

            _dispatcher = new TitanCommandDispatcher(
                Diagnostics,
                DispatcherOptions);

            CueLists = new CueLists(_transport, _dispatcher);
            Dmx = new Dmx(_transport, _dispatcher);
            Fixtures = new Fixtures(_transport, _dispatcher);
            Groups = new Groups(_transport, _dispatcher);
            Handles = new Handles(_transport, _dispatcher, State);
            Macros = new Macros(_transport, _dispatcher);
            Masters = new Masters(_transport, _dispatcher);
            Menu = new Menu(_transport, _dispatcher);
            Palettes = new Palettes(_transport, _dispatcher);
            Playbacks = new Playbacks(_transport, _dispatcher, State);
            Programmer = new Programmer(_transport, _dispatcher);
            SelectIf = new SelectIf(_transport, _dispatcher);
            Selection = new Selection(_transport, _dispatcher);
            SetList = new SetList(_transport, _dispatcher);

            Polling = new TitanPollingService(
                this,
                StateOptions.Polling);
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
            Polling.Start();
        }

        public void Stop()
        {
            StopAsync().GetAwaiter().GetResult();
        }

        public async Task StopAsync()
        {
            try
            {
                await Polling.DisposeAsync()
                    .ConfigureAwait(false);
            }
            finally
            {
                await _dispatcher.StopAsync()
                    .ConfigureAwait(false);
            }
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

        public async Task<bool> IsConnected(CancellationToken cancellationToken = default)
        {
            var result = await CheckConnectionAsync(
                cancellationToken)
                .ConfigureAwait(false);

            return result.IsConnected;
        }

        public Task<TitanConnectionResult> CheckConnectionAsync(
            CancellationToken cancellationToken = default)
        {
            return _dispatcher.Enqueue<TitanConnectionResult>(async token =>
            {
                long started = Stopwatch.GetTimestamp();

                try
                {
                    ConnectedDevice = 
                        await _transport.GetJsonAsync<Device>(
                            "titan/get/2/Titan/DeviceInfo",
                            token,
                            timeout: TimeSpan.FromSeconds(2))
                        .ConfigureAwait(false);

                    return RecordConnectionResult(
                    TitanConnectionStatus.Connected,
                    started);
                }
                catch (Exception ex)
                    when (ex is HttpRequestException or
                          TitanRequestTimeoutException or
                          JsonException or
                          SocketException or
                          IOException)
                {
                    ConnectedDevice = null;

                    var status = ClassifyConnectionFailure(ex);

                    return RecordConnectionResult(
                        status,
                        started,
                        ex is TitanHttpResponseException response
                            ? response.ErrorDetail ?? response.Message
                            : ex.Message,
                        ex is HttpRequestException http &&
                            http.StatusCode.HasValue
                                ? (int)http.StatusCode.Value
                                : null);
                }

            }, priority: TaskPriority.Low,
               operationName: $"{nameof(Titan)}.{nameof(CheckConnectionAsync)}",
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
                _interactiveHttp?.Dispose();
                _http.Dispose();
            }

            GC.SuppressFinalize(this);
        }

        private TitanConnectionResult RecordConnectionResult(
            TitanConnectionStatus status,
            long started,
            string? message = null,
            int? httpStatusCode = null)
        {
            var result = new TitanConnectionResult(
                status,
                DateTimeOffset.UtcNow,
                Stopwatch.GetElapsedTime(started),
                message,
                httpStatusCode);

            if (!result.IsConnected)
            {
                State.InvalidateAll();
            }

            Volatile.Write(
                ref _lastConnectionResult,
                result);

            return result;
        }

        public Task<bool> IsEndpointAvailableAsync(
            TitanEndpoint endpoint,
            CancellationToken cancellationToken = default)
        {
            if (endpoint == TitanEndpoint.Interactive &&
                !_transport.InteractiveConfigured)
            {
                return Task.FromResult(false);
            }

            return _dispatcher.Enqueue(
                async token =>
                {
                    try
                    {
                        await _transport
                            .ExecuteCommandAsync(
                                "titan/get/System/SoftwareVersion",
                                token,
                                timeout: TimeSpan.FromSeconds(2),
                                endpoint: endpoint)
                            .ConfigureAwait(false);

                        return true;
                    }
                    catch (HttpRequestException)
                    {
                        return false;
                    }
                    catch (TitanRequestTimeoutException)
                    {
                        return false;
                    }
                },
                priority: TaskPriority.Low,
                operationName: $"{nameof(Titan)}.Probe.{endpoint}",
                category: nameof(Titan),
                cancellationToken: cancellationToken,
                lane: endpoint == TitanEndpoint.Normal
                    ? CommandLane.Background
                    : CommandLane.Stateful,
                schedule: new CommandScheduleOptions
                {
                    Boundary = endpoint == TitanEndpoint.Normal
                        ? OrderingBoundary.None
                        : OrderingBoundary.Global
                });
        }

        private static TitanConnectionStatus ClassifyConnectionFailure(Exception exception)
        {
            if (exception is TitanRequestTimeoutException)
            {
                return TitanConnectionStatus.TimedOut;
            }

            if (exception is TitanHttpResponseException response)
            {
                if (response.StatusCode ==
                        HttpStatusCode.InternalServerError &&
                    string.Equals(
                        response.ErrorTitle?.Trim(),
                        "Titan is unavailable.",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return TitanConnectionStatus.EngineUnavailable;
                }

                return TitanConnectionStatus.HttpError;
            }

            if (exception is JsonException)
            {
                return TitanConnectionStatus.InvalidResponse;
            }

            if (exception is HttpRequestException http &&
                http.StatusCode.HasValue)
            {
                return TitanConnectionStatus.HttpError;
            }

            for (Exception? current = exception;
                 current is not null;
                 current = current.InnerException)
            {
                if (current is not SocketException socket)
                    continue;

                return socket.SocketErrorCode switch
                {
                    SocketError.ConnectionRefused =>
                        TitanConnectionStatus.ConnectionRefused,

                    SocketError.NetworkUnreachable or
                    SocketError.HostUnreachable or
                    SocketError.NetworkDown =>
                        TitanConnectionStatus.NetworkUnreachable,

                    SocketError.TimedOut =>
                        TitanConnectionStatus.TimedOut,

                    _ => TitanConnectionStatus.TransportError
                };
            }

            return TitanConnectionStatus.TransportError;
        }

        public static IPAddress GetDefaultIPv4Address()
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);

            socket.Connect("8.8.8.8", 53);

            return ((IPEndPoint)socket.LocalEndPoint!).Address;
        }

        private static IPAddress ResolveLocalInterface(
            IPAddress consoleAddress,
            int port)
        {
            using var socket = new Socket(
                consoleAddress.AddressFamily,
                SocketType.Dgram,
                ProtocolType.Udp);

            socket.Connect(
                new IPEndPoint(consoleAddress, port));

            return ((IPEndPoint)socket.LocalEndPoint!)
                .Address;
        }
    }
}
