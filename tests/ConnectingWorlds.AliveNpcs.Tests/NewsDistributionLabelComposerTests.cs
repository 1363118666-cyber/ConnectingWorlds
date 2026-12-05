using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsDistributionLabelComposerTests
{
    [Fact]
    public void Build_PublicStandard()
    {
        var episode = new TvEpisode { Reach = NewsReach.Public, Layout = NewsLayout.Standard };

        string label = NewsDistributionLabelComposer.Build(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Coverage: public broadcast", label);
    }

    [Fact]
    public void Build_PublicBrief()
    {
        var episode = new TvEpisode { Reach = NewsReach.Public, Layout = NewsLayout.Brief };

        string label = NewsDistributionLabelComposer.Build(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Coverage: public brief", label);
    }

    [Fact]
    public void Build_TargetedListsOnlyDeliveredRecipients()
    {
        var episode = new TvEpisode
        {
            Reach = NewsReach.Targeted,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", Role = TargetedNewsAudienceRole.Anchor, DeliveryStatus = TargetedNewsDeliveryStatus.Delivered },
                    new() { NpcName = "Caroline", Role = TargetedNewsAudienceRole.CircleMember, DeliveryStatus = TargetedNewsDeliveryStatus.Failed }
                }
            }
        };

        string label = NewsDistributionLabelComposer.Build(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Coverage: private word · known to Jodi", label);
    }

    [Fact]
    public void BuildAudienceNotice_TargetedListsOnlyDeliveredRecipients()
    {
        var episode = new TvEpisode
        {
            Reach = NewsReach.Targeted,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", Role = TargetedNewsAudienceRole.Anchor, DeliveryStatus = TargetedNewsDeliveryStatus.Delivered },
                    new() { NpcName = "Caroline", Role = TargetedNewsAudienceRole.CircleMember, DeliveryStatus = TargetedNewsDeliveryStatus.Pending }
                }
            }
        };

        string notice = NewsDistributionLabelComposer.BuildAudienceNotice(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Likely audience: Jodi", notice);
    }

    [Fact]
    public void BuildAudienceNotice_TargetedWithoutDeliveredRecipientsIsUnconfirmed()
    {
        var episode = new TvEpisode
        {
            Reach = NewsReach.Targeted,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", DeliveryStatus = TargetedNewsDeliveryStatus.Failed }
                }
            }
        };

        string notice = NewsDistributionLabelComposer.BuildAudienceNotice(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Likely audience: not yet confirmed", notice);
    }

    [Fact]
    public void BuildAudienceNotice_UsesChineseTargetedText()
    {
        var episode = new TvEpisode
        {
            Reach = NewsReach.Targeted,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", Role = TargetedNewsAudienceRole.Anchor, DeliveryStatus = TargetedNewsDeliveryStatus.Delivered }
                }
            }
        };

        string notice = NewsDistributionLabelComposer.BuildAudienceNotice(
            episode,
            TestLocalization.Create("zh"),
            name => name);

        Assert.Equal("可能受众人群：Jodi", notice);
    }

    [Fact]
    public void BuildAudienceNotice_PublicBriefUsesBroadcastRangeText()
    {
        var episode = new TvEpisode { Reach = NewsReach.Public, Layout = NewsLayout.Brief };

        string notice = NewsDistributionLabelComposer.BuildAudienceNotice(
            episode,
            TestLocalization.Create("zh"),
            name => name);

        Assert.Equal("传播范围：公开短讯", notice);
    }

    [Fact]
    public void AppendAudienceNotice_AddsBlankLineAfterBody()
    {
        string display = NewsDistributionLabelComposer.AppendAudienceNotice(
            "新闻正文\n",
            "可能受众人群：Jodi");

        Assert.Equal("新闻正文\n\n可能受众人群：Jodi", display);
    }

    [Fact]
    public void Build_TargetedWithoutDeliveredRecipientsUsesUnnamedText()
    {
        var episode = new TvEpisode
        {
            Reach = NewsReach.Targeted,
            TargetedAudience = new TargetedNewsAudiencePlan
            {
                EpisodeId = "targeted",
                AnchorNpcName = "Jodi",
                CircleId = "close_friends",
                Recipients = new List<TargetedNewsAudienceRecipient>
                {
                    new() { NpcName = "Jodi", DeliveryStatus = TargetedNewsDeliveryStatus.Pending }
                }
            }
        };

        string label = NewsDistributionLabelComposer.Build(
            episode,
            TestLocalization.Create("en"),
            name => name);

        Assert.Equal("Coverage: private word", label);
    }
}
