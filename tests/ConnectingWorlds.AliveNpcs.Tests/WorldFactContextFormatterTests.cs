using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldFactContextFormatterTests
{
    [Fact]
    public void FormatLine_KeepsMarketEffectVisibleAfterSummaryTruncation()
    {
        var fact = new WorldFact
        {
            LocationName = "姜岛",
            Summary = new string('长', 260),
            Effect = new WorldEffectPlan
            {
                EffectId = "price:tv:spring_27",
                HandlerId = "price",
                Kind = EconomicEffectKinds.ShopDiscount,
                CategoryGroupId = "cooking",
                CategoryLabel = "烹饪品",
                Magnitude = 0.75,
                StartTotalDay = 27,
                DurationDays = 2
            }
        };
        fact.Normalize();

        string line = WorldFactContextFormatter.FormatLine(fact, 110);

        Assert.Contains("Market effect", line);
        Assert.Contains("烹饪品 shop price", line);
        Assert.Contains("0.75", line);
        Assert.DoesNotContain("市场影响", line);
        Assert.DoesNotContain("商店价", line);
    }

    [Fact]
    public void FormatLine_DoesNotExposeAttentionMetaEffectToNpcPrompt()
    {
        var fact = new WorldFact
        {
            LocationName = "格兰普尔顿",
            Summary = "镇上的集市今天提前开张。",
            Effect = new WorldEffectPlan
            {
                EffectId = "attention:tv:spring_27",
                HandlerId = "attention",
                Kind = "Attention",
                StartTotalDay = 27,
                DurationDays = 1
            }
        };
        fact.Normalize();

        string line = WorldFactContextFormatter.FormatLine(fact, 110);

        Assert.DoesNotContain("ContextBoost", line);
        Assert.DoesNotContain("attention", line);
    }
}
