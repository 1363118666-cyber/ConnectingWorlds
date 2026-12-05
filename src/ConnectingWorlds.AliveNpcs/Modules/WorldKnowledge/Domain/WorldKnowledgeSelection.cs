using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>The knowledge selected for one reply and the prompt block built from it.</summary>
public sealed class WorldKnowledgeSelection
{
    public IReadOnlyList<WorldKnowledgeEntry> Entries { get; init; } = Array.Empty<WorldKnowledgeEntry>();
    public string PromptBlock { get; init; } = "";
    public bool WasTruncated { get; init; }
}
