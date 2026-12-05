using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotterySettlementServiceTests
{
    [Fact]
    public void SettleIfNeeded_PlayerWinnerAddsAwardExactlyOnce()
    {
        TvEpisode episode = Episode(LotteryWinnerKinds.Player, awardAmount: 250);
        HashSet<string> settledIds = new();
        long money = 1000;

        bool first = LotterySettlementService.SettleIfNeeded(
            episode,
            settledIds,
            () => money,
            amount => money += amount);
        bool second = LotterySettlementService.SettleIfNeeded(
            episode,
            settledIds,
            () => money,
            amount => money += amount);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(1250, money);
        Assert.True(episode.Effect!.Lottery!.AppliedToPlayer);
        Assert.Contains("lottery:tv:world_news_1_spring_4", settledIds);
    }

    [Fact]
    public void SettleIfNeeded_NpcWinnerNeverAddsPlayerMoney()
    {
        TvEpisode episode = Episode(LotteryWinnerKinds.Npc, awardAmount: 500);
        HashSet<string> settledIds = new();
        long money = 1000;

        bool changed = LotterySettlementService.SettleIfNeeded(
            episode,
            settledIds,
            () => money,
            amount => money += amount);

        Assert.True(changed);
        Assert.Equal(1000, money);
        Assert.False(episode.Effect!.Lottery!.AppliedToPlayer);
        Assert.Contains("lottery:tv:world_news_1_spring_4", settledIds);
    }

    private static TvEpisode Episode(string winnerKind, long awardAmount)
    {
        return new TvEpisode
        {
            Id = "world_news_1_spring_4",
            Effect = new WorldEffectPlan
            {
                EffectId = "lottery:tv:world_news_1_spring_4",
                HandlerId = "lottery",
                Kind = "LuckyAudience",
                Lottery = new LotteryResult
                {
                    WinnerKind = winnerKind,
                    WinnerDisplayName = winnerKind == LotteryWinnerKinds.Player ? "阿星" : "阿比盖尔",
                    DrawType = LotteryDrawTypes.Fixed,
                    WheelName = "金穗定额轮",
                    PrizeTier = "三等奖",
                    AwardAmount = awardAmount,
                    SettlementId = "lottery:tv:world_news_1_spring_4"
                }
            }
        };
    }
}
