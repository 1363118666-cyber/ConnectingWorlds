using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvEpisodeFactory
{
    public static TvEpisode Create(
        TvEpisodeSlot slot,
        string title,
        string headline,
        string body,
        string source)
    {
        var episode = new TvEpisode
        {
            Id = slot.Key,
            ProgramId = slot.ProgramId,
            LocationId = slot.LocationId,
            LocationName = slot.LocationName,
            Year = slot.Year,
            Season = slot.Season,
            Day = slot.Day,
            Title = title,
            Headline = headline,
            Body = (body ?? "").Trim(),
            Source = source,
            Importance = slot.Importance,
            AngleId = slot.AngleId,
            AngleTags = new List<string>(slot.AngleTags),
            ParentFactId = slot.ParentFactId,
            ChainId = slot.ChainId,
            ChainDepth = slot.ChainDepth,
            LinkType = slot.LinkType,
            EconomicImpact = slot.EconomicImpact,
            Effect = slot.Effect,
            SpotlightNpcName = slot.SpotlightNpcName,
            SpotlightInterestTags = new List<string>(slot.SpotlightInterestTags),
            Visibility = slot.Visibility,
            EffectMemoryFact = slot.EffectMemoryFact,
            Reach = slot.Reach,
            Layout = slot.Layout,
            TargetedAudience = slot.TargetedAudience,
            Seen = false
        };

        episode.Normalize();
        return episode;
    }
}