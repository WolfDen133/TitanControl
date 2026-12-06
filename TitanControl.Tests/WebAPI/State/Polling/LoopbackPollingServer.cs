using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace TitanControl.Tests.WebAPI.State.Polling;

// Minimal HTTP/1.1 fake desk, bound only to loopback on an OS-assigned port.
internal sealed class LoopbackPollingServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentBag<Task> _clients = new();
    private readonly Task _accept;
    internal ConcurrentQueue<(string Path, long Timestamp)> Requests { get; } = new();
    internal Func<string, CancellationToken, Task<(int Status, string Body)>> Respond { get; set; } =
        (path, _) => Task.FromResult((200, PlaybackJson(path)));
    internal int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    internal LoopbackPollingServer()
    {
        _listener.Start();
        _accept = AcceptAsync();
    }

    internal static string PlaybackJson(string path)
    {
        int.TryParse(path.Split('/').Last(), out int id);
        return JsonSerializer.Serialize(new { information = new { id, legend = "Test", cues = new[] { 1, 2 } } });
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                _clients.Add(ServeAsync(client));
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
        catch (SocketException) when (_stop.IsCancellationRequested) { }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var line = await reader.ReadLineAsync(_stop.Token);
                if (line is null) return;
                var parts = line.Split(' ');
                if (parts.Length < 2) return;
                while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_stop.Token))) { }
                var path = parts[1];
                Requests.Enqueue((path, Stopwatch.GetTimestamp()));
                var (status, body) = await Respond(path, _stop.Token);
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                var header = Encoding.ASCII.GetBytes($"HTTP/1.1 {status} {(status == 200 ? "OK" : "Service Unavailable")}\r\nContent-Type: application/json\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(header, _stop.Token);
                await stream.WriteAsync(bytes, _stop.Token);
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested) { }
            catch (IOException) { /* Client cancellation can close the connection. */ }
            catch (SocketException) { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        _listener.Stop();
        try
        {
            await _accept;
            await Task.WhenAll(_clients);
        }
        finally { _stop.Dispose(); }
    }
}
