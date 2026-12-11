using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Plain-text snapshot supplied by the host before an NPC reply is generated.</summary>
public sealed class TravelDialogueContext
{
    public string NpcName { get; init; } = "";
    public string NpcLine { get; init; } = "";
    public string PlayerMessage { get; init; } = "";
    public string ContextType { get; init; } = "";
}

/// <summary>Narrow host operation needed to attach one conditional travel-reply provider.</summary>
internal interface ITravelDialogueContextRegistrar
{
    bool IsAvailable { get; }

    IDisposable? Register(
        string providerId,
        Func<TravelDialogueContext, string?> provider);
}