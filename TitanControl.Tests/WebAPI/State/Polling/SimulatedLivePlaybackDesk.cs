using System.Collections.Concurrent;
using System.Text.Json;

namespace TitanControl.Tests.WebAPI.State.Polling;

internal sealed class SimulatedLivePlaybackDesk : IAsyncDisposable
{
    private sealed record Playback(
        int TitanId,
        string Group,
        int Page,
        int Index,
        float Level);

    private readonly ConcurrentDictionary<int, Playback>
        _playbacks = new();

    private readonly LoopbackPollingServer _server;

    private int _failNextVerboseRequest;

    internal SimulatedLivePlaybackDesk()
    {
        _server = new LoopbackPollingServer
        {
            Respond = RespondAsync
        };
    }

    internal int Port => _server.Port;

    internal ConcurrentQueue<(string Path, long Timestamp)>
        Requests => _server.Requests;

    internal TimeSpan ResponseDelay { get; set; }
        = TimeSpan.Zero;

    internal void AddPlayback(
        int titanId,
        int page = 0,
        int index = 0,
        float level = 0.5f,
        string group = "RollerA")
    {
        _playbacks[titanId] = new Playback(
            titanId,
            group,
            page,
            index,
            level);
    }

    internal void SetLevel(int titanId, float level)
    {
        _playbacks.AddOrUpdate(
            titanId,
            _ => throw new KeyNotFoundException(),
            (_, playback) => playback with
            {
                Level = level
            });
    }

    internal void MovePlayback(
        int titanId,
        int page,
        int index = 0)
    {
        _playbacks.AddOrUpdate(
            titanId,
            _ => throw new KeyNotFoundException(),
            (_, playback) => playback with
            {
                Page = page,
                Index = index
            });
    }

    internal void RemovePlayback(int titanId)
    {
        _playbacks.TryRemove(titanId, out _);
    }

    internal void FailNextVerboseRequest()
    {
        Interlocked.Exchange(
            ref _failNextVerboseRequest, 1);
    }

    internal int DiscoveryRequestCount =>
        Requests.Count(request =>
            request.Path == "/titan/handles");

    internal int VerboseRequestCount =>
        Requests.Count(request =>
            request.Path.StartsWith("/titan/handles/") &&
            request.Path.Contains("verbose=true"));

    private async Task<(int Status, string Body)> RespondAsync(
        string path,
        CancellationToken cancellationToken)
    {
        if (path.StartsWith("/titan/script/"))
            return (200, "{}");

        if (ResponseDelay > TimeSpan.Zero)
        {
            await Task.Delay(
                ResponseDelay,
                cancellationToken);
        }

        bool verbose = path.Contains("verbose=true");

        if (verbose &&
            Interlocked.Exchange(
                ref _failNextVerboseRequest, 0) == 1)
        {
            return (503, "{}");
        }

        string[] segments = path
            .Split('?')[0]
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length < 2 ||
            segments[0] != "titan" ||
            segments[1] != "handles")
        {
            return (404, "{}");
        }

        IEnumerable<Playback> playbacks =
            _playbacks.Values.ToArray();

        if (segments.Length >= 3)
        {
            string group =
                Uri.UnescapeDataString(segments[2]);

            playbacks = playbacks.Where(
                playback => playback.Group == group);
        }

        if (segments.Length >= 4 &&
            int.TryParse(segments[3], out int page))
        {
            playbacks = playbacks.Where(
                playback => playback.Page == page);
        }

        var handles = playbacks
            .OrderBy(playback => playback.TitanId)
            .Select(playback => new
            {
                titanId = playback.TitanId,

                type = "cueHandle",

                userNumber =
                    playback.TitanId.ToString(),

                legend =
                    $"Playback {playback.TitanId}",

                active = playback.Level > 0,

                selected = false,

                properties =
                    new Dictionary<string, string>(),

                handleLocation = new
                {
                    group = playback.Group,
                    page = playback.Page,
                    index = playback.Index
                },

                information = verbose
                    ? new object[]
                    {
                        new
                        {
                            Id = playback.TitanId,
                            Priority = 50,
                            Cues = new[] { 10001 }
                        },
                        new
                        {
                            Id = playback.TitanId,

                            Level = playback.Level,

                            State =
                                playback.Level > 0 ? 1 : 0,

                            LiveCue =
                                playback.Level > 0
                                    ? 10001
                                    : -1,

                            NextCue = -1,

                            CueProgress = 1f,
                            EffectRateMultiplier = 1f,
                            ManualCrossfadeLevel = 0f,

                            FadeDuration = "00:00:00",
                            FadePosition = "00:00:00",

                            Stream = 0,

                            ActiveCues =
                                playback.Level > 0
                                    ? new[] { 10001 }
                                    : Array.Empty<int>()
                        }
                    }
                    : null
            });

        return (200, JsonSerializer.Serialize(handles));
    }

    public ValueTask DisposeAsync()
        => _server.DisposeAsync();
}