using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Maps the shared knowledge bridge onto the World Knowledge save library.</summary>
internal sealed class WorldKnowledgeCommerceBridge : IWorldKnowledgeEntryBridge, IWorldKnowledgeEntryCatalog
{
    private readonly Func<bool> isAvailable;
    private readonly Func<IReadOnlyList<WorldKnowledgeEntry>> snapshot;
    private readonly Func<IEnumerable<WorldKnowledgeEntry>, bool> replaceAndSave;
    private readonly Func<string, string, WorldKnowledgeSelection> preview;

    public WorldKnowledgeCommerceBridge(
        Func<bool> isAvailable,
        Func<IReadOnlyList<WorldKnowledgeEntry>> snapshot,
        Func<IEnumerable<WorldKnowledgeEntry>, bool> replaceAndSave,
        Func<string, string, WorldKnowledgeSelection> preview)
    {
        this.isAvailable = isAvailable;
        this.snapshot = snapshot;
        this.replaceAndSave = replaceAndSave;
        this.preview = preview;
    }

    public bool IsAvailable
    {
        get
        {
            try
            {
                return this.isAvailable();
            }
            catch
            {
                return false;
            }
        }
    }

    public IReadOnlyList<WorldKnowledgeBridgeEntry> GetEntries()
    {
        if (!this.IsAvailable)
            return Array.Empty<WorldKnowledgeBridgeEntry>();

        try
        {
            return this.snapshot()
                .Where(entry => entry.Enabled)
                .Select(ToBridge)
                .ToArray();
        }
        catch
        {
            return Array.Empty<WorldKnowledgeBridgeEntry>();
        }
    }

    public WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId)
    {
        string id = (knowledgeId ?? "").Trim();
        if (!this.IsAvailable || id.Length == 0)
            return null;

        try
        {
            WorldKnowledgeEntry? entry = this.snapshot()
                .FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.OrdinalIgnoreCase));
            return entry is null ? null : ToBridge(entry);
        }
        catch
        {
            return null;
        }
    }

    public WorldKnowledgeBridgeSaveResult SaveEntry(WorldKnowledgeBridgeEntry entry)
    {
        if (!this.IsAvailable)
            return new WorldKnowledgeBridgeSaveResult { Status = WorldKnowledgeBridgeSaveStatus.Unavailable };

        WorldKnowledgeBridgeEntry normalized = (entry ?? new WorldKnowledgeBridgeEntry()).Clone();
        normalized.Normalize();
        // This bridge is the commerce-owned write path. The source is an
        // ownership fact, not player-editable content, so never accept a
        // caller accidentally dropping or replacing it.
        normalized.SourcePresetId = WorldKnowledgeBridgeSources.Commerce;
        if (normalized.Id.Length == 0 || normalized.Content.Length == 0 || normalized.Keywords.Count == 0)
            return new WorldKnowledgeBridgeSaveResult { Status = WorldKnowledgeBridgeSaveStatus.Invalid };

        IReadOnlyList<WorldKnowledgeEntry> before = Array.Empty<WorldKnowledgeEntry>();
        try
        {
            before = this.snapshot().Select(existing => existing.Clone()).ToList();
            List<WorldKnowledgeEntry> updated = before
                .Where(existing => !string.Equals(existing.Id, normalized.Id, StringComparison.OrdinalIgnoreCase))
                .ToList();
            updated.Add(ToModule(normalized));
            if (!this.replaceAndSave(updated))
                throw new InvalidOperationException("World Knowledge save failed.");
        }
        catch
        {
            TryRestore(before);
            return new WorldKnowledgeBridgeSaveResult { Status = WorldKnowledgeBridgeSaveStatus.SaveFailed };
        }

        return new WorldKnowledgeBridgeSaveResult
        {
            Status = WorldKnowledgeBridgeSaveStatus.Saved,
            Entry = normalized.Clone()
        };
    }

    public WorldKnowledgeBridgePreview Preview(string npcName, string text)
    {
        if (!this.IsAvailable)
            return new WorldKnowledgeBridgePreview();

        try
        {
            WorldKnowledgeSelection selection = this.preview(npcName ?? "", text ?? "");
            return new WorldKnowledgeBridgePreview
            {
                MatchedEntryIds = selection.Entries.Select(entry => entry.Id).ToArray(),
                PromptBlock = selection.PromptBlock,
                WasTruncated = selection.WasTruncated
            };
        }
        catch
        {
            return new WorldKnowledgeBridgePreview();
        }
    }

    private void TryRestore(IReadOnlyList<WorldKnowledgeEntry> before)
    {
        try
        {
            this.replaceAndSave(before.Select(entry => entry.Clone()).ToList());
        }
        catch
        {
        }
    }

    private static WorldKnowledgeEntry ToModule(WorldKnowledgeBridgeEntry entry)
    {
        return new WorldKnowledgeEntry
        {
            Id = entry.Id,
            CategoryId = entry.CategoryId,
            Title = entry.Title,
            Content = entry.Content,
            Keywords = entry.Keywords.ToList(),
            MatchMode = entry.MatchMode == WorldKnowledgeBridgeMatchMode.All
                ? WorldKnowledgeMatchMode.All
                : WorldKnowledgeMatchMode.Any,
            Enabled = entry.Enabled,
            Priority = entry.Priority,
            TargetNpcNames = entry.TargetNpcNames.ToList(),
            MaxChars = entry.MaxChars,
            SourcePresetId = entry.SourcePresetId,
            SourcePresetVersion = entry.SourcePresetVersion,
            SourceLocale = entry.SourceLocale
        };
    }

    private static WorldKnowledgeBridgeEntry ToBridge(WorldKnowledgeEntry entry)
    {
        return new WorldKnowledgeBridgeEntry
        {
            Id = entry.Id,
            CategoryId = entry.CategoryId,
            Title = entry.Title,
            Content = entry.Content,
            Keywords = entry.Keywords.ToList(),
            MatchMode = entry.MatchMode == WorldKnowledgeMatchMode.All
                ? WorldKnowledgeBridgeMatchMode.All
                : WorldKnowledgeBridgeMatchMode.Any,
            Enabled = entry.Enabled,
            Priority = entry.Priority,
            TargetNpcNames = entry.TargetNpcNames.ToList(),
            MaxChars = entry.MaxChars,
            SourcePresetId = entry.SourcePresetId,
            SourcePresetVersion = entry.SourcePresetVersion,
            SourceLocale = entry.SourceLocale
        };
    }
}