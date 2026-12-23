using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Optional host capability for capturing the farmer's position for opening and group prompts.</summary>
internal interface IPlaceDialogueContextRegistrar
{
    bool IsAvailable { get; }
    IDisposable? Register(string providerId, Func<PlaceDialogueContext, string?> provider);
}