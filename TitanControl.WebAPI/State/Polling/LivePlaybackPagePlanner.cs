using TitanControl.WebAPI.Transport;

namespace TitanControl.WebAPI.State.Polling;

internal static class LivePlaybackPagePlanner
{
    internal static HandlePageKey[] Build(
        IEnumerable<int> titanIds,
        HandleLocationIndex index,
        TitanEndpoint endpoint = TitanEndpoint.Normal)
    {
        ArgumentNullException.ThrowIfNull(titanIds);
        ArgumentNullException.ThrowIfNull(index);

        var remaining = titanIds
            .Where(id => id > 0)
            .ToHashSet();

        var candidates = new Dictionary<HandlePageKey, HashSet<int>>();

        foreach (int titanId in remaining)
        {
            var locations = index.GetLocations(titanId, endpoint);

            foreach (var location in locations)
            {
                var page = new HandlePageKey(
                    endpoint,
                    location.Group,
                    location.Page);

                if (!candidates.TryGetValue(page, out var ids))
                {
                    ids = new HashSet<int>();

                    candidates.Add(page, ids);
                }

                ids.Add(titanId);
            }
        }

        var selected = new List<HandlePageKey>();

        while (remaining.Count > 0)
        {
            var best = candidates
                .Select(pair => new
                {
                    Page = pair.Key,

                    Coverage = pair.Value.Count(
                        remaining.Contains)
                })
                .Where(item => item.Coverage > 0)
                .OrderByDescending(item => item.Coverage)
                .ThenBy(item => item.Page.Group,
                    StringComparer.Ordinal)
                .ThenBy(item => item.Page.Page)
                .FirstOrDefault();

            if (best is null)
                break;

            selected.Add(best.Page);

            remaining.ExceptWith(candidates[best.Page]);

            candidates.Remove(best.Page);
        }

        return selected.ToArray();
    }
}