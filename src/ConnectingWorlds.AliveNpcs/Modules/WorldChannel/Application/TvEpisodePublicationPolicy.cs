namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Decides which post-generation side effects an episode requires.</summary>
internal static class TvEpisodePublicationPolicy
{
    public static bool ShouldWriteWorldFact(TvEpisode? episode)
    {
        if (episode is null)
            return false;

        return episode.Source == "Ai"
            || episode.Effect is not null
            || episode.EconomicImpact is not null
            || episode.Reach == NewsReach.Targeted
            || episode.Layout == NewsLayout.Brief;
    }

    public static bool ShouldDeliverTargetedAudience(TvEpisode? episode)
    {
        return episode?.TargetedAudience is { Recipients.Count: > 0 };
    }
}