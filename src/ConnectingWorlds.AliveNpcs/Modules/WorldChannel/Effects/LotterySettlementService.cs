using System;
using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class LotterySettlementService
{
    public static bool SettleIfNeeded(
        TvEpisode episode,
        ISet<string> settledIds,
        Func<long> readPlayerMoney,
        Action<long> addPlayerMoney)
    {
        LotteryResult? lottery = episode.Effect?.Lottery;
        if (lottery is null || settledIds is null)
            return false;

        lottery.Normalize();
        string settlementId = string.IsNullOrWhiteSpace(lottery.SettlementId)
            ? $"lottery:{episode.Id}"
            : lottery.SettlementId;
        if (string.IsNullOrWhiteSpace(settlementId) || settledIds.Contains(settlementId))
            return false;

        long money = Math.Max(0, readPlayerMoney());
        if (lottery.WealthBase <= 0)
            lottery.WealthBase = money;

        settledIds.Add(settlementId);
        lottery.SettlementId = settlementId;
        lottery.AppliedToPlayer = lottery.WinnerIsPlayer;
        if (lottery.WinnerIsPlayer && lottery.AwardAmount > 0)
            addPlayerMoney(lottery.AwardAmount);
        return true;
    }
}
