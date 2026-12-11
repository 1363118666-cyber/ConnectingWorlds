namespace ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;

/// <summary>Narrow module-facing port for private memories supplied to one NPC.</summary>
internal interface ITargetedMemorySink
{
    bool IsAvailable { get; }

    bool TryInjectTargetedMemory(
        string npcName,
        string memoryId,
        string text,
        string sourceType,
        int retentionDays,
        int priority = 50);
}