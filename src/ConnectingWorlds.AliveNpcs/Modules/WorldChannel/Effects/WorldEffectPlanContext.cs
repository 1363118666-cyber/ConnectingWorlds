using System;
using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class WorldEffectPlanContext
{
    public WorldEffectBranch Branch { get; set; } = new();
    public int Importance { get; set; }
    public int StartTotalDay { get; set; }
    public string FactId { get; set; } = "";
    public IReadOnlyList<EconomicImpact> History { get; set; } = Array.Empty<EconomicImpact>();
    public int ActivePriceCount { get; set; }
    public int? LastLotteryStartDay { get; set; }
    public string LotteryPlayerName { get; set; } = "";
    public IReadOnlyList<LotteryNpcCandidate> LotteryNpcCandidates { get; set; } = Array.Empty<LotteryNpcCandidate>();
    public long PlayerMoney { get; set; }
    /// <summary>Debug-only override: bypass price and lottery pacing gates.</summary>
    public bool ForceEconomicEffects { get; set; }
    public EconomyEffectConfig Economy { get; set; } = EconomyEffectConfig.CreateDefault();
    public Func<string, bool> IsKindAvailable { get; set; } = _ => false;
    public Random Random { get; set; } = new();
}

