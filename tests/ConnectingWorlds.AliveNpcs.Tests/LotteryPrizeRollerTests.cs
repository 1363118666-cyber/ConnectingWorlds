using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotteryPrizeRollerTests
{
    private static readonly IReadOnlyList<LotteryNpcCandidate> NpcCandidates = new List<LotteryNpcCandidate>
    {
        new("Abigail", "阿比盖尔"),
        new("Alex", "亚历克斯")
    };

    [Fact]
    public void Roll_PlayerWinsFixedWheel_RecordsPlayerPrizeAndWheel()
    {
        LotteryResult result = Roll(winnerRoll: 74, drawRoll: 0, prizeRoll: 0, npcRoll: 0);

        Assert.Equal(LotteryWinnerKinds.Player, result.WinnerKind);
        Assert.Equal("阿星", result.WinnerDisplayName);
        Assert.Equal(LotteryDrawTypes.Fixed, result.DrawType);
        Assert.Equal(LotteryWheelIds.FixedAmount, result.WheelId);
        Assert.Equal(LotteryPrizeTierIds.Consolation, result.PrizeTierId);
        Assert.Equal("", result.WheelName);
        Assert.Equal("", result.PrizeTier);
        Assert.Equal(0, result.AwardAmount);
        Assert.Equal("lottery:tv:world_news_1_spring_4", result.SettlementId);
    }

    [Fact]
    public void Roll_UsesPlayerAndNpcWinnerBoundaryAtSeventyFivePercent()
    {
        LotteryResult player = Roll(winnerRoll: 74, drawRoll: 0, prizeRoll: 0, npcRoll: 0);
        LotteryResult npc = Roll(winnerRoll: 75, drawRoll: 0, prizeRoll: 0, npcRoll: 1);

        Assert.Equal(LotteryWinnerKinds.Player, player.WinnerKind);
        Assert.Equal(LotteryWinnerKinds.Npc, npc.WinnerKind);
        Assert.Equal("Alex", npc.WinnerInternalName);
        Assert.Equal("亚历克斯", npc.WinnerDisplayName);
    }

    [Theory]
    [InlineData(79, LotteryDrawTypes.Fixed, LotteryWheelIds.FixedAmount)]
    [InlineData(80, LotteryDrawTypes.Percentage, LotteryWheelIds.PercentageWealth)]
    public void Roll_UsesEightyPercentDrawTypeBoundary(int drawRoll, string expectedType, string expectedWheelId)
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: drawRoll, prizeRoll: 0, npcRoll: 0);

        Assert.Equal(expectedType, result.DrawType);
        Assert.Equal(expectedWheelId, result.WheelId);
    }

    [Theory]
    [InlineData(0, 0, LotteryPrizeTierIds.Consolation)]
    [InlineData(9, 0, LotteryPrizeTierIds.Consolation)]
    [InlineData(10, 100, LotteryPrizeTierIds.Fifth)]
    [InlineData(34, 100, LotteryPrizeTierIds.Fifth)]
    [InlineData(35, 1000, LotteryPrizeTierIds.Fourth)]
    [InlineData(64, 1000, LotteryPrizeTierIds.Fourth)]
    [InlineData(65, 5000, LotteryPrizeTierIds.Third)]
    [InlineData(84, 5000, LotteryPrizeTierIds.Third)]
    [InlineData(85, 10000, LotteryPrizeTierIds.Second)]
    [InlineData(94, 10000, LotteryPrizeTierIds.Second)]
    [InlineData(95, 50000, LotteryPrizeTierIds.First)]
    [InlineData(99, 50000, LotteryPrizeTierIds.First)]
    public void Roll_FixedWheel_UsesExactPrizeWeights(int prizeRoll, long expectedAmount, string expectedTierId)
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 0, prizeRoll: prizeRoll, npcRoll: 0);

        Assert.Equal(expectedAmount, result.AwardAmount);
        Assert.Equal(expectedTierId, result.PrizeTierId);
        Assert.Equal(0, result.PercentageNumerator);
        Assert.Equal(0, result.PercentageDenominator);
    }

    [Theory]
    [InlineData(0, 1, 1000, 12, LotteryPrizeTierIds.Consolation)]
    [InlineData(999, 1, 1000, 12, LotteryPrizeTierIds.Consolation)]
    [InlineData(1000, 1, 500, 24, LotteryPrizeTierIds.Fifth)]
    [InlineData(1499, 1, 500, 24, LotteryPrizeTierIds.Fifth)]
    [InlineData(1500, 1, 100, 123, LotteryPrizeTierIds.Fourth)]
    [InlineData(1599, 1, 100, 123, LotteryPrizeTierIds.Fourth)]
    [InlineData(1600, 1, 50, 246, LotteryPrizeTierIds.Third)]
    [InlineData(1649, 1, 50, 246, LotteryPrizeTierIds.Third)]
    [InlineData(1650, 1, 10, 1234, LotteryPrizeTierIds.First)]
    [InlineData(1659, 1, 10, 1234, LotteryPrizeTierIds.First)]
    [InlineData(1660, 1, 1, 12345, LotteryPrizeTierIds.Grand)]
    public void Roll_PercentageWheel_UsesExactWeightsAndFloorsAward(
        int prizeRoll,
        int expectedNumerator,
        int expectedDenominator,
        long expectedAmount,
        string expectedTierId)
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 80, prizeRoll: prizeRoll, npcRoll: 0);

        Assert.Equal(expectedNumerator, result.PercentageNumerator);
        Assert.Equal(expectedDenominator, result.PercentageDenominator);
        Assert.Equal(expectedAmount, result.AwardAmount);
        Assert.Equal(expectedTierId, result.PrizeTierId);
    }

    [Fact]
    public void Roll_NpcWinnerRecordsPrizeWithoutReplacingPlayerName()
    {
        LotteryResult result = Roll(winnerRoll: 75, drawRoll: 80, prizeRoll: 1500, npcRoll: 0);

        Assert.Equal(LotteryWinnerKinds.Npc, result.WinnerKind);
        Assert.Equal("Abigail", result.WinnerInternalName);
        Assert.Equal("阿比盖尔", result.WinnerDisplayName);
        Assert.Equal(1, result.PercentageNumerator);
        Assert.Equal(100, result.PercentageDenominator);
        Assert.Equal(123, result.AwardAmount);
    }

    private static LotteryResult Roll(int winnerRoll, int drawRoll, int prizeRoll, int npcRoll)
    {
        return LotteryPrizeRoller.Roll(
            winnerRoll,
            drawRoll,
            prizeRoll,
            npcRoll,
            playerName: "阿星",
            npcCandidates: NpcCandidates,
            playerMoney: 12345,
            settlementId: "lottery:tv:world_news_1_spring_4");
    }
}
