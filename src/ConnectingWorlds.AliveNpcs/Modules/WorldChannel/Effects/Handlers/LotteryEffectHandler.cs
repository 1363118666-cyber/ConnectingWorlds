using System;
using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class LotteryEffectHandler : IWorldEffectHandler
{
    private readonly WorldChannelText Text;

    public LotteryEffectHandler(WorldChannelText text)
    {
        this.Text = text;
    }

    public string HandlerId => "lottery";
    public int CooldownDays => 7;

    public bool CanPlan(WorldEffectPlanContext context)
    {
        if (!string.Equals(context.Branch.HandlerId, this.HandlerId, StringComparison.OrdinalIgnoreCase))
            return false;
        if (!string.Equals(context.Branch.Kind, LotteryEffectKinds.LuckyAudience, StringComparison.Ordinal))
            return false;
        if (context.ForceEconomicEffects)
            return true;

        return !context.LastLotteryStartDay.HasValue
            || context.StartTotalDay - context.LastLotteryStartDay.Value >= this.CooldownDays;
    }

    public WorldEffectPlan? TryPlan(WorldEffectPlanContext context)
    {
        if (!this.CanPlan(context))
            return null;

        int winnerRoll = context.Random.Next(100);
        int drawRoll = context.Random.Next(100);
        bool percentage = drawRoll >= 80;
        int prizeRoll = context.Random.Next(percentage ? 1661 : 100);
        IReadOnlyList<LotteryNpcCandidate> candidates = context.LotteryNpcCandidates ?? Array.Empty<LotteryNpcCandidate>();
        int npcRoll = candidates.Count == 0 ? 0 : context.Random.Next(candidates.Count);
        LotteryResult lottery = LotteryPrizeRoller.Roll(
            winnerRoll,
            drawRoll,
            prizeRoll,
            npcRoll,
            context.LotteryPlayerName,
            candidates,
            context.PlayerMoney,
            $"lottery:{context.FactId}");

        var effect = new WorldEffectPlan
        {
            EffectId = $"lottery:{context.FactId}",
            HandlerId = this.HandlerId,
            BranchId = context.Branch.Id,
            Kind = context.Branch.Kind,
            StartTotalDay = context.StartTotalDay,
            DurationDays = 1,
            DisplayText = LotteryPromptPolicy.BuildDisplayText(lottery, this.Text),
            PromptText = LotteryPromptPolicy.BuildFacts(lottery, this.Text),
            Lottery = lottery,
            CauseTags = new(context.Branch.CauseTags),
            InterestTags = new(context.Branch.InterestTags)
        };
        effect.Normalize();
        return effect;
    }
}
