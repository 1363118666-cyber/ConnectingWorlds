using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class PlayerFallbackLocalizationTests
{
    [Fact]
    public void NoAiFallbackHeadlineAndBodyUseCurrentLanguage()
    {
        WorldChannelText text = TestLocalization.Create("en");
        var plan = new WorldEffectPlan
        {
            HandlerId = "price",
            Kind = EconomicEffectKinds.SellBonus,
            CategoryGroupId = "crops",
            CategoryLabel = "农作物",
            Magnitude = 1.5,
            DurationDays = 2,
            StartTotalDay = 10
        };
        plan.Normalize();

        string headline = TvFallbackText.BuildHeadline("Zuzu City", plan, text);
        string body = TvFallbackText.BuildBody("Zuzu City", plan, text);

        Assert.Contains("Zuzu City", headline);
        Assert.Contains("Crops", headline);
        Assert.Contains("sale price", headline);
        Assert.Contains("The signal from Zuzu City", body);
        Assert.Contains("Crops", body);
        Assert.DoesNotContain("农作物", headline);
        Assert.DoesNotContain("出售价", headline);
        Assert.DoesNotContain("今天来自", body);
    }

    [Fact]
    public void WorldFactTitleUsesLocalizedProgramFallback()
    {
        WorldChannelText text = TestLocalization.Create("en");

        string title = WorldFactText.BuildTitle("", "Zuzu City", text);

        Assert.Equal("World News · Zuzu City", title);
        Assert.DoesNotContain("世界新闻", title);
    }

    [Fact]
    public void PriceHudDirectionAndCategoryUseLocalizedText()
    {
        WorldChannelText text = TestLocalization.Create("en");

        Assert.Equal("sale price", text.Direction(EconomicEffectKinds.SellBonus));
        Assert.Equal("shop price", text.Direction(EconomicEffectKinds.ShopDiscount));
        Assert.Equal("Crops", text.Category("crops", "农作物"));
        Assert.Equal("Fish", text.Category("fish", "鱼类"));
    }

    [Fact]
    public void EnglishAndChineseLocalizationDoNotChangePriceRollFacts()
    {
        WorldEffectPlan english = PlanPrice("en");
        WorldEffectPlan chinese = PlanPrice("zh");

        Assert.Equal(english.Kind, chinese.Kind);
        Assert.Equal(english.CategoryGroupId, chinese.CategoryGroupId);
        Assert.Equal(english.Magnitude, chinese.Magnitude);
        Assert.Equal(english.DurationDays, chinese.DurationDays);
        Assert.Equal(english.StartTotalDay, chinese.StartTotalDay);
        Assert.Equal(english.EndTotalDay, chinese.EndTotalDay);
        Assert.NotEqual(english.DisplayText, chinese.DisplayText);
    }

    private static WorldEffectPlan PlanPrice(string language)
    {
        var handler = new PriceEffectHandler(TestLocalization.Create(language));
        var context = new WorldEffectPlanContext
        {
            Branch = new WorldEffectBranch
            {
                Id = "test_crops",
                HandlerId = "price",
                Kind = EconomicEffectKinds.SellBonus,
                CategoryGroupId = "crops"
            },
            Importance = 3,
            StartTotalDay = 10,
            FactId = "tv:test",
            Economy = EconomyEffectConfig.CreateDefault(),
            IsKindAvailable = _ => true,
            Random = new ConstantRandom(2)
        };
        context.Branch.Normalize();

        WorldEffectPlan? plan = handler.TryPlan(context);
        return Assert.IsType<WorldEffectPlan>(plan);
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
