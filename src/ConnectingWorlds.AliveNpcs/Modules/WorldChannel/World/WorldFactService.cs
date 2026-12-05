using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using StardewModdingAPI;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>
/// Stores structured facts about the outside world. TV episodes add facts here;
/// later modules (NPC gossip, prices, almanac) read from this same ledger.
/// </summary>
internal sealed class WorldFactService
{    private const int MaxFacts = 500;

    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;
    private readonly WorldChannelText Text;
    private WorldFactSaveData State = new();

    /// <summary>Raised after the ledger changes. Used to refresh the cached prompt block.</summary>
    public event Action? Changed;

    public WorldFactService(IModHelper helper, IMonitor monitor, WorldChannelText text)
    {
        this.Helper = helper;
        this.Monitor = monitor;
        this.Text = text;
    }

    public void Load()
    {
        try
        {
            this.State = this.Helper.Data.ReadSaveData<WorldFactSaveData>(WorldChannelSaveKeys.Facts) ?? new WorldFactSaveData();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not read world fact ledger: {ex.Message}", LogLevel.Error);
            this.State = new WorldFactSaveData();
        }

        this.State.Normalize();
        this.Changed?.Invoke();
    }

    public void Save()
    {
        try
        {
            this.State.Normalize();
            this.Helper.Data.WriteSaveData(WorldChannelSaveKeys.Facts, this.State);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not save world fact ledger: {ex.Message}", LogLevel.Error);
        }
    }

    public void Reset()
    {
        this.State = new WorldFactSaveData();
        this.Changed?.Invoke();
    }

    /// <summary>Most recent facts first.</summary>
    public IReadOnlyList<WorldFact> GetRecent(int count)
    {
        return this.GetRecent(count, _ => true);
    }

    /// <summary>Most recent facts that are safe for public NPC context.</summary>
    public IReadOnlyList<WorldFact> GetPublicRecent(int count)
    {
        return this.GetRecent(count, WorldFactVisibilityPolicy.IsPublic);
    }

    private IReadOnlyList<WorldFact> GetRecent(int count, Func<WorldFact, bool> predicate)
    {
        if (count <= 0)
            return Array.Empty<WorldFact>();

        return this.State.Facts
            .Where(predicate)
            .OrderBy(fact => fact.Year)
            .ThenBy(fact => SeasonOrder(fact.Season))
            .ThenBy(fact => fact.Day)
            .ThenBy(fact => fact.Id, StringComparer.Ordinal)
            .TakeLast(count)
            .Reverse()
            .ToList();
    }
    public bool Contains(string id)
    {
        return this.State.Facts.Any(fact => string.Equals(fact.Id, id, StringComparison.Ordinal));
    }

    public void Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return;

        int removed = this.State.Facts.RemoveAll(fact => string.Equals(fact.Id, id, StringComparison.Ordinal));
        if (removed == 0)
            return;

        this.Save();
        this.Changed?.Invoke();
        this.Monitor.Log($"World fact removed: {id}.", LogLevel.Info);
    }
    public WorldFact AddFromEpisode(TvEpisode episode)
    {
        string summary = BuildSummary(episode.Body);
        string title = WorldFactText.BuildTitle(episode.Title, episode.LocationName, this.Text);

        var fact = new WorldFact
        {
            Id = $"tv:{episode.Id}",
            Visibility = episode.Visibility,
            SourceType = "tv",
            SourceId = episode.Id,
            LocationId = episode.LocationId,
            LocationName = episode.LocationName,
            Year = episode.Year,
            Season = episode.Season,
            Day = episode.Day,
            Title = title,
            Headline = episode.Headline,
            Summary = summary,
            AngleId = episode.AngleId,
            Importance = episode.Importance,
            Tags = BuildTags(episode),
            ParentFactId = episode.ParentFactId,
            ChainId = episode.ChainId,
            ChainDepth = episode.ChainDepth,
            LinkType = episode.LinkType,
            Effect = episode.Effect,
            SpotlightNpcName = episode.SpotlightNpcName,
            SpotlightInterestTags = new List<string>(episode.SpotlightInterestTags),
            EconomicImpact = episode.EconomicImpact
        };

        this.AddOrUpdate(fact);
        return fact;
    }

    public bool HasChild(string parentFactId)
    {
        if (string.IsNullOrWhiteSpace(parentFactId))
            return false;

        return this.State.Facts.Any(fact => string.Equals(fact.ParentFactId, parentFactId, StringComparison.Ordinal));
    }

    private static List<string> BuildTags(TvEpisode episode)
    {
        List<string> tags = new() { "tv", "news", episode.LocationId };
        foreach (string tag in episode.AngleTags
            .Concat(episode.Effect?.CauseTags ?? new List<string>())
            .Concat(episode.Effect?.InterestTags ?? new List<string>()))
        {
            if (!tags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                tags.Add(tag);
        }

        if (!string.IsNullOrWhiteSpace(episode.Effect?.CategoryGroupId)
            && !tags.Contains(episode.Effect.CategoryGroupId, StringComparer.OrdinalIgnoreCase))
        {
            tags.Add(episode.Effect.CategoryGroupId);
        }

        return tags;
    }
    public void AddOrUpdate(WorldFact fact)
    {
        fact.Normalize();
        if (string.IsNullOrWhiteSpace(fact.Id))
            return;

        this.State.Facts.RemoveAll(existing => string.Equals(existing.Id, fact.Id, StringComparison.Ordinal));
        this.State.Facts.Add(fact);

        this.State.Facts = this.State.Facts
            .OrderBy(item => item.Year)
            .ThenBy(item => SeasonOrder(item.Season))
            .ThenBy(item => item.Day)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .TakeLast(MaxFacts)
            .ToList();

        this.Save();
        this.Changed?.Invoke();
        this.Monitor.Log($"World fact stored: {fact.Id} ({fact.LocationName}).", LogLevel.Info);
    }

    private static string BuildSummary(string? body)
    {
        string text = (body ?? "")
            .Replace("\r\n", " ")
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ')
            .Trim();

        StringBuilder builder = new(text.Length);
        bool lastWasSpace = false;
        foreach (char ch in text)
        {
            bool isSpace = char.IsWhiteSpace(ch);
            if (isSpace && lastWasSpace)
                continue;

            builder.Append(isSpace ? ' ' : ch);
            lastWasSpace = isSpace;
        }

        string summary = builder.ToString().Trim();
        return summary.Length <= 180 ? summary : summary[..180].TrimEnd() + "…";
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