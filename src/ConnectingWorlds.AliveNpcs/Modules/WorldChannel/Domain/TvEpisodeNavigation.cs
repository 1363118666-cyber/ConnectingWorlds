using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvEpisodeNavigation
{
    public static IReadOnlyList<TvEpisode> SortNewestFirst(IEnumerable<TvEpisode> episodes)
    {
        return episodes
            .OrderByDescending(episode => episode.Year)
            .ThenByDescending(episode => SeasonOrder(episode.Season))
            .ThenByDescending(episode => episode.Day)
            .ThenByDescending(episode => episode.Id, StringComparer.Ordinal)
            .ToList();
    }

    public static TvEpisode? ResolveDisplayed(
        IReadOnlyList<TvEpisode> episodes,
        string? selectedId,
        TvEpisode? fallback)
    {
        if (!string.IsNullOrWhiteSpace(selectedId))
        {
            TvEpisode? selected = episodes.FirstOrDefault(episode =>
                string.Equals(episode.Id, selectedId, StringComparison.Ordinal));
            if (selected is not null)
                return selected;
        }

        return fallback;
    }
    public static TvEpisode? FindOlder(IReadOnlyList<TvEpisode> newestFirst, string currentId)
    {
        int index = FindIndex(newestFirst, currentId);
        return index >= 0 && index + 1 < newestFirst.Count
            ? newestFirst[index + 1]
            : null;
    }

    public static TvEpisode? FindNewer(IReadOnlyList<TvEpisode> newestFirst, string currentId)
    {
        int index = FindIndex(newestFirst, currentId);
        return index > 0
            ? newestFirst[index - 1]
            : null;
    }

    private static int FindIndex(IReadOnlyList<TvEpisode> episodes, string id)
    {
        for (int i = 0; i < episodes.Count; i++)
        {
            if (string.Equals(episodes[i].Id, id, StringComparison.Ordinal))
                return i;
        }

        return -1;
    }

    private static int SeasonOrder(string season)
    {
        return (season ?? "").ToLowerInvariant() switch
        {
            "spring" => 0,
            "summer" => 1,
            "fall" => 2,
            "winter" => 3,
            _ => 0
        };
    }
}