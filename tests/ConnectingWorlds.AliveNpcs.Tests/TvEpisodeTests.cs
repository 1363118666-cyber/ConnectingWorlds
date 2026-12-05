using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvEpisodeTests
{
    [Fact]
    public void MarkSeen_SetsSeenOnlyOnFirstCall()
    {
        var episode = new TvEpisode { Id = "day-1" };

        bool first = episode.MarkSeen();
        bool second = episode.MarkSeen();

        Assert.True(first);
        Assert.False(second);
        Assert.True(episode.Seen);
    }

    [Fact]
    public void Normalize_PreservesLotteryResult()
    {
        var episode = new TvEpisode
        {
            Id = "world_news_1_spring_4",
            Effect = new WorldEffectPlan
            {
                EffectId = "lottery:tv:world_news_1_spring_4",
                HandlerId = "lottery",
                Kind = LotteryEffectKinds.LuckyAudience,
                Lottery = new LotteryResult
                {
                    WinnerKind = LotteryWinnerKinds.Npc,
                    WinnerInternalName = "Abigail",
                    WinnerDisplayName = " 阿比盖尔 ",
                    DrawType = LotteryDrawTypes.Percentage,
                    WheelName = " 星辉财富轮 ",
                    PrizeTier = " 四等奖 ",
                    AwardAmount = 123,
                    PercentageNumerator = 1,
                    PercentageDenominator = 100,
                    SettlementId = " lottery:tv:world_news_1_spring_4 "
                }
            }
        };

        episode.Normalize();

        Assert.Equal("lottery", episode.Effect!.HandlerId);
        LotteryResult result = Assert.IsType<LotteryResult>(episode.Effect.Lottery);
        Assert.Equal("阿比盖尔", result.WinnerDisplayName);
        Assert.Equal(LotteryWheelIds.PercentageWealth, result.WheelId);
        Assert.Equal(LotteryPrizeTierIds.Fourth, result.PrizeTierId);
        Assert.Equal("星辉财富轮", result.WheelName);
        Assert.Equal("四等奖", result.PrizeTier);
        Assert.Equal(123, result.AwardAmount);
        Assert.Equal("lottery:tv:world_news_1_spring_4", result.SettlementId);
    }
    [Fact]
    public void Normalize_TrimsHeadline()
    {
        var episode = new TvEpisode
        {
            Id = "day-headline",
            Headline = "  姜岛餐饮临时降价  "
        };

        episode.Normalize();

        Assert.Equal("姜岛餐饮临时降价", episode.Headline);
    }

    [Fact]
    public void Normalize_UpgradesLegacyEconomyAndCleansSpotlightFields()
    {
        var episode = new TvEpisode
        {
            Id = "day-1",
            EconomicImpact = new EconomicImpact
            {
                EffectId = "price:tv:day-1",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops",
                CategoryLabel = "农作物",
                Multiplier = 1.1,
                StartTotalDay = 3,
                DurationDays = 1
            },
            SpotlightNpcName = " Haley ",
            SpotlightInterestTags = new List<string> { " photography ", "", "art", "ART" }
        };

        episode.Normalize();

        Assert.NotNull(episode.Effect);
        Assert.Equal("price", episode.Effect!.HandlerId);
        Assert.Equal("Haley", episode.SpotlightNpcName);
        Assert.Equal(new[] { "photography", "art" }, episode.SpotlightInterestTags);
    }

    [Fact]
    public void Normalize_OldEpisodeDefaultsToPublicWithoutAudience()
    {
        var episode = new TvEpisode { Id = "old" };

        episode.Normalize();

        Assert.Equal(WorldFactVisibility.Public, episode.Visibility);
        Assert.Null(episode.TargetedAudience);
    }

    [Fact]
    public void Normalize_AudiencePlanForcesProgramOnlyVisibility()
    {
        var episode = new TvEpisode
        {
            Id = "targeted",
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Emily",
                CircleId = "sisters",
                MatchedInterestTags = new List<string> { "art" },
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Emily", Role = TargetedNewsAudienceRole.Anchor },
                    new() { NpcName = "Haley", Role = TargetedNewsAudienceRole.CircleMember }
                }
            }
        };

        episode.Normalize();

        Assert.Equal(WorldFactVisibility.ProgramOnly, episode.Visibility);
        Assert.NotNull(episode.TargetedAudience);
        Assert.Equal(2, episode.TargetedAudience!.Recipients.Count);
    }

    [Fact]
    public void Normalize_PreservesRecipientDeliveryStatuses()
    {
        var episode = new TvEpisode
        {
            Id = "targeted-status",
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted-status",
                AnchorNpcName = "Emily",
                CircleId = "sisters",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new()
                    {
                        NpcName = "Emily",
                        Role = TargetedNewsAudienceRole.Anchor,
                        DeliveryStatus = TargetedNewsDeliveryStatus.Delivered
                    },
                    new()
                    {
                        NpcName = "Haley",
                        Role = TargetedNewsAudienceRole.CircleMember,
                        DeliveryStatus = TargetedNewsDeliveryStatus.Failed
                    }
                }
            }
        };

        episode.Normalize();

        Assert.Equal(TargetedNewsDeliveryStatus.Delivered, episode.TargetedAudience!.Recipients.Single(recipient => recipient.NpcName == "Emily").DeliveryStatus);
        Assert.Equal(TargetedNewsDeliveryStatus.Failed, episode.TargetedAudience.Recipients.Single(recipient => recipient.NpcName == "Haley").DeliveryStatus);
    }

    [Fact]
    public void Normalize_OldEpisodeDefaultsToPublicStandard()
    {
        var episode = new TvEpisode { Id = "old" };

        episode.Normalize();

        Assert.Equal(NewsReach.Public, episode.Reach);
        Assert.Equal(NewsLayout.Standard, episode.Layout);
    }

    [Fact]
    public void Normalize_AudienceForcesTargetedProgramOnlyStandard()
    {
        var episode = new TvEpisode
        {
            Id = "targeted",
            Reach = NewsReach.Public,
            Layout = NewsLayout.Brief,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Emily",
                CircleId = "sisters",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Emily", Role = TargetedNewsAudienceRole.Anchor }
                }
            }
        };

        episode.Normalize();

        Assert.Equal(NewsReach.Targeted, episode.Reach);
        Assert.Equal(NewsLayout.Standard, episode.Layout);
        Assert.Equal(WorldFactVisibility.ProgramOnly, episode.Visibility);
    }

    [Fact]
    public void Normalize_PublicEpisodeCannotKeepTargetedAudienceOrProgramOnly()
    {
        var episode = new TvEpisode
        {
            Id = "public",
            Reach = NewsReach.Public,
            Layout = NewsLayout.Brief,
            Visibility = WorldFactVisibility.ProgramOnly
        };

        episode.Normalize();

        Assert.Null(episode.TargetedAudience);
        Assert.Equal(NewsReach.Public, episode.Reach);
        Assert.Equal(NewsLayout.Brief, episode.Layout);
        Assert.Equal(WorldFactVisibility.Public, episode.Visibility);
    }}

