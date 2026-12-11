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
    public void Plan_CarolineAnchorExpandsToCarolineJodiAndRobin()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "books" },
            Profiles(),
            Circles(),
            new[] { "Caroline", "Jodi", "Robin", "Emily" },
            _ => false,
            "grampleton",
            Array.Empty<string>(),
            "seed-2");

        Assert.NotNull(plan);
        Assert.Equal("Caroline", plan!.AnchorNpcName);
        Assert.Equal("close_friends", plan.CircleId);
        Assert.Equal(
            new[] { "Caroline", "Jodi", "Robin" },
            plan.Recipients.Select(recipient => recipient.NpcName).OrderBy(name => name));
    }

    [Fact]
    public void Plan_AbigailBandCircleExpandsToAbigailSamAndSebastian()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "adventure" },
            Profiles(),
            Circles(),
            new[] { "Abigail", "Sam", "Sebastian" },
            _ => false,
            "calico_desert",
            Array.Empty<string>(),
            "seed-3");

        Assert.NotNull(plan);
        Assert.Equal("Abigail", plan!.AnchorNpcName);
        Assert.Equal("band", plan.CircleId);
        Assert.Equal(
            new[] { "Abigail", "Sam", "Sebastian" },
            plan.Recipients.Select(recipient => recipient.NpcName).OrderBy(name => name));
        Assert.Equal(TargetedNewsAudienceRole.Anchor, plan.Recipients.Single(recipient => recipient.NpcName == "Abigail").Role);
        Assert.Equal(TargetedNewsAudienceRole.CircleMember, plan.Recipients.Single(recipient => recipient.NpcName == "Sam").Role);
        Assert.Equal(TargetedNewsAudienceRole.CircleMember, plan.Recipients.Single(recipient => recipient.NpcName == "Sebastian").Role);
    }

    [Fact]
    public void Plan_PennyTeacherStudentsCircleExpandsToPennyVincentAndJas()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "books" },
            Profiles(),
            Circles(),
            new[] { "Penny", "Vincent", "Jas" },
            _ => false,
            "grampleton",
            Array.Empty<string>(),
            "teacher-students");

        Assert.NotNull(plan);
        Assert.Equal("Penny", plan!.AnchorNpcName);
        Assert.Equal("teacher_students", plan.CircleId);
        Assert.Equal(
            new[] { "Jas", "Penny", "Vincent" },
            plan.Recipients.Select(recipient => recipient.NpcName).OrderBy(name => name));
    }

    [Fact]
    public void Plan_StudentsCannotAnchorTeacherStudentsCircle()
    {
        TargetedNewsAudiencePlan? plan = TargetedNewsAudiencePlanner.Plan(
            "world_news_1_spring_12",
            new[] { "games" },
            Profiles(),
            Circles(),
            new[] { "Penny", "Vincent", "Jas" },
            _ => false,
            "ginger_island",
            Array.Empty<string>(),
            "students-cannot-anchor");

        Assert.Null(plan);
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
            new() { NpcName = "Abigail", PrimaryCircleId = "band", InterestTags = new() { "adventure", "mining", "mystery", "games" } },
            new() { NpcName = "Alex", PrimaryCircleId = "family", InterestTags = new() { "adventure", "social", "family" } },
            new() { NpcName = "Caroline", PrimaryCircleId = "close_friends", InterestTags = new() { "books", "community", "nature", "tea" } },
            new() { NpcName = "Emily", PrimaryCircleId = "sisters", InterestTags = new() { "fashion", "art", "sewing", "spirituality" } },
            new() { NpcName = "Evelyn", PrimaryCircleId = "family", InterestTags = new() { "cooking", "food", "family", "nature" } },
            new() { NpcName = "George", PrimaryCircleId = "family", InterestTags = new() { "family", "community", "nature" } },
            new() { NpcName = "Haley", PrimaryCircleId = "sisters", InterestTags = new() { "photography", "art", "fashion", "social" } },
            new() { NpcName = "Jas", PrimaryCircleId = "teacher_students", CanAnchor = false, InterestTags = new() { "books", "nature", "community" } },
            new() { NpcName = "Jodi", PrimaryCircleId = "close_friends", InterestTags = new() { "cooking", "food", "family", "community" } },
            new() { NpcName = "Penny", PrimaryCircleId = "teacher_students", InterestTags = new() { "books", "community", "family", "nature" } },
            new() { NpcName = "Robin", PrimaryCircleId = "close_friends", InterestTags = new() { "community", "family", "nature" } },
            new() { NpcName = "Sam", PrimaryCircleId = "band", InterestTags = new() { "social", "community", "games" } },
            new() { NpcName = "Sebastian", PrimaryCircleId = "band", InterestTags = new() { "games", "mystery", "books" } },
            new() { NpcName = "Vincent", PrimaryCircleId = "teacher_students", CanAnchor = false, InterestTags = new() { "games", "adventure", "nature" } }
        };
    }

    private static IReadOnlyList<TargetedNewsAudienceCircle> Circles()
    {
        return new List<TargetedNewsAudienceCircle>
        {
            new() { Id = "band", NpcNames = new() { "Abigail", "Sam", "Sebastian" } },
            new() { Id = "close_friends", NpcNames = new() { "Caroline", "Jodi", "Robin" } },
            new() { Id = "family", NpcNames = new() { "Alex", "Evelyn", "George" } },
            new() { Id = "sisters", NpcNames = new() { "Emily", "Haley" } },
            new() { Id = "teacher_students", NpcNames = new() { "Penny", "Vincent", "Jas" } }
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