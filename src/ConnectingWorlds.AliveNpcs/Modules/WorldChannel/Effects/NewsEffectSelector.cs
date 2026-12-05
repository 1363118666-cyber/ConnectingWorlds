using System;
using System.Collections.Generic;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed record NewsEffectChoice(WorldEffectBranch? Branch, WorldNewsAngle? Angle, WorldEffectPlan? Effect);

internal static class NewsEffectSelector
{
    private sealed record Candidate(WorldEffectBranch Branch, WorldNewsAngle? Angle, int Weight);

    public static NewsEffectChoice? Select(WorldEffectSelectionContext context)
    {
        List<Candidate> candidates = BuildCandidates(context);
        if (candidates.Count == 0)
        {
            if (context.ParentTags is { Count: > 0 })
                return null;

            WorldNewsAngle? angle = PickAngle(context, branch: null);
            return angle is null ? null : new NewsEffectChoice(null, angle, null);
        }

        Candidate chosen = PickWeighted(candidates, context.Random);
        WorldEffectPlanContext planContext = BuildPlanContext(context, chosen.Branch);
        WorldEffectPlan? effect = context.Registry.TryPlan(planContext);
        if (effect is not null)
            return new NewsEffectChoice(chosen.Branch, chosen.Angle, effect);

        if (context.ParentTags is { Count: > 0 })
            return null;

        return new NewsEffectChoice(null, chosen.Angle, null);
    }

    private static List<Candidate> BuildCandidates(WorldEffectSelectionContext context)
    {
        var candidates = new List<Candidate>();
        foreach (WorldEffectBranch branch in context.Branches)
        {
            if (branch.IsFallback)
                continue;
            if (!branch.MatchesLocation(context.Location.Id) || !branch.MatchesImportance(context.Importance))
                continue;
            if (!branch.MatchesFollowUp(context.ParentTags))
                continue;

            WorldNewsAngle? angle = PickAngle(context, branch);
            if (branch.AngleIds.Count > 0 && angle is null)
                continue;

            WorldEffectPlanContext planContext = BuildPlanContext(context, branch);
            if (!context.Registry.CanPlan(planContext))
                continue;

            candidates.Add(new Candidate(branch, angle, Math.Max(1, branch.Weight)));
        }

        return candidates;
    }

    private static WorldEffectPlanContext BuildPlanContext(
        WorldEffectSelectionContext context,
        WorldEffectBranch branch)
    {
        return new WorldEffectPlanContext
        {
            Branch = branch,
            Importance = context.Importance,
            StartTotalDay = context.StartTotalDay,
            FactId = context.FactId,
            History = context.History,
            ActivePriceCount = context.ActivePriceCount,
            ForceEconomicEffects = context.ForceEconomicEffects,
            LastLotteryStartDay = context.LastLotteryStartDay,
            LotteryPlayerName = context.LotteryPlayerName,
            LotteryNpcCandidates = context.LotteryNpcCandidates,
            PlayerMoney = context.PlayerMoney,
            Economy = context.Economy,
            IsKindAvailable = context.IsKindAvailable,
            Random = context.Random
        };
    }

    private static WorldNewsAngle? PickAngle(WorldEffectSelectionContext context, WorldEffectBranch? branch)
    {
        HashSet<string> allowed = new(branch?.AngleIds ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
        List<WorldNewsAngle> angles = context.Location.NewsAngles
            .Where(angle => allowed.Count == 0 || allowed.Contains(angle.Id))
            .Where(angle => angle.ImportanceMin <= context.Importance && context.Importance <= angle.ImportanceMax)
            .OrderBy(angle => angle.Id, StringComparer.Ordinal)
            .ToList();
        if (angles.Count == 0)
            return null;

        List<WorldNewsAngle> fresh = angles
            .Where(angle => !context.RecentAngleIds.Contains(angle.Id))
            .ToList();
        if (fresh.Count > 0)
            angles = fresh;

        return angles[context.Random.Next(angles.Count)];
    }

    private static Candidate PickWeighted(List<Candidate> candidates, Random random)
    {
        int total = candidates.Sum(candidate => candidate.Weight);
        int roll = random.Next(Math.Max(1, total));
        foreach (Candidate candidate in candidates)
        {
            if (roll < candidate.Weight)
                return candidate;
            roll -= candidate.Weight;
        }

        return candidates[^1];
    }
}

