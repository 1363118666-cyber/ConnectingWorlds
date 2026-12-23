using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Immutable player anchor and participant names captured before prompt construction.</summary>
public sealed class PlaceDialogueContext
{
    public const string NpcOpeningTrigger = "npc_opening";
    public const string GroupOpeningTrigger = "group_opening";
    public const string GroupReplyTrigger = "group_reply";

    public string Trigger { get; init; } = "";
    public string LocationUniqueName { get; init; } = "";
    public int PlayerTileX { get; init; }
    public int PlayerTileY { get; init; }
    public IReadOnlyList<string> ParticipantNpcNames { get; init; } = Array.Empty<string>();

    public bool HasPlayerAnchor =>
        !string.IsNullOrWhiteSpace(Trigger)
        && !string.IsNullOrWhiteSpace(LocationUniqueName);
}
