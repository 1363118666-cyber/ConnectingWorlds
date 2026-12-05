using System;
using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal enum NewsReach
{
    Public = 0,
    Targeted = 1
}

internal enum NewsLayout
{
    Standard = 0,
    Brief = 1
}

internal sealed record NewsDistributionRoute(NewsReach Reach, NewsLayout Layout);

internal static class NewsDistributionPolicy
{
    public static NewsDistributionRoute Route(
        int importance,
        WorldEffectPlan? effect,
        bool hasTargetedAudience)
    {
        if (IsPublicByNature(effect) || importance >= 4)
            return new NewsDistributionRoute(NewsReach.Public, NewsLayout.Standard);

        return hasTargetedAudience
            ? new NewsDistributionRoute(NewsReach.Targeted, NewsLayout.Standard)
            : new NewsDistributionRoute(NewsReach.Public, NewsLayout.Brief);
    }

    public static bool IsPublicByNature(WorldEffectPlan? effect)
    {
        return effect?.Lottery is not null;
    }

    public static NewsReach Normalize(NewsReach reach)
    {
        return Enum.IsDefined(typeof(NewsReach), reach) ? reach : NewsReach.Public;
    }

    public static NewsLayout Normalize(NewsLayout layout)
    {
        return Enum.IsDefined(typeof(NewsLayout), layout) ? layout : NewsLayout.Standard;
    }
}