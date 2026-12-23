using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Per-save crash recovery snapshots kept outside the game save.</summary>
internal sealed class WorldKnowledgeUnsavedCacheData
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, WorldKnowledgeSaveData> PendingBySave { get; set; } = new();

    public void Normalize()
    {
        this.SchemaVersion = 1;
        this.PendingBySave ??= new Dictionary<string, WorldKnowledgeSaveData>();

        var normalized = new Dictionary<string, WorldKnowledgeSaveData>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, WorldKnowledgeSaveData> pair in this.PendingBySave)
        {
            string saveKey = (pair.Key ?? "").Trim();
            if (saveKey.Length == 0 || pair.Value == null)
                continue;

            pair.Value.Normalize();
            normalized[saveKey] = pair.Value;
        }

        this.PendingBySave = normalized;
    }

    public WorldKnowledgeSaveData? Select(string? saveKey)
    {
        string key = (saveKey ?? "").Trim();
        return key.Length > 0 && this.PendingBySave.TryGetValue(key, out WorldKnowledgeSaveData? data)
            ? data
            : null;
    }

    public void Remember(string? saveKey, WorldKnowledgeSaveData data)
    {
        string key = (saveKey ?? "").Trim();
        if (key.Length == 0)
            return;

        this.PendingBySave[key] = data;
    }

    public bool Forget(string? saveKey)
    {
        string key = (saveKey ?? "").Trim();
        return key.Length > 0 && this.PendingBySave.Remove(key);
    }
}