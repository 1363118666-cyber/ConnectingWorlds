using System.Linq;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldFactTests
{
    [Fact]
    public void Normalize_ProjectsLegacyEconomicImpactAndCleansSpotlight()
    {
        var fact = new WorldFact
        {
            Id = "tv:day-1",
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
            SpotlightNpcName = " Leah ",
            SpotlightInterestTags = new List<string> { "art", "", "ART" }
        };

        fact.Normalize();

        Assert.NotNull(fact.Effect);
        Assert.Equal("price", fact.Effect!.HandlerId);
        Assert.NotNull(fact.EconomicImpact);
        Assert.Equal("Leah", fact.SpotlightNpcName);
        Assert.Equal(new[] { "art" }, fact.SpotlightInterestTags);
    }

    [Fact]
    public void Normalize_TrimsHeadline()
    {
        var fact = new WorldFact
        {
            Id = "tv:day-headline",
            Headline = "  姜岛餐饮临时降价  "
        };

        fact.Normalize();

        Assert.Equal("姜岛餐饮临时降价", fact.Headline);
    }

    [Fact]
    public void Normalize_DropsRetiredAttentionEffectFromOldSaves()
    {
        var fact = new WorldFact
        {
            Id = "tv:day-2",
            Effect = new WorldEffectPlan
            {
                EffectId = "attention:tv:day-2",
                HandlerId = "attention",
                BranchId = "attention_rumor",
                Kind = "Attention",
                StartTotalDay = 5,
                DurationDays = 1
            }
        };

        fact.Normalize();

        Assert.Null(fact.Effect);
        Assert.Null(fact.EconomicImpact);
    }

    [Fact]
    public void Normalize_DefaultsVisibilityToPublic()
    {
        var fact = new WorldFact { Id = "tv:public-default" };

        fact.Normalize();

        Assert.Equal(WorldFactVisibility.Public, fact.Visibility);
    }

    [Fact]
    public void Normalize_UnknownVisibilityBecomesPublic()
    {
        var fact = new WorldFact
        {
            Id = "tv:unknown-visibility",
            Visibility = (WorldFactVisibility)99
        };

        fact.Normalize();

        Assert.Equal(WorldFactVisibility.Public, fact.Visibility);
    }

    [Fact]
    public void PublicOnly_KeepsOnlyPublicFactsInOriginalOrder()
    {
        var publicFact = new WorldFact { Id = "public", Visibility = WorldFactVisibility.Public };
        var privateFact = new WorldFact { Id = "private", Visibility = WorldFactVisibility.ProgramOnly };

        WorldFact[] result = WorldFactVisibilityPolicy.PublicOnly(new[] { publicFact, privateFact }).ToArray();

        Assert.Equal(new[] { "public" }, result.Select(fact => fact.Id));
    }
}
