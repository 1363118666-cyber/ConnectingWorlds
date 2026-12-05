namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>The plain-text snapshot of the current reply that the host provides.</summary>
public sealed class WorldKnowledgeDialogueContext
{
    public string NpcName { get; init; } = "";
    public string NpcLine { get; init; } = "";
    public string PlayerMessage { get; init; } = "";
    public string ContextType { get; init; } = "";
}
