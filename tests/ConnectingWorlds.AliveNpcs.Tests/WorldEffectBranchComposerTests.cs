using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldEffectBranchComposerTests
{
    [Fact]
    public void Compose_MergesEffectMechanicWithLocationBinding()
    {
        WorldEffectDefinition effect = Effect("sell_artisan", "price", "SellBonus", "artisan");
        LocationEffectBinding binding = LocationBinding("zuzu_artisan_demand", "sell_artisan", "zuzu_city", "zuzu_retail_trend");
        binding.CauseHint = "贸易商集中抢购工匠制品";
        binding.CauseTags = new List<string> { "demand_up", "trade" };
        binding.FollowUpTags = new List<string> { "trade", "retail" };
        binding.InterestTags = new List<string> { "art", "craft" };
        binding.Weight = 14;
        binding.SupportsFollowUp = true;

        IReadOnlyList<WorldEffectBranch> branches = WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "zuzu_retail_trend") });

        WorldEffectBranch branch = Assert.Single(branches);
        Assert.Equal("zuzu_artisan_demand", branch.Id);
        Assert.Equal("price", branch.HandlerId);
        Assert.Equal("SellBonus", branch.Kind);
        Assert.Equal("artisan", branch.CategoryGroupId);
        Assert.Equal(new[] { "zuzu_city" }, branch.LocationIds);
        Assert.Equal(new[] { "zuzu_retail_trend" }, branch.AngleIds);
        Assert.Equal("贸易商集中抢购工匠制品", branch.CauseHint);
        Assert.Equal(14, branch.Weight);
        Assert.True(branch.SupportsFollowUp);
    }

    [Fact]
    public void Compose_AcceptsLotteryDefinitionWithEmptyCategory()
    {
        WorldEffectDefinition effect = Effect("lottery_lucky_audience", "lottery", LotteryEffectKinds.LuckyAudience, "");
        LocationEffectBinding binding = LocationBinding(
            "zuzu_lucky_audience_lottery",
            "lottery_lucky_audience",
            "zuzu_city",
            "zuzu_variety_lottery");
        binding.CauseHint = "祖祖城综艺直播间举办幸运观众抽奖";

        IReadOnlyList<WorldEffectBranch> branches = WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "zuzu_variety_lottery") });

        WorldEffectBranch branch = Assert.Single(branches);
        Assert.Equal("lottery", branch.HandlerId);
        Assert.Equal(LotteryEffectKinds.LuckyAudience, branch.Kind);
        Assert.Equal("", branch.CategoryGroupId);
    }
    [Fact]
    public void Compose_RejectsDuplicateStableIdentityRegardlessOfLocalizedCauseHint()
    {
        WorldEffectDefinition effect = Effect("sell_crops", "price", "SellBonus", "crops");
        LocationEffectBinding first = LocationBinding("first", "sell_crops", "zuzu_city", "angle");
        LocationEffectBinding second = LocationBinding("second", "sell_crops", "zuzu_city", "angle");
        first.CauseHint = "First localized cause";
        second.CauseHint = "Second localized cause";

        Assert.Throws<InvalidDataException>(() => WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { first, second },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "angle") }));
    }
    [Fact]
    public void Compose_RejectsMissingEffectReference()
    {
        LocationEffectBinding binding = LocationBinding("binding", "missing", "zuzu_city", "angle");

        var error = Assert.Throws<InvalidDataException>(() => WorldEffectBranchComposer.Compose(
            Array.Empty<WorldEffectDefinition>(),
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "angle") }));

        Assert.Contains("missing effect", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compose_RejectsAngleFromAnotherLocation()
    {
        WorldEffectDefinition effect = Effect("sell_crops", "price", "SellBonus", "crops");
        LocationEffectBinding binding = LocationBinding("binding", "sell_crops", "zuzu_city", "wrong_angle");

        var error = Assert.Throws<InvalidDataException>(() => WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "right_angle") }));

        Assert.Contains("angle", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compose_RejectsNonPositiveWeight()
    {
        WorldEffectDefinition effect = Effect("sell_crops", "price", "SellBonus", "crops");
        LocationEffectBinding binding = LocationBinding("binding", "sell_crops", "zuzu_city", "angle");
        binding.Weight = 0;

        Assert.Throws<InvalidDataException>(() => WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "angle") }));
    }

    [Fact]
    public void Compose_ExcludesDisabledBindings()
    {
        WorldEffectDefinition effect = Effect("sell_crops", "price", "SellBonus", "crops");
        LocationEffectBinding binding = LocationBinding("binding", "sell_crops", "zuzu_city", "angle");
        binding.Enabled = false;

        IReadOnlyList<WorldEffectBranch> branches = WorldEffectBranchComposer.Compose(
            new[] { effect },
            new[] { binding },
            Array.Empty<GlobalEffectBinding>(),
            new[] { Location("zuzu_city", "angle") });

        Assert.Empty(branches);
    }

    [Fact]
    public void Compose_DoesNotRequireFallbackBinding()
    {
        IReadOnlyList<WorldEffectBranch> branches = WorldEffectBranchComposer.Compose(
            Array.Empty<WorldEffectDefinition>(),
            Array.Empty<LocationEffectBinding>(),
            Array.Empty<GlobalEffectBinding>(),
            Array.Empty<WorldLocation>());

        Assert.Empty(branches);
    }

    internal static WorldEffectDefinition Effect(string id, string handler, string kind, string category)
    {
        return new WorldEffectDefinition
        {
            Id = id,
            DisplayName = id,
            HandlerId = handler,
            Kind = kind,
            CategoryGroupId = category,
            ImportanceMin = 1,
            ImportanceMax = 5
        };
    }

    internal static LocationEffectBinding LocationBinding(string id, string effectId, string locationId, string angleId)
    {
        return new LocationEffectBinding
        {
            Id = id,
            EffectId = effectId,
            LocationId = locationId,
            AngleIds = new List<string> { angleId },
            CauseHint = "本地原因",
            Weight = 10,
            Enabled = true
        };
    }

    internal static WorldLocation Location(string id, string angleId)
    {
        return new WorldLocation
        {
            Id = id,
            Name = id,
            NewsAngles = new List<WorldNewsAngle>
            {
                new()
                {
                    Id = angleId,
                    Description = angleId,
                    ImportanceMin = 1,
                    ImportanceMax = 5,
                    Tags = new List<string> { "daily" }
                }
            }
        };
    }
}
