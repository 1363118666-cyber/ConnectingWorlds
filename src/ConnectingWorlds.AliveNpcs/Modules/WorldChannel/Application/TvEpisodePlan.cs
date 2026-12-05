using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Code-selected inputs for one World TV episode.</summary>
internal sealed record TvEpisodePlan(
    TvEpisodeSlot Slot,
    WorldLocation Location,
    WorldNewsAngle? Angle,
    WorldFact? Parent);