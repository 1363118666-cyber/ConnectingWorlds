using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class LotteryPrizeRoller
{
    public static LotteryResult Roll(
        int winnerRoll,
        int drawRoll,
        int prizeRoll,
        int npcRoll,
        string playerName,
        IReadOnlyList<LotteryNpcCandidate> npcCandidates,
        long playerMoney,
        string settlementId)
    {
        IReadOnlyList<LotteryNpcCandidate> candidates = npcCandidates ?? Array.Empty<LotteryNpcCandidate>();
        string safePlayerName = (playerName ?? "").Trim();
        long safeMoney = Math.Max(0, playerMoney);

        bool playerWins = winnerRoll < 75 || candidates.Count == 0;
        LotteryNpcCandidate? npc = playerWins
            ? null
            : candidates[Math.Clamp(npcRoll, 0, candidates.Count - 1)];

        bool percentageWheel = drawRoll >= 80;
        var result = new LotteryResult
        {
            WinnerKind = playerWins ? LotteryWinnerKinds.Player : LotteryWinnerKinds.Npc,
            WinnerInternalName = playerWins ? "" : (npc?.InternalName ?? ""),
            WinnerDisplayName = playerWins ? safePlayerName : (npc?.DisplayName ?? npc?.InternalName ?? ""),
            DrawType = percentageWheel ? LotteryDrawTypes.Percentage : LotteryDrawTypes.Fixed,
            WheelId = percentageWheel ? LotteryWheelIds.PercentageWealth : LotteryWheelIds.FixedAmount,
            WealthBase = safeMoney,
            SettlementId = (settlementId ?? "").Trim()
        };

        if (percentageWheel)
            ApplyPercentagePrize(result, Math.Clamp(prizeRoll, 0, 1660));
        else
            ApplyFixedPrize(result, Math.Clamp(prizeRoll, 0, 99));

        result.Normalize();
        return result;
    }

    private static void ApplyFixedPrize(LotteryResult result, int roll)
    {
        (long amount, string tierId) = roll switch
        {
            < 10 => (0L, LotteryPrizeTierIds.Consolation),
            < 35 => (100L, LotteryPrizeTierIds.Fifth),
            < 65 => (1_000L, LotteryPrizeTierIds.Fourth),
            < 85 => (5_000L, LotteryPrizeTierIds.Third),
            < 95 => (10_000L, LotteryPrizeTierIds.Second),
            _ => (50_000L, LotteryPrizeTierIds.First)
        };

        result.AwardAmount = amount;
        result.PrizeTierId = tierId;
        result.PercentageNumerator = 0;
        result.PercentageDenominator = 0;
    }

    private static void ApplyPercentagePrize(LotteryResult result, int roll)
    {
        (int numerator, int denominator, string tierId) = roll switch
        {
            < 1000 => (1, 1000, LotteryPrizeTierIds.Consolation),
            < 1500 => (1, 500, LotteryPrizeTierIds.Fifth),
            < 1600 => (1, 100, LotteryPrizeTierIds.Fourth),
            < 1650 => (1, 50, LotteryPrizeTierIds.Third),
            < 1660 => (1, 10, LotteryPrizeTierIds.First),
            _ => (1, 1, LotteryPrizeTierIds.Grand)
        };

        result.PercentageNumerator = numerator;
        result.PercentageDenominator = denominator;
        result.AwardAmount = result.WealthBase * numerator / denominator;
        result.PrizeTierId = tierId;
    }
}
