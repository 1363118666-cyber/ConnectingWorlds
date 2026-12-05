using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Per-save World TV state.</summary>
internal sealed class TvSaveData
{
    public int SchemaVersion { get; set; } = 9;
    public TvProgram Program { get; set; } = new();
    public Dictionary<string, TvEpisode> Episodes { get; set; } = new();
    public List<string> SettledLotteryIds { get; set; } = new();
    public string? LatestEpisodeId { get; set; }

    public void Normalize()
    {
        this.Program ??= new TvProgram();

        this.Program.Normalize();
        this.SettledLotteryIds = (this.SettledLotteryIds ?? new List<string>())
            .Select(id => (id ?? "").Trim())
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (this.SchemaVersion < 9)
            this.SchemaVersion = 9;

        this.Episodes ??= new Dictionary<string, TvEpisode>();
        foreach (string key in this.Episodes.Keys.ToList())
        {
            TvEpisode? episode = this.Episodes[key];
            if (episode is null)
            {
                this.Episodes.Remove(key);
                continue;
            }

            episode.Normalize();
            if (string.IsNullOrWhiteSpace(episode.Id))
                episode.Id = key;
        }

        if (string.IsNullOrWhiteSpace(this.LatestEpisodeId) || !this.Episodes.ContainsKey(this.LatestEpisodeId))
        {
            this.LatestEpisodeId = this.Episodes
                .OrderBy(pair => pair.Value.Year)
                .ThenBy(pair => SeasonOrder(pair.Value.Season))
                .ThenBy(pair => pair.Value.Day)
                .Select(pair => pair.Key)
                .LastOrDefault();
        }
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