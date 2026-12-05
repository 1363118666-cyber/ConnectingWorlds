using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TargetedNewsMemoryComposerTests
{
    [Fact]
    public void Build_AnchorUsesOwnInterestPerspective()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");
        TargetedNewsAudienceRecipient anchor = plan.Recipients[0];

        string text = TargetedNewsMemoryComposer.Build(
            plan, anchor, "Zuzu City", "Demand for artisan goods rose", "Emily",
            TestLongContent.Load("default"));

        Assert.Contains("I care", text);
        Assert.Contains("art", text);
        Assert.DoesNotContain("sister", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_CircleMemberUsesAnchorPerspectiveWithoutRelationshipLabel()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily", "Haley");
        TargetedNewsAudienceRecipient member = plan.Recipients.Single(recipient => recipient.NpcName == "Haley");

        string text = TargetedNewsMemoryComposer.Build(
            plan, member, "Zuzu City", "Demand for artisan goods rose", "Emily",
            TestLongContent.Load("default"));

        Assert.Contains("Emily", text);
        Assert.Contains("art", text);
        Assert.DoesNotContain("sister", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Haley likes", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_UsesChineseLocalizedTemplatesAndLabels()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily", "Haley");
        TargetedNewsAudienceRecipient member = plan.Recipients.Single(recipient => recipient.NpcName == "Haley");

        string text = TargetedNewsMemoryComposer.Build(
            plan, member, "祖祖城", "手工艺品需求上升", "Emily",
            TestLongContent.Load("zh"));

        Assert.Contains("Emily", text);
        Assert.Contains("艺术", text);
        Assert.DoesNotContain("妹妹", text);
        Assert.DoesNotContain("姐姐", text);
    }

    [Fact]
    public void Build_FallsBackToFactTextWhenTemplatesAreMissing()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");
        var emptyContent = WorldChannelContentCatalog.Create(new WorldChannelContentFile(), localized: null);

        string text = TargetedNewsMemoryComposer.Build(
            plan, plan.Recipients[0], "Zuzu City", "A market shift happened", "Emily", emptyContent);

        Assert.Contains("Zuzu City", text);
        Assert.Contains("A market shift happened", text);
    }

    [Fact]
    public void Build_UsesHeadlineWhenEffectlessNewsHasNoEffectMemoryFact()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");

        string text = TargetedNewsMemoryComposer.Build(
            plan,
            plan.Recipients[0],
            "Zuzu City",
            effectMemoryFact: "",
            "Emily",
            TestLongContent.Load("default"),
            fallbackFact: "The city market reopened early");

        Assert.Contains("The city market reopened early", text);
    }

    [Fact]
    public void Build_IncludesHeadlineAndEffectFact()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");

        string text = TargetedNewsMemoryComposer.Build(
            plan,
            plan.Recipients[0],
            "Zuzu City",
            effectMemoryFact: "Demand for artisan goods rose",
            "Emily",
            TestLongContent.Load("default"),
            headline: "Zuzu City ore prices jumped");

        Assert.Contains("Zuzu City ore prices jumped", text);
        Assert.Contains("Demand for artisan goods rose", text);
    }

    [Fact]
    public void Build_IncludesExactCodeEffectDisplay()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");

        string text = TargetedNewsMemoryComposer.Build(
            plan,
            plan.Recipients[0],
            "Zuzu City",
            effectMemoryFact: "Buyers competed for mineral supplies",
            "Emily",
            TestLongContent.Load("default"),
            headline: "Zuzu City ore prices jumped",
            effectDisplayText: "Market effect: Mineral sale price x1.70 for 2 days");

        Assert.Contains("Buyers competed for mineral supplies", text);
        Assert.Contains("x1.70", text);
        Assert.Contains("2 days", text);
    }

    [Fact]
    public void Build_ReturnsEmptyWhenBothFactSourcesAreMissing()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");

        string text = TargetedNewsMemoryComposer.Build(
            plan,
            plan.Recipients[0],
            "Zuzu City",
            effectMemoryFact: "",
            "Emily",
            TestLongContent.Load("default"),
            fallbackFact: "  ");

        Assert.Equal("", text);
    }
    [Fact]
    public void Build_TruncatesToHostLimit()
    {
        TargetedNewsAudiencePlan plan = Plan("Emily", "art", "Emily");
        string longFact = new string('x', 700);

        string text = TargetedNewsMemoryComposer.Build(
            plan, plan.Recipients[0], "Zuzu City", longFact, "Emily", TestLongContent.Load("default"));

        Assert.True(text.Length <= 500);
    }

    private static TargetedNewsAudiencePlan Plan(
        string anchor,
        string tag,
        params string[] recipientNames)
    {
        return new TargetedNewsAudiencePlan
        {
            EpisodeId = "world_news_1_spring_12",
            AnchorNpcName = anchor,
            CircleId = "sisters",
            MatchedInterestTags = new List<string> { tag },
            Recipients = recipientNames.Select((name, index) => new TargetedNewsAudienceRecipient
            {
                NpcName = name,
                Role = index == 0 ? TargetedNewsAudienceRole.Anchor : TargetedNewsAudienceRole.CircleMember
            }).ToList()
        };
    }
}