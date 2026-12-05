using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TvUnsavedCacheData
{
    public int SchemaVersion { get; set; } = 2;
    public Dictionary<string, TvEpisode> PendingBySave { get; set; } = new();

    public void Normalize()
    {
        this.PendingBySave ??= new Dictionary<string, TvEpisode>();

        foreach (string key in this.PendingBySave.Keys.ToList())
        {
            TvEpisode? episode = this.PendingBySave[key];
            if (episode is null)
            {
                this.PendingBySave.Remove(key);
                continue;
            }

            episode.Normalize();
            if (string.IsNullOrWhiteSpace(episode.Id))
                this.PendingBySave.Remove(key);
        }
    }
}

internal static class TvUnsavedEpisodeSelection
{
    public static TvEpisode? Select(TvUnsavedCacheData? cache, string saveKey, string expectedEpisodeId)
    {
        if (cache?.PendingBySave is null)
            return null;

        return cache.PendingBySave.TryGetValue(saveKey, out TvEpisode? episode)
            && string.Equals(episode?.Id, expectedEpisodeId, StringComparison.Ordinal)
                ? episode
                : null;
    }
}