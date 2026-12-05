using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public enum WorldMapKnowledgeStatus { Unavailable = 0, NotLinked = 1, Linked = 2, Missing = 3 }

public sealed class WorldMapKnowledgeSnapshot
{
    public WorldMapKnowledgeStatus Status { get; init; }
    public string Title { get; init; } = "";
    public bool SuggestedEntryExists { get; init; }
    public bool CanRestorePresetLink { get; init; }
    public string PresetKnowledgeId { get; init; } = "";
}

public sealed class WorldMapKnowledgeSaveOutcome
{
    public WorldKnowledgeBridgeSaveStatus Status { get; init; }
    public string KnowledgeId { get; init; } = "";
    public WorldKnowledgeBridgeEntry? Entry { get; init; }
}

public sealed class WorldMapKnowledgeService
{
    private readonly IWorldKnowledgeEntryBridge bridge;

    public WorldMapKnowledgeService(IWorldKnowledgeEntryBridge bridge)
    {
        this.bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
    }

    public bool IsAvailable => this.bridge.IsAvailable;

    public WorldMapKnowledgeStatus GetStatus(WorldMapPlace? place) => this.GetSnapshot(place).Status;

    public WorldMapKnowledgeSnapshot GetSnapshot(WorldMapPlace? place)
    {
        if (place is null || !this.bridge.IsAvailable)
            return new WorldMapKnowledgeSnapshot { Status = WorldMapKnowledgeStatus.Unavailable };

        if (WorldMapBuiltinCatalog.TryFind(place.PlaceId, out WorldMapBuiltinPlace builtin))
        {
            WorldKnowledgeBridgeEntry? presetEntry = this.bridge.GetEntry(builtin.KnowledgeId);
            bool linkedToPreset = string.Equals(
                (place.KnowledgeId ?? "").Trim(),
                builtin.KnowledgeId,
                StringComparison.Ordinal);
            if (linkedToPreset)
            {
                return presetEntry is null
                    ? new WorldMapKnowledgeSnapshot
                    {
                        Status = WorldMapKnowledgeStatus.Missing,
                        PresetKnowledgeId = builtin.KnowledgeId
                    }
                    : new WorldMapKnowledgeSnapshot
                    {
                        Status = WorldMapKnowledgeStatus.Linked,
                        Title = presetEntry.Title ?? "",
                        PresetKnowledgeId = builtin.KnowledgeId
                    };
            }

            if (presetEntry is null)
            {
                return new WorldMapKnowledgeSnapshot
                {
                    Status = WorldMapKnowledgeStatus.Missing,
                    PresetKnowledgeId = builtin.KnowledgeId
                };
            }

            return new WorldMapKnowledgeSnapshot
            {
                Status = WorldMapKnowledgeStatus.NotLinked,
                Title = presetEntry.Title ?? "",
                SuggestedEntryExists = true,
                CanRestorePresetLink = true,
                PresetKnowledgeId = builtin.KnowledgeId
            };
        }

        if (string.IsNullOrWhiteSpace(place.KnowledgeId))
        {
            WorldKnowledgeBridgeEntry? suggested = this.bridge.GetEntry(SuggestedKnowledgeId(place));
            return new WorldMapKnowledgeSnapshot
            {
                Status = WorldMapKnowledgeStatus.NotLinked,
                SuggestedEntryExists = suggested is not null,
                Title = suggested?.Title ?? ""
            };
        }

        WorldKnowledgeBridgeEntry? entry = this.bridge.GetEntry(place.KnowledgeId);
        return entry is null
            ? new WorldMapKnowledgeSnapshot { Status = WorldMapKnowledgeStatus.Missing }
            : new WorldMapKnowledgeSnapshot { Status = WorldMapKnowledgeStatus.Linked, Title = entry.Title ?? "" };
    }

    public bool Unlink(WorldMapPlace place, Func<bool> saveMap)
    {
        if (place is null) throw new ArgumentNullException(nameof(place));
        string previous = place.KnowledgeId ?? "";
        place.KnowledgeId = "";
        if (saveMap?.Invoke() == true)
            return true;

        place.KnowledgeId = previous;
        return false;
    }

    public bool RestorePresetLink(WorldMapPlace place, Func<bool> saveMap)
    {
        if (place is null) throw new ArgumentNullException(nameof(place));
        if (!this.bridge.IsAvailable
            || !WorldMapBuiltinCatalog.TryFind(place.PlaceId, out WorldMapBuiltinPlace builtin)
            || saveMap is null)
        {
            return false;
        }

        string previous = place.KnowledgeId ?? "";
        place.KnowledgeId = builtin.KnowledgeId;
        if (saveMap())
            return true;

        place.KnowledgeId = previous;
        return false;
    }

    public WorldKnowledgeBridgeEntry? GetSuggestedEntry(WorldMapPlace place)
    {
        if (place is null || !this.bridge.IsAvailable)
            return null;
        return this.bridge.GetEntry(SuggestedKnowledgeId(place));
    }

    public WorldKnowledgeBridgeEntry? GetEntry(WorldMapPlace? place)
    {
        if (place is null || !this.bridge.IsAvailable || string.IsNullOrWhiteSpace(place.KnowledgeId))
            return null;
        return this.bridge.GetEntry(place.KnowledgeId);
    }

    public WorldKnowledgeBridgeEntry BuildNewEntry(WorldMapPlace place, string locale)
    {
        if (place is null) throw new ArgumentNullException(nameof(place));
        return new WorldKnowledgeBridgeEntry
        {
            Id = SuggestedKnowledgeId(place),
            Title = place.DisplayName,
            Content = "",
            Keywords = new List<string> { place.DisplayName },
            MatchMode = WorldKnowledgeBridgeMatchMode.Any,
            Enabled = true,
            SourcePresetId = WorldMapBuiltinCatalog.SourcePresetId,
            SourcePresetVersion = WorldMapBuiltinCatalog.SourcePresetVersion,
            SourceLocale = (locale ?? "").Trim()
        };
    }

    public WorldMapKnowledgeSaveOutcome Save(WorldMapPlace place, WorldKnowledgeBridgeEntry entry)
    {
        if (place is null) throw new ArgumentNullException(nameof(place));
        if (!this.bridge.IsAvailable)
        {
            return new WorldMapKnowledgeSaveOutcome
            {
                Status = WorldKnowledgeBridgeSaveStatus.Unavailable,
                KnowledgeId = place.KnowledgeId
            };
        }

        WorldKnowledgeBridgeEntry normalized = (entry ?? new WorldKnowledgeBridgeEntry()).Clone();
        normalized.Id = TargetKnowledgeId(place, normalized.Id);
        if (WorldMapBuiltinCatalog.TryFind(place.PlaceId, out WorldMapBuiltinPlace builtin))
        {
            WorldKnowledgeBridgeEntry? existing = this.bridge.GetEntry(builtin.KnowledgeId);
            if (existing is not null)
            {
                normalized.SourcePresetId = existing.SourcePresetId ?? "";
                normalized.SourcePresetVersion = existing.SourcePresetVersion;
                normalized.SourceLocale = existing.SourceLocale ?? "";
            }
        }
        else
        {
            normalized.SourcePresetId = WorldMapBuiltinCatalog.SourcePresetId;
            normalized.SourcePresetVersion = WorldMapBuiltinCatalog.SourcePresetVersion;
        }

        WorldKnowledgeBridgeSaveResult result = this.bridge.SaveEntry(normalized);
        if (result.Status == WorldKnowledgeBridgeSaveStatus.Saved)
            place.KnowledgeId = normalized.Id;

        return new WorldMapKnowledgeSaveOutcome
        {
            Status = result.Status,
            KnowledgeId = result.Status == WorldKnowledgeBridgeSaveStatus.Saved
                ? normalized.Id
                : place.KnowledgeId,
            Entry = result.Entry
        };
    }

    public static string SuggestedKnowledgeId(WorldMapPlace place)
    {
        if (place is null) throw new ArgumentNullException(nameof(place));
        return WorldMapBuiltinCatalog.TryFind(place.PlaceId, out WorldMapBuiltinPlace builtin)
            ? builtin.KnowledgeId
            : "world-map.location." + place.PlaceId;
    }

    private static string TargetKnowledgeId(WorldMapPlace place, string? requestedId)
    {
        if (WorldMapBuiltinCatalog.TryFind(place.PlaceId, out WorldMapBuiltinPlace builtin))
            return builtin.KnowledgeId;

        string existing = (place.KnowledgeId ?? "").Trim();
        if (existing.Length > 0)
            return existing;
        string requested = (requestedId ?? "").Trim();
        return requested.Length > 0 ? requested : SuggestedKnowledgeId(place);
    }
}