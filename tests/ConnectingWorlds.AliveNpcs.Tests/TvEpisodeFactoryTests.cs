using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using ConnectingWorlds.AliveNpcs.Shared.World;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvEpisodeFactoryTests
{
    [Fact]
    public void Create_CopiesReachAndLayoutFromSlot()
    {
        TvEpisodeSlot slot = Slot(
            NewsReach.Targeted,
            NewsLayout.Standard,
            new TargetedNewsAudiencePlan
            {
                EpisodeId = "e",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", Role = TargetedNewsAudienceRole.Anchor }
                }
            });

        TvEpisode episode = TvEpisodeFactory.Create(slot, "World News", "headline", "body", "Ai");

        Assert.Equal(NewsReach.Targeted, episode.Reach);
        Assert.Equal(NewsLayout.Standard, episode.Layout);
        Assert.Equal(WorldFactVisibility.ProgramOnly, episode.Visibility);
    }

    [Fact]
    public void Create_PublicBriefStaysPublic()
    {
        TvEpisodeSlot slot = Slot(NewsReach.Public, NewsLayout.Brief, null);

        TvEpisode episode = TvEpisodeFactory.Create(slot, "World News", "headline", "body", "Ai");

        Assert.Equal(NewsReach.Public, episode.Reach);
        Assert.Equal(NewsLayout.Brief, episode.Layout);
        Assert.Equal(WorldFactVisibility.Public, episode.Visibility);
    }

    private static TvEpisodeSlot Slot(
        NewsReach reach,
        NewsLayout layout,
        TargetedNewsAudiencePlan? audience)
    {
        return new TvEpisodeSlot(
            Key: "e",
            SaveId: 1UL,
            GenerationVersion: 1,
            Importance: 2,
            AngleId: "market",
            AngleTags: new List<string> { "community" },
            ParentFactId: "",
            ChainId: "chain:e",
            ChainDepth: 0,
            LinkType: "",
            EconomicImpact: null,
            Effect: null,
            EffectCauseHint: "",
            SpotlightNpcName: "",
            SpotlightInterestTags: new List<string>(),
            SpotlightPersona: "",
            ProgramId: "world_news",
            LocationId: "zuzu_city",
            LocationName: "Zuzu City",
            Year: 1,
            Season: "fall",
            Day: 10,
            Reach: reach,
            Layout: layout,
            TargetedAudience: audience);
    }
}