using System.Collections.Immutable;
using TitanControl.WebAPI.Data.Model;
using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Polling;

internal sealed class HandleLocationIndex
{
    private readonly object _sync = new();

    private readonly Dictionary<
        TitanEndpoint,
        Dictionary<int, ImmutableArray<HandleLocation>>>
        _locations = new();

    internal void Replace(
        TitanEndpoint endpoint,
        IEnumerable<Handle> handles)
    {
        ArgumentNullException.ThrowIfNull(handles);

        var updated = handles
            .Where(handle =>
                handle.TitanId > 0 &&
                handle.Location is { IsValid: true })
            .GroupBy(handle => handle.TitanId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(handle => handle.Location!)
                    .Distinct()
                    .OrderBy(location => location.Group,
                        StringComparer.Ordinal)
                    .ThenBy(location => location.Page)
                    .ThenBy(location => location.Index)
                    .ToImmutableArray());

        lock (_sync)
        {
            _locations[endpoint] = updated;
        }
    }

    internal ImmutableArray<HandleLocation> GetLocations(
        int titanId,
        TitanEndpoint endpoint = TitanEndpoint.Normal)
    {
        lock (_sync)
        {
            if (_locations.TryGetValue(endpoint, out var index) &&
                index.TryGetValue(titanId, out var locations))
            {
                return locations;
            }

            return ImmutableArray<HandleLocation>.Empty;
        }
    }

    internal void Clear()
    {
        lock (_sync)
        {
            _locations.Clear();
        }
    }
}