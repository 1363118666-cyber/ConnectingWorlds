using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsEffectSelectorTests
{
    [Fact]
    public void Select_ExcludesBranchesFromOtherLocations()
    {
        WorldLocation desert = Location("calico_desert", "desert_oasis_supply");
        var branches = new List<WorldEffectBranch>
        {
            Branch("port_fish", "fern_islands", "fern_fishing", "fish"),
            Branch("desert_crops", "calico_desert", "desert_oasis_supply", "crops"),
            AttentionBranch()
        };

        NewsEffectChoice? choice = NewsEffectSelector.Select(CreateContext(desert, branches, null));

        Assert.NotNull(choice);
        Assert.Equal("desert_crops", choice!.Branch!.Id);
        Assert.Equal("desert_oasis_supply", choice.Angle?.Id);
    }

    [Fact]
    public void Select_ReturnsStoryWithoutEffectWhenNoPriceBranchIsEligible()
    {
        WorldLocation desert = Location("calico_desert", "desert_oasis_supply");
        var branches = new List<WorldEffectBranch>
        {
            Branch("desert_crops", "calico_desert", "desert_oasis_supply", "crops", importanceMin: 3),
            AttentionBranch()
        };

        NewsEffectChoice? choice = NewsEffectSelector.Select(CreateContext(desert, branches, null));

        Assert.NotNull(choice);
        Assert.Null(choice!.Branch);
        Assert.Null(choice.Effect);
        Assert.Equal("desert_oasis_supply", choice.Angle?.Id);
    }

    [Fact]
    public void Select_ReturnsStoryWithoutEffectWhenActiveEffectCapBlocksPrice()
    {
        WorldLocation desert = Location("calico_desert", "desert_oasis_supply");
        var branches = new List<WorldEffectBranch>
        {
            Branch("desert_crops", "calico_desert", "desert_oasis_supply", "crops", importanceMin: 3),
            AttentionBranch()
        };
        WorldEffectSelectionContext context = CreateContext(desert, branches, null);
        context.Importance = 3;
        context.ActivePriceCount = context.Economy.MaxActiveEffects;

        NewsEffectChoice? choice = NewsEffectSelector.Select(context);

        Assert.NotNull(choice);
        Assert.Null(choice!.Branch);
        Assert.Null(choice.Effect);
        Assert.Equal("desert_oasis_supply", choice.Angle?.Id);
    }

    [Fact]
    public void Select_ForceEconomicEffectsUsesPriceDespiteCooldownAndActiveCap()
    {
        WorldLocation desert = Location("calico_desert", "desert_oasis_supply");
        var branches = new List<WorldEffectBranch>
        {
            Branch("desert_crops", "calico_desert", "desert_oasis_supply", "crops", importanceMin: 3),
            AttentionBranch()
        };
        WorldEffectSelectionContext context = CreateContext(desert, branches, null);
        context.Importance = 3;
        context.ForceEconomicEffects = true;
        context.ActivePriceCount = context.Economy.MaxActiveEffects;
        context.History = new[]
        {
            new EconomicImpact
            {
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops",
                StartTotalDay = context.StartTotalDay - 1,
                DurationDays = 3
            }
        };

        NewsEffectChoice? choice = NewsEffectSelector.Select(context);

        Assert.NotNull(choice);
        Assert.Equal("desert_crops", choice!.Branch!.Id);
        Assert.Equal("price", choice.Effect!.HandlerId);
    }

    [Fact]
    public void Select_RequiresCompatibleFollowUpTagsForParentFacts()
    {
        WorldLocation fern = Location("fern_islands", "fern_fishing");
        WorldEffectBranch fishBranch = Branch("fish_followup", "fern_islands", "fern_fishing", "fish");
        fishBranch.SupportsFollowUp = true;
        fishBranch.FollowUpTags = new List<string> { "fish_shortage" };
        var branches = new List<WorldEffectBranch>
        {
            fishBranch,
            AttentionBranch()
        };

        NewsEffectChoice? choice = NewsEffectSelector.Select(CreateContext(
            fern,
            branches,
            new List<string> { "fish_shortage", "trade" }));

        Assert.NotNull(choice);
        Assert.Equal("fish_followup", choice!.Branch!.Id);
    }

    private static WorldEffectSelectionContext CreateContext(
        WorldLocation location,
        IReadOnlyList<WorldEffectBranch> branches,
        IReadOnlyList<string>? parentTags)
    {
        var registry = new WorldEffectRegistry();
        registry.Register(new PriceEffectHandler(TestLocalization.Create("en")));
        return new WorldEffectSelectionContext
        {
            Branches = branches,
            Registry = registry,
            Location = location,
            Importance = 2,
            ParentTags = parentTags,
            RecentAngleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            FactId = "tv:test",
            StartTotalDay = 10,
            History = Array.Empty<EconomicImpact>(),
            ActivePriceCount = 0,
            Economy = EconomyEffectConfig.CreateDefault(),
            IsKindAvailable = _ => true,
            Random = new ConstantRandom(0)
        };
    }

    private static WorldEffectBranch Branch(
        string id,
        string locationId,
        string angleId,
        string category,
        int importanceMin = 1)
    {
        return new WorldEffectBranch
        {
            Id = id,
            HandlerId = "price",
            Kind = EconomicEffectKinds.SellBonus,
            CategoryGroupId = category,
            LocationIds = new List<string> { locationId },
            AngleIds = new List<string> { angleId },
            CauseTags = new List<string> { category, "demand" },
            InterestTags = new List<string> { category },
            ImportanceMin = importanceMin,
            ImportanceMax = 5,
            SupportsFollowUp = true
        };
    }

    private static WorldEffectBranch AttentionBranch()
    {
        return new WorldEffectBranch
        {
            Id = "attention_rumor",
            HandlerId = "attention",
            Kind = "Attention",
            ImportanceMin = 1,
            ImportanceMax = 5,
            SupportsFollowUp = true,
            IsFallback = true,
            Weight = 1
        };
    }

    private static WorldLocation Location(string id, string angleId)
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

    private sealed class ConstantRandom : Random
    {
        private readonly int Value;

        public ConstantRandom(int value)
        {
            this.Value = value;
        }

        public override int Next(int minValue, int maxValue)
        {
            return Math.Clamp(this.Value, minValue, Math.Max(minValue, maxValue - 1));
        }

        public override int Next(int maxValue)
        {
            return this.Next(0, maxValue);
        }

        public override double NextDouble()
        {
            return 0.0;
        }
    }
}
