using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TargetedNewsAudiencePlannerTests
{
    [Fact]
    public void Plan_EmilyAnchorExpandsToEmilyAndHaleyWithoutRelationshipLabels()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "sewing" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley", "Abigail", "Robin" },
            _ => false,
            "zuzu_city",
            Array.Empty<string>(),
            "seed-1");

        Assert.NotNull(plan);
        Assert.Equal("Emily", plan!.AnchorNpcName);
        Assert.Equal("sisters", plan.CircleId);
        Assert.Equal(new[] { "Emily", "Haley" }, plan.Recipients.Select(recipient => recipient.NpcName).OrderBy(name => name));
        Assert.Equal(TargetedNewsAudienceRole.Anchor, plan.Recipients.Single(recipient => recipient.NpcName == "Emily").Role);
        Assert.Equal(TargetedNewsAudienceRole.CircleMember, plan.Recipients.Single(recipient => recipient.NpcName == "Haley").Role);
        Assert.DoesNotContain("sister", string.Join(" ", plan.Recipients.Select(recipient => recipient.Role.ToString())), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Plan_CarolineAnchorExpandsToCarolineAndJodi()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "books" },
            Profiles(),
            Circles(),
            new[] { "Caroline", "Jodi", "Emily" },
            _ => false,
            "grampleton",
            Array.Empty<string>(),
            "seed-2");

        Assert.NotNull(plan);
        Assert.Equal("Caroline", plan!.AnchorNpcName);
        Assert.Equal("close_friends", plan.CircleId);
        Assert.Equal(new[] { "Caroline", "Jodi" }, plan.Recipients.Select(recipient => recipient.NpcName).OrderBy(name => name));
    }

    [Fact]
    public void Plan_AbigailSoloCircleProducesOnlyAbigail()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "adventure" },
            Profiles(),
            Circles(),
            new[] { "Abigail", "Emily", "Haley" },
            _ => false,
            "calico_desert",
            Array.Empty<string>(),
            "seed-3");

        Assert.NotNull(plan);
        Assert.Equal("Abigail", plan!.AnchorNpcName);
        TargetedNewsAudienceRecipient recipient = Assert.Single(plan.Recipients);
        Assert.Equal("Abigail", recipient.NpcName);
        Assert.Equal(TargetedNewsAudienceRole.Solo, recipient.Role);
    }

    [Fact]
    public void Plan_IsStableForSameSeedAndInputs()
    {
        TargetedNewsAudiencePlan? first = PlanForArt("same-seed");
        TargetedNewsAudiencePlan? second = PlanForArt("same-seed");

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first!.AnchorNpcName, second!.AnchorNpcName);
        Assert.Equal(first.Recipients.Select(recipient => recipient.NpcName), second.Recipients.Select(recipient => recipient.NpcName));
    }

    [Fact]
    public void Plan_SkipsDisabledAnchorAndUsesNextMatchingCandidate()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "art" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley" },
            npc => npc == "Emily",
            "zuzu_city",
            Array.Empty<string>(),
            "disabled-anchor");

        Assert.NotNull(plan);
        Assert.Equal("Haley", plan!.AnchorNpcName);
    }

    [Fact]
    public void Plan_SkipsDisabledCircleMemberButKeepsAnchor()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "sewing" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley" },
            npc => npc == "Haley",
            "zuzu_city",
            Array.Empty<string>(),
            "disabled-member");

        Assert.NotNull(plan);
        Assert.Equal("Emily", plan!.AnchorNpcName);
        Assert.Equal(new[] { "Emily" }, plan.Recipients.Select(recipient => recipient.NpcName));
    }

    [Fact]
    public void Plan_DoesNotAddNpcsOutsideTheSelectedCircle()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "sewing" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley", "Abigail", "Robin" },
            _ => false,
            "zuzu_city",
            Array.Empty<string>(),
            "seed-4");

        Assert.NotNull(plan);
        Assert.DoesNotContain("Abigail", plan!.Recipients.Select(recipient => recipient.NpcName));
        Assert.DoesNotContain("Robin", plan.Recipients.Select(recipient => recipient.NpcName));
    }

    private static TargetedNewsAudiencePlan? PlanForArt(string seed)
    {
        return TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "art" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley", "Abigail" },
            _ => false,
            "zuzu_city",
            Array.Empty<string>(),
            seed);
    }

    private static IReadOnlyList<TargetedNewsNpcProfile> Profiles()
    {
        return new List<TargetedNewsNpcProfile>
        {
            new() { NpcName = "Emily", PrimaryCircleId = "sisters", InterestTags = new() { "fashion", "art", "sewing" } },
            new() { NpcName = "Haley", PrimaryCircleId = "sisters", InterestTags = new() { "photography", "art", "fashion" } },
            new() { NpcName = "Abigail", PrimaryCircleId = "solo", InterestTags = new() { "adventure", "mining" } },
            new() { NpcName = "Caroline", PrimaryCircleId = "close_friends", InterestTags = new() { "books", "community" } },
            new() { NpcName = "Jodi", PrimaryCircleId = "close_friends", InterestTags = new() { "cooking", "community" } }
        };
    }

    private static IReadOnlyList<TargetedNewsAudienceCircle> Circles()
    {
        return new List<TargetedNewsAudienceCircle>
        {
            new() { Id = "sisters", NpcNames = new() { "Emily", "Haley" } },
            new() { Id = "close_friends", NpcNames = new() { "Caroline", "Jodi" } },
            new() { Id = "solo", NpcNames = new() { "Abigail" } }
        };
    }

    [Fact]
    public void Plan_RecipientRecentCountsLowerPriorityWithoutDisqualifying()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "art" },
            Profiles(),
            Circles(),
            new[] { "Emily", "Haley" },
            _ => false,
            "zuzu_city",
            Array.Empty<string>(),
            "recipient-penalty",
            new Dictionary<string, int> { ["Emily"] = 5 });

        Assert.NotNull(plan);
        Assert.Equal("Haley", plan!.AnchorNpcName);
    }}