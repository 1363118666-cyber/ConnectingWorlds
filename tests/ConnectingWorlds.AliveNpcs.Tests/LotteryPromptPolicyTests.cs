using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotteryPromptPolicyTests
{
    [Fact]
    public void BuildFacts_IncludesWinnerWheelTierAmountPercentageAndSponsor()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "阿星",
            DrawType = LotteryDrawTypes.Percentage,
            WheelName = "星辉财富轮",
            PrizeTier = "四等奖",
            AwardAmount = 123,
            PercentageNumerator = 1,
            PercentageDenominator = 100
        };

        string text = LotteryPromptPolicy.BuildFacts(result, TestLocalization.Create("zh"));

        Assert.Contains("阿星", text);
        Assert.Contains("星辉财富轮", text);
        Assert.Contains("四等奖", text);
        Assert.Contains("1%", text);
        Assert.Contains("1/100", text);
        Assert.Contains("123 G", text);
        Assert.Contains("芬吉尔共和国政府和祖祖城金融公司独家赞助", text);
    }

    [Fact]
    public void BuildInstruction_RepeatsExactResultForTheIntro()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "阿星",
            DrawType = LotteryDrawTypes.Percentage,
            WheelName = "星辉财富轮",
            PrizeTier = "四等奖",
            AwardAmount = 123,
            PercentageNumerator = 1,
            PercentageDenominator = 100
        };

        string text = LotteryPromptPolicy.BuildInstruction(result, TestLocalization.Create("zh"));

        Assert.Contains("阿星", text);
        Assert.Contains("星辉财富轮", text);
        Assert.Contains("四等奖", text);
        Assert.Contains("1%", text);
        Assert.Contains("123 G", text);
        Assert.Contains("Zuzu City", text);
        Assert.Contains("百分比轮盘", text);
    }

    [Fact]
    public void BuildInstruction_FixedWheelIdentifiesFixedAmountWheel()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "阿星",
            DrawType = LotteryDrawTypes.Fixed,
            WheelName = "金穗定额轮",
            PrizeTier = "二等奖",
            AwardAmount = 10000
        };

        string text = LotteryPromptPolicy.BuildInstruction(result, TestLocalization.Create("zh"));

        Assert.Contains("固定金额轮盘", text);
        Assert.Contains("10,000 G", text);
    }

    [Fact]
    public void BuildFacts_UsesEnglishPromptLabelsWhilePreservingLocalizedFacts()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "阿星",
            DrawType = LotteryDrawTypes.Fixed,
            WheelName = "金穗定额轮",
            PrizeTier = "二等奖",
            AwardAmount = 10000
        };

        string text = LotteryPromptPolicy.BuildFacts(result, TestLocalization.Create("zh"));

        Assert.Contains("Lucky audience:", text);
        Assert.Contains("Wheel:", text);
        Assert.Contains("Prize tier:", text);
        Assert.Contains("Sponsor:", text);
        Assert.Contains("阿星", text);
        Assert.Contains("金穗定额轮", text);
        Assert.Contains("二等奖", text);
    }
    [Fact]
    public void BuildInstruction_PresentsSponsorAsAFactWithoutDuplicatingTheEnglishPhrase()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "Alex",
            DrawType = LotteryDrawTypes.Fixed,
            WheelName = "Gold Grain Fixed Wheel",
            PrizeTier = "Second Prize",
            AwardAmount = 10000
        };

        string text = LotteryPromptPolicy.BuildInstruction(result, TestLocalization.Create("en"));

        Assert.Contains("Sponsor fact:", text);
        Assert.Contains("exclusively sponsored by the Ferngill Republic government and Zuzu City Financial Company", text);
        Assert.DoesNotContain("sponsored by exclusively sponsored by", text);
    }
    [Fact]
    public void BuildFacts_NpcWinnerMakesPlayerNoPrizeExplicit()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Npc,
            WinnerDisplayName = "阿比盖尔",
            DrawType = LotteryDrawTypes.Fixed,
            WheelName = "金穗定额轮",
            PrizeTier = "三等奖",
            AwardAmount = 5000
        };

        string text = LotteryPromptPolicy.BuildFacts(result, TestLocalization.Create("zh"));

        Assert.Contains("阿比盖尔", text);
        Assert.Contains("player received no prize", text);
        Assert.DoesNotContain("玩家本次没有获得奖金", text);
    }

    [Fact]
    public void BuildFacts_NpcPercentageWinnerDoesNotExposePlayerWallet()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Npc,
            WinnerDisplayName = "阿比盖尔",
            DrawType = LotteryDrawTypes.Percentage,
            WheelName = "星辉财富轮",
            PrizeTier = "四等奖",
            AwardAmount = 123,
            PercentageNumerator = 1,
            PercentageDenominator = 100,
            WealthBase = 12345
        };

        string text = LotteryPromptPolicy.BuildFacts(result, TestLocalization.Create("zh"));

        Assert.Contains("1%", text);
        Assert.Contains("123 G", text);
        Assert.DoesNotContain("12,345 G", text);
        Assert.DoesNotContain("玩家钱包", text);
    }

    [Fact]
    public void BuildDisplayText_NpcPercentageWinnerDoesNotCallItPlayerWallet()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Npc,
            WinnerDisplayName = "阿比盖尔",
            DrawType = LotteryDrawTypes.Percentage,
            WheelName = "星辉财富轮",
            PrizeTier = "四等奖",
            AwardAmount = 123,
            PercentageNumerator = 1,
            PercentageDenominator = 100,
            WealthBase = 12345
        };

        string text = LotteryPromptPolicy.BuildDisplayText(result, TestLocalization.Create("zh"));

        Assert.Contains("1%", text);
        Assert.Contains("123 G", text);
        Assert.DoesNotContain("钱包", text);
        Assert.DoesNotContain("12,345 G", text);
    }

    [Fact]
    public void BuildFallbackBody_ForPlayerIncludesSponsorWinnerWheelTierAmountAndPercentage()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Player,
            WinnerDisplayName = "阿星",
            DrawType = LotteryDrawTypes.Percentage,
            WheelName = "星辉财富轮",
            PrizeTier = "四等奖",
            AwardAmount = 123,
            PercentageNumerator = 1,
            PercentageDenominator = 100,
            WealthBase = 12345
        };

        string text = LotteryPromptPolicy.BuildFallbackBody(result, TestLocalization.Create("zh"));

        Assert.Contains("大肥鱼主持", text);
        Assert.Contains("芬吉尔共和国政府和祖祖城金融公司独家赞助", text);
        Assert.Contains("阿星", text);
        Assert.Contains("星辉财富轮", text);
        Assert.Contains("四等奖", text);
        Assert.Contains("1%", text);
        Assert.Contains("123 G", text);
        Assert.Contains("已经在节目生成时结算", text);
    }

    [Fact]
    public void BuildFallbackBody_ForNpcSaysPlayerDidNotWin()
    {
        LotteryResult result = new()
        {
            WinnerKind = LotteryWinnerKinds.Npc,
            WinnerDisplayName = "阿比盖尔",
            DrawType = LotteryDrawTypes.Fixed,
            WheelName = "金穗定额轮",
            PrizeTier = "三等奖",
            AwardAmount = 5000
        };

        string text = LotteryPromptPolicy.BuildFallbackBody(result, TestLocalization.Create("zh"));

        Assert.Contains("阿比盖尔", text);
        Assert.Contains("玩家本次没有获得奖金", text);
        Assert.DoesNotContain("已经结算给玩家", text);
    }
}
