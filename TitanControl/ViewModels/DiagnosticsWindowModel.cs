using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using TitanControl.WebAPI;
using TitanControl.WebAPI.Diagnostics;
using TitanControl.WebAPI.Transport;

namespace TitanControl.ViewModels;

public sealed class DiagnosticsWindowModel : INotifyPropertyChanged
{
    private readonly Func<Titan?> _getApi;
    private readonly Queue<Sample> _history = new();
    private Titan? _previous;
    internal readonly record struct Sample(DateTimeOffset At, double? Total, double? Http, double? Queue, double Control, double Background);
    internal Sample[] History => _history.ToArray();
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Status { get; private set; } = "No data";
    public string ControlPending { get; private set; } = "—";
    public string BackgroundPending { get; private set; } = "—";
    public string TotalP95 { get; private set; } = "—";
    public string HttpP95 { get; private set; } = "—";
    public string LatencySummary { get; private set; } = "No data";
    public string Counters { get; private set; } = "No data";

    public DiagnosticsWindowModel(Func<Titan?> getApi) => _getApi = getApi ?? throw new ArgumentNullException(nameof(getApi));

    private static string Ms(LatencySnapshot s) => s.SampleCount == 0 ? "—" : $"{s.P95Ms:F1} ms";
    private static double? P95(LatencySnapshot s) => s.SampleCount == 0 ? null : s.P95Ms;
    private static string Row(string name, LatencySnapshot s) => s.SampleCount == 0 ? $"{name}: no samples" : $"{name}: n={s.SampleCount} | avg {s.AverageMs:F1} | p50 {s.P50Ms:F1} | p95 {s.P95Ms:F1} | p99 {s.P99Ms:F1}";

    internal void Refresh()
    {
        try
        {
            var api = _getApi();
            if (!ReferenceEquals(api, _previous)) { _history.Clear(); _previous = api; }
            if (api is null)
            {
                Status = "No session API selected";
                ControlPending = BackgroundPending = TotalP95 = HttpP95 = "—";
                LatencySummary = Counters = "No data";
                return;
            }
            var d = api.Diagnostics;
            var total = d.GetTotalLatency(); var http = d.GetHttpLatency(); var queue = d.GetQueueLatency();
            var normal = d.GetHttpLatency(TitanEndpoint.Normal); var interactive = d.GetHttpLatency(TitanEndpoint.Interactive);
            var control = api.PendingControlCommands; var background = api.PendingBackgroundCommands;
            var requests = d.GetHttpMeasurements();
            Status = $"Session API present • sampled {DateTime.Now:HH:mm:ss} • no additional HTTP requests";
            ControlPending = control.ToString(); BackgroundPending = background.ToString();
            TotalP95 = Ms(total); HttpP95 = Ms(http);
            LatencySummary = string.Join("\n\n", Row("Queue", queue), Row("Execution", d.GetExecutionLatency()), Row("Total", total), Row("HTTP normal", normal), Row("HTTP interactive", interactive));
            Counters = $"Pending continuous: {api.PendingContinuousControls}\nSuperseded: {d.SupersededCommands}\nContinuous submitted: {d.ContinuousUpdatesSubmitted}\nRejected: {d.RejectedCommands}\nRate-limit waits: {d.RateLimitWaits}\nRate-limit bypasses: {d.RateLimitBypasses}\nTCP normal: {d.NormalConnectionsCreated}\nTCP interactive: {d.InteractiveConnectionsCreated}\nHTTP errors (recent): {requests.Count(r => r.StatusCode is >= 400)}\nNo HTTP response (recent): {requests.Count(r => !r.ResponseReceived)}\nCached handles: {api.State.CachedHandleCount}\nCached playbacks: {api.State.CachedPlaybackCount}";
            var now = DateTimeOffset.UtcNow;
            _history.Enqueue(new(now, P95(total), P95(http), P95(queue), control, background));
            while (_history.Count > 0 && (_history.Count > 61 || now - _history.Peek().At > TimeSpan.FromSeconds(60))) _history.Dequeue();
        }
        catch (Exception ex) { Status = $"Diagnostics read failed: {ex.Message}"; }
        finally { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty)); }
    }

}
