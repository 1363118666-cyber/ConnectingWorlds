using System.Collections.Generic;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotteryLocalizationTests
{
    private static readonly IReadOnlyList<LotteryNpcCandidate> NpcCandidates = new List<LotteryNpcCandidate>
    {
        new("Abigail", "Abigail"),
        new("Alex", "Alex")
    };

    [Fact]
    public void NewLotteryResultStoresStableWheelAndPrizeIdsInsteadOfChineseFacts()
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 80, prizeRoll: 1500, npcRoll: 0);

        string json = JsonSerializer.Serialize(result);

        Assert.Equal(LotteryWheelIds.PercentageWealth, result.WheelId);
        Assert.Equal(LotteryPrizeTierIds.Fourth, result.PrizeTierId);
        Assert.Contains("\"WheelId\":\"percentage_wealth\"", json);
        Assert.Contains("\"PrizeTierId\":\"fourth\"", json);
        Assert.DoesNotContain("星辉财富轮", json);
        Assert.DoesNotContain("四等奖", json);
    }

    [Fact]
    public void LegacyChineseWheelAndPrizeNamesMigrateOnNormalize()
    {
        LotteryResult legacy = JsonSerializer.Deserialize<LotteryResult>(
            "{\"WinnerKind\":\"Player\",\"WinnerDisplayName\":\"Player\",\"DrawType\":\"Percentage\",\"WheelName\":\"星辉财富轮\",\"PrizeTier\":\"四等奖\",\"AwardAmount\":123,\"PercentageNumerator\":1,\"PercentageDenominator\":100}")!;

        legacy.Normalize();

        Assert.Equal(LotteryWheelIds.PercentageWealth, legacy.WheelId);
        Assert.Equal(LotteryPrizeTierIds.Fourth, legacy.PrizeTierId);
        Assert.Equal("星辉财富轮", legacy.WheelName);
        Assert.Equal("四等奖", legacy.PrizeTier);
    }

    [Fact]
    public void DisplayTextUsesEnglishTemplatesAndKeepsExactFacts()
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 80, prizeRoll: 1500, npcRoll: 0);
        WorldChannelText text = TestLocalization.Create("en");

        string display = LotteryPromptPolicy.BuildDisplayText(result, text);

        Assert.Contains("Lucky audience", display);
        Assert.Contains("Starlight Fortune Wheel", display);
        Assert.Contains("Fourth Prize", display);
        Assert.Contains("1%", display);
        Assert.Contains("123 G", display);
        Assert.DoesNotContain("星辉财富轮", display);
        Assert.DoesNotContain("四等奖", display);
    }

    [Fact]
    public void NoAiFallbackUsesEnglishTemplatesAndKeepsExactFacts()
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 80, prizeRoll: 1500, npcRoll: 0);
        WorldChannelText text = TestLocalization.Create("en");

        string body = LotteryPromptPolicy.BuildFallbackBody(result, text);

        Assert.Contains("Da Fei Yu", body);
        Assert.Contains("Ferngill Republic", body);
        Assert.Contains("Starlight Fortune Wheel", body);
        Assert.Contains("Fourth Prize", body);
        Assert.Contains("1%", body);
        Assert.Contains("123 G", body);
        Assert.DoesNotContain("大肥鱼", body);
        Assert.DoesNotContain("星辉财富轮", body);
        Assert.DoesNotContain("四等奖", body);
    }

    [Fact]
    public void ChineseDisplayAndFallbackStillUseChineseTemplates()
    {
        LotteryResult result = Roll(winnerRoll: 0, drawRoll: 0, prizeRoll: 35, npcRoll: 0);
        WorldChannelText text = TestLocalization.Create("zh");

        string display = LotteryPromptPolicy.BuildDisplayText(result, text);
        string body = LotteryPromptPolicy.BuildFallbackBody(result, text);

        Assert.Contains("幸运观众", display);
        Assert.Contains("金穗定额轮", display);
        Assert.Contains("四等奖", display);
        Assert.Contains("1,000 G", display);
        Assert.Contains("大肥鱼", body);
        Assert.Contains("四等奖", body);
    }

    private static LotteryResult Roll(int winnerRoll, int drawRoll, int prizeRoll, int npcRoll)
    {
        return LotteryPrizeRoller.Roll(
            winnerRoll,
            drawRoll,
            prizeRoll,
            npcRoll,
            playerName: "Player",
            npcCandidates: NpcCandidates,
            playerMoney: 12345,
            settlementId: "lottery:tv:world_news_1_spring_4");
    }
}
