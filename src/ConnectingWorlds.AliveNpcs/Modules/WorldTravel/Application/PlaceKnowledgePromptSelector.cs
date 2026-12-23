using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Safe, non-content diagnostic for one place-context lookup.</summary>
public sealed class PlaceDialogueDiagnostic
{
    public string Trigger { get; init; } = "";
    public string LocationUniqueName { get; init; } = "";
    public int PlayerTileX { get; init; }
    public int PlayerTileY { get; init; }
    public string[] ParticipantNpcNames { get; init; } = Array.Empty<string>();
    public int LocationBindingCount { get; init; }
    public string MatchedPlaceId { get; init; } = "";
    public string MatchedPlaceName { get; init; } = "";
    public int KnowledgeCatalogCount { get; init; }
    public int BoundKnowledgeCount { get; init; }
    public int IncludedKnowledgeCount { get; init; }
    public string Prompt { get; init; } = "";
    public int PromptChars => this.Prompt.Length;
}

public static class PlaceKnowledgePromptSelector
{
    public const int MaxEntries = 3;
    public const int MaxTotalContentChars = 6000;
    public const int MaxEntryChars = WorldKnowledgeBridgeEntry.DefaultMaxChars;
    public const int HostMaxChars = 8192;

    public static string Build(
        WorldPlaceSaveData? places,
        IEnumerable<WorldKnowledgeBridgeEntry>? knowledge,
        PlaceDialogueContext? context) =>
        Evaluate(places, knowledge, context).Prompt;

    public static PlaceDialogueDiagnostic Evaluate(
        WorldPlaceSaveData? places,
        IEnumerable<WorldKnowledgeBridgeEntry>? knowledge,
        PlaceDialogueContext? context)
    {
        string trigger = (context?.Trigger ?? "").Trim();
        string location = (context?.LocationUniqueName ?? "").Trim();
        string[] participantNames = (context?.ParticipantNpcNames ?? Array.Empty<string>())
            .Select(name => (name ?? "").Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        int tileX = context?.PlayerTileX ?? 0;
        int tileY = context?.PlayerTileY ?? 0;
        if (places is null || knowledge is null || context is null || !context.HasPlayerAnchor)
        {
            return new PlaceDialogueDiagnostic
            {
                Trigger = trigger,
                LocationUniqueName = location,
                PlayerTileX = tileX,
                PlayerTileY = tileY,
                ParticipantNpcNames = participantNames
            };
        }

        WorldKnowledgeBridgeEntry[] entries = knowledge
            .Where(entry => entry is not null)
            .ToArray();
        int locationBindingCount = places.Bindings.Count(binding =>
            string.Equals(binding.LocationUniqueName, location, StringComparison.OrdinalIgnoreCase));
        WorldPlaceBinding? binding = places.FindAt(location, tileX, tileY);
        if (binding is null)
        {
            return new PlaceDialogueDiagnostic
            {
                Trigger = trigger,
                LocationUniqueName = location,
                PlayerTileX = tileX,
                PlayerTileY = tileY,
                ParticipantNpcNames = participantNames,
                LocationBindingCount = locationBindingCount,
                KnowledgeCatalogCount = entries.Length
            };
        }

        var boundEntries = new List<WorldKnowledgeBridgeEntry>();
        foreach (string id in binding.KnowledgeEntryIds)
        {
            WorldKnowledgeBridgeEntry? entry = entries.FirstOrDefault(candidate =>
                candidate.Enabled
                && string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase)
                && MatchesParticipant(candidate, participantNames));
            if (entry is not null)
                boundEntries.Add(entry);
        }

        var lines = new List<string>();
        var seenKnowledge = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int remaining = MaxTotalContentChars;
        int entryCount = 0;
        string placeName = string.IsNullOrWhiteSpace(binding.DisplayName)
            ? binding.LocationUniqueName
            : binding.DisplayName;
        if (boundEntries.Count > 0)
        {
            lines.Add($"Place: \"{Clean(placeName)}\".");
            lines.Add("The following facts describe this place.");
        }
        foreach (WorldKnowledgeBridgeEntry entry in boundEntries)
        {
            if (!seenKnowledge.Add(entry.Id) || entryCount >= MaxEntries || remaining <= 0)
                continue;
            string content = Clean(entry.Content);
            if (content.Length == 0)
                continue;
            int allowed = Math.Min(Math.Min(entry.MaxChars, MaxEntryChars), remaining);
            if (content.Length > allowed)
                content = content.Substring(0, allowed).TrimEnd();
            if (content.Length == 0)
                continue;
            lines.Add($"- {content}");
            remaining -= content.Length;
            entryCount++;
        }

        string prompt = "";
        if (entryCount > 0)
        {
            var builder = new StringBuilder();
            builder.AppendLine("[PLACE RECORD]");
            foreach (string line in lines)
                builder.AppendLine(line);
            prompt = builder.ToString().TrimEnd();
        }

        return new PlaceDialogueDiagnostic
        {
            Trigger = trigger,
            LocationUniqueName = location,
            PlayerTileX = tileX,
            PlayerTileY = tileY,
            ParticipantNpcNames = participantNames,
            LocationBindingCount = locationBindingCount,
            MatchedPlaceId = binding.PlaceId,
            MatchedPlaceName = placeName,
            KnowledgeCatalogCount = entries.Length,
            BoundKnowledgeCount = boundEntries.Count,
            IncludedKnowledgeCount = entryCount,
            Prompt = prompt
        };
    }


    private static bool MatchesParticipant(WorldKnowledgeBridgeEntry entry, IReadOnlyList<string> npcNames)
    {
        if (entry.TargetNpcNames.Count == 0)
            return true;
        return entry.TargetNpcNames.Any(target =>
            npcNames.Any(name => string.Equals(name, target, StringComparison.OrdinalIgnoreCase)));
    }

    private static string Clean(string? text) => (text ?? "").Replace("\r", " ").Replace('\n', ' ').Trim();
}
