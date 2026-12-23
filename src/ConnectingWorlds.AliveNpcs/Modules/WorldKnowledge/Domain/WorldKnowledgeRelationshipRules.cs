using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Pure checks and cleanup helpers for player-defined knowledge requirements.</summary>
internal static class WorldKnowledgeRelationshipRules
{
    public static bool WouldCreateCycle(
        IEnumerable<WorldKnowledgeEntry>? entries,
        string? ownerId,
        string? requiredId)
    {
        string owner = (ownerId ?? "").Trim();
        string required = (requiredId ?? "").Trim();
        if (owner.Length == 0 || required.Length == 0)
            return false;
        if (string.Equals(owner, required, StringComparison.OrdinalIgnoreCase))
            return true;

        var byId = new Dictionary<string, WorldKnowledgeEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (WorldKnowledgeEntry? entry in entries ?? Enumerable.Empty<WorldKnowledgeEntry>())
        {
            if (entry == null)
                continue;

            string id = (entry.Id ?? "").Trim();
            if (id.Length > 0 && !byId.ContainsKey(id))
                byId.Add(id, entry);
        }

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(required);
        while (pending.Count > 0)
        {
            string current = pending.Pop();
            if (string.Equals(current, owner, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!visited.Add(current) || !byId.TryGetValue(current, out WorldKnowledgeEntry? entry))
                continue;

            foreach (string next in entry.RequiredKnowledgeIds ?? new List<string>())
            {
                string trimmed = (next ?? "").Trim();
                if (trimmed.Length > 0)
                    pending.Push(trimmed);
            }
        }

        return false;
    }

    public static int RemoveReferences(IEnumerable<WorldKnowledgeEntry>? entries, string? targetId)
    {
        string target = (targetId ?? "").Trim();
        if (target.Length == 0)
            return 0;

        int removed = 0;
        foreach (WorldKnowledgeEntry? entry in entries ?? Enumerable.Empty<WorldKnowledgeEntry>())
        {
            if (entry == null)
                continue;

            entry.RequiredKnowledgeIds ??= new List<string>();
            for (int i = entry.RequiredKnowledgeIds.Count - 1; i >= 0; i--)
            {
                if (!string.Equals(
                        (entry.RequiredKnowledgeIds[i] ?? "").Trim(),
                        target,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                entry.RequiredKnowledgeIds.RemoveAt(i);
                removed++;
            }
        }

        return removed;
    }
}
