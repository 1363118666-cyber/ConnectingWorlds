using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelKnowledgeMatcher
{
    public static WorldKnowledgeBridgeEntry? FindBest(
        IEnumerable<WorldKnowledgeBridgeEntry>? entries,
        params string?[] locationNames)
    {
        string[] locations = (locationNames ?? Array.Empty<string?>())
            .Select(name => (name ?? "").Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (locations.Length == 0)
            return null;

        return (entries ?? Array.Empty<WorldKnowledgeBridgeEntry>())
            .Where(entry => IsLocationCandidate(entry)
                && entry!.Enabled
                && !string.IsNullOrWhiteSpace(entry.Id)
                && !string.IsNullOrWhiteSpace(entry.Content))
            .Select(entry => new
            {
                Entry = entry,
                Score = BestScore(entry!, locations),
                IsLocationSource = IsLocationSource(entry!)
            })
            .Where(candidate => candidate.Score > 0)
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.IsLocationSource)
            .ThenByDescending(candidate => candidate.Entry.Priority)
            .ThenBy(candidate => candidate.Entry.Title, StringComparer.OrdinalIgnoreCase)
            .Select(candidate => candidate.Entry)
            .FirstOrDefault();
    }

    public static bool IsLocationCandidate(WorldKnowledgeBridgeEntry? entry)
    {
        if (entry is null)
            return false;
        string source = (entry.SourcePresetId ?? "").Trim();
        return source.Length == 0
            || string.Equals(source, WorldKnowledgeBridgeSources.LocationChannel, StringComparison.OrdinalIgnoreCase)
            || string.Equals(source, WorldKnowledgeBridgeSources.WorldMap, StringComparison.OrdinalIgnoreCase);
    }

    private static int BestScore(WorldKnowledgeBridgeEntry entry, IReadOnlyList<string> locations)
    {
        int best = 0;
        foreach (string location in locations)
            best = Math.Max(best, Score(entry, location));
        return best;
    }

    private static int Score(WorldKnowledgeBridgeEntry entry, string location)
    {
        if (entry.Keywords.Any(keyword => string.Equals(keyword, location, StringComparison.OrdinalIgnoreCase)))
            return 1000;
        if (string.Equals(entry.Title, location, StringComparison.OrdinalIgnoreCase))
            return 900;
        if (ContainsTerm(entry.Title, location))
            return 700;
        if (entry.Keywords.Any(keyword => ContainsTerm(keyword, location)))
            return 600;
        return 0;
    }

    private static bool IsLocationSource(WorldKnowledgeBridgeEntry entry) =>
        string.Equals(entry.SourcePresetId, WorldKnowledgeBridgeSources.LocationChannel, StringComparison.OrdinalIgnoreCase)
        || string.Equals(entry.SourcePresetId, WorldKnowledgeBridgeSources.WorldMap, StringComparison.OrdinalIgnoreCase);

    public static bool ContainsTerm(string? text, string value)
    {
        string haystack = (text ?? "").Trim();
        string needle = (value ?? "").Trim();
        if (haystack.Length == 0 || needle.Length == 0)
            return false;

        if (haystack.Contains(needle, StringComparison.OrdinalIgnoreCase)
            && needle.Any(IsCjkCharacter))
        {
            return true;
        }

        int index = 0;
        while ((index = haystack.IndexOf(needle, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            int end = index + needle.Length;
            bool startsAtWordBoundary = index == 0 || !char.IsLetterOrDigit(haystack[index - 1]);
            bool endsAtWordBoundary = end >= haystack.Length || !char.IsLetterOrDigit(haystack[end]);
            if (startsAtWordBoundary && endsAtWordBoundary)
                return true;

            index += Math.Max(1, needle.Length);
        }

        return false;
    }

    private static bool IsCjkCharacter(char value) =>
        value is >= '\u3400' and <= '\u4DBF'
        or >= '\u4E00' and <= '\u9FFF'
        or >= '\uF900' and <= '\uFAFF';
}