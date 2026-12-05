using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsDistributionRoutingTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Route_HighImportanceIsPublicStandard(int importance)
    {
        NewsDistributionRoute route = NewsDistributionPolicy.Route(importance, null, hasTargetedAudience: true);

        Assert.Equal(NewsReach.Public, route.Reach);
        Assert.Equal(NewsLayout.Standard, route.Layout);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Route_LowOrMediumImportanceWithAudienceIsTargeted(int importance)
    {
        NewsDistributionRoute route = NewsDistributionPolicy.Route(importance, null, hasTargetedAudience: true);

        Assert.Equal(NewsReach.Targeted, route.Reach);
        Assert.Equal(NewsLayout.Standard, route.Layout);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Route_LowOrMediumImportanceWithoutAudienceIsPublicBrief(int importance)
    {
        NewsDistributionRoute route = NewsDistributionPolicy.Route(importance, null, hasTargetedAudience: false);

        Assert.Equal(NewsReach.Public, route.Reach);
        Assert.Equal(NewsLayout.Brief, route.Layout);
    }

    [Fact]
    public void Route_LotteryIsAlwaysPublicStandard()
    {
        var effect = new WorldEffectPlan
        {
            HandlerId = "lottery",
            Kind = LotteryEffectKinds.LuckyAudience,
            Lottery = new LotteryResult { WinnerInternalName = "Abigail" }
        };

        NewsDistributionRoute route = NewsDistributionPolicy.Route(1, effect, hasTargetedAudience: true);

        Assert.Equal(NewsReach.Public, route.Reach);
        Assert.Equal(NewsLayout.Standard, route.Layout);
    }

    [Fact]
    public void Route_PriceEffectDoesNotForcePublic()
    {
        var effect = new WorldEffectPlan
        {
            HandlerId = "price",
            Kind = EconomicEffectKinds.ShopDiscount
        };

        NewsDistributionRoute route = NewsDistributionPolicy.Route(2, effect, hasTargetedAudience: true);

        Assert.Equal(NewsReach.Targeted, route.Reach);
        Assert.Equal(NewsLayout.Standard, route.Layout);
    }
}