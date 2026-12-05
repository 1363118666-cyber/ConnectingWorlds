using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Immutable generation input for one World TV episode.</summary>
internal sealed record TvEpisodeSlot(
    string Key,
    ulong SaveId,
    int GenerationVersion,
    int Importance,
    string AngleId,
    List<string> AngleTags,
    string ParentFactId,
    string ChainId,
    int ChainDepth,
    string LinkType,
    EconomicImpact? EconomicImpact,
    WorldEffectPlan? Effect,
    string EffectCauseHint,
    string SpotlightNpcName,
    List<string> SpotlightInterestTags,
    string SpotlightPersona,
    string ProgramId,
    string LocationId,
    string LocationName,
    int Year,
    string Season,
    int Day,
    WorldFactVisibility Visibility = WorldFactVisibility.Public,
    string EffectMemoryFact = "",
    NewsReach Reach = NewsReach.Public,
    NewsLayout Layout = NewsLayout.Standard,
    TargetedNewsAudiencePlan? TargetedAudience = null);