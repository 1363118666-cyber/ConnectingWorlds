using System;
using System.Collections.Generic;
using System.Globalization;

namespace ConnectingWorlds.AliveNpcs.Shared.Effects;

internal static class LotteryWinnerKinds
{
    public const string Player = "Player";
    public const string Npc = "Npc";
}

internal static class LotteryDrawTypes
{
    public const string Fixed = "Fixed";
    public const string Percentage = "Percentage";
}

internal static class LotteryWheelIds
{
    public const string FixedAmount = "fixed_amount";
    public const string PercentageWealth = "percentage_wealth";
}

internal static class LotteryPrizeTierIds
{
    public const string Consolation = "consolation";
    public const string Fifth = "fifth";
    public const string Fourth = "fourth";
    public const string Third = "third";
    public const string Second = "second";
    public const string First = "first";
    public const string Grand = "grand";
}

internal static class LotteryEffectKinds
{
    public const string LuckyAudience = "LuckyAudience";
}

internal sealed record LotteryNpcCandidate(string InternalName, string DisplayName);

internal sealed class LotteryResult
{
    public string WinnerKind { get; set; } = LotteryWinnerKinds.Player;
    public string WinnerInternalName { get; set; } = "";
    public string WinnerDisplayName { get; set; } = "";
    public string DrawType { get; set; } = LotteryDrawTypes.Fixed;
    public string WheelId { get; set; } = "";
    public string PrizeTierId { get; set; } = "";
    /// <summary>Legacy display snapshot from saves made before stable wheel IDs.</summary>
    public string WheelName { get; set; } = "";
    /// <summary>Legacy display snapshot from saves made before stable prize IDs.</summary>
    public string PrizeTier { get; set; } = "";
    public long AwardAmount { get; set; }
    public int PercentageNumerator { get; set; }
    public int PercentageDenominator { get; set; }
    public long WealthBase { get; set; }
    public string SettlementId { get; set; } = "";
    public bool AppliedToPlayer { get; set; }

    public bool WinnerIsPlayer => string.Equals(this.WinnerKind, LotteryWinnerKinds.Player, StringComparison.Ordinal);
    public bool HasPercentage => this.PercentageNumerator > 0 && this.PercentageDenominator > 0;

    public string PercentageLabel => this.HasPercentage
        ? FormatPercent(this.PercentageNumerator, this.PercentageDenominator)
        : "";

    public string AmountLabel => $"{this.AwardAmount.ToString("#,##0", CultureInfo.InvariantCulture)} G";

    public void Normalize()
    {
        this.WinnerKind = string.Equals(this.WinnerKind, LotteryWinnerKinds.Npc, StringComparison.OrdinalIgnoreCase)
            ? LotteryWinnerKinds.Npc
            : LotteryWinnerKinds.Player;
        this.WinnerInternalName = (this.WinnerInternalName ?? "").Trim();
        this.WinnerDisplayName = (this.WinnerDisplayName ?? "").Trim();
        this.DrawType = string.Equals(this.DrawType, LotteryDrawTypes.Percentage, StringComparison.OrdinalIgnoreCase)
            ? LotteryDrawTypes.Percentage
            : LotteryDrawTypes.Fixed;
        this.WheelId = NormalizeWheelId(this.WheelId, this.WheelName, this.DrawType);
        this.WheelName = (this.WheelName ?? "").Trim();
        this.AwardAmount = Math.Max(0, this.AwardAmount);
        this.PercentageNumerator = Math.Max(0, this.PercentageNumerator);
        this.PercentageDenominator = Math.Max(0, this.PercentageDenominator);
        this.WealthBase = Math.Max(0, this.WealthBase);
        this.SettlementId = (this.SettlementId ?? "").Trim();
        this.PrizeTier = (this.PrizeTier ?? "").Trim();
        this.PrizeTierId = NormalizePrizeTierId(
            this.PrizeTierId,
            this.PrizeTier,
            this.DrawType,
            this.AwardAmount,
            this.PercentageNumerator,
            this.PercentageDenominator);
        if (this.WinnerDisplayName.Length == 0 && !this.WinnerIsPlayer)
            this.WinnerDisplayName = this.WinnerInternalName;
        if (!this.WinnerIsPlayer)
            this.AppliedToPlayer = false;
    }

    public static string FormatPercent(int numerator, int denominator)
    {
        if (numerator <= 0 || denominator <= 0)
            return "";
        decimal value = numerator * 100m / denominator;
        return $"{value.ToString("0.###", CultureInfo.InvariantCulture)}%";
    }

    private static string NormalizeWheelId(string? wheelId, string? legacyName, string drawType)
    {
        string id = (wheelId ?? "").Trim().ToLowerInvariant();
        if (id == LotteryWheelIds.FixedAmount || id == LotteryWheelIds.PercentageWealth)
            return id;

        string name = (legacyName ?? "").Trim();
        if (name is "星辉财富轮" or "Starlight Fortune Wheel")
            return LotteryWheelIds.PercentageWealth;
        if (name is "金穗定额轮" or "Golden Grain Fixed-Prize Wheel")
            return LotteryWheelIds.FixedAmount;

        return string.Equals(drawType, LotteryDrawTypes.Percentage, StringComparison.Ordinal)
            ? LotteryWheelIds.PercentageWealth
            : LotteryWheelIds.FixedAmount;
    }

    private static string NormalizePrizeTierId(
        string? prizeTierId,
        string? legacyName,
        string drawType,
        long awardAmount,
        int numerator,
        int denominator)
    {
        string id = (prizeTierId ?? "").Trim().ToLowerInvariant();
        if (id is LotteryPrizeTierIds.Consolation
            or LotteryPrizeTierIds.Fifth
            or LotteryPrizeTierIds.Fourth
            or LotteryPrizeTierIds.Third
            or LotteryPrizeTierIds.Second
            or LotteryPrizeTierIds.First
            or LotteryPrizeTierIds.Grand)
        {
            return id;
        }

        string name = (legacyName ?? "").Trim();
        string? mapped = name switch
        {
            "安慰奖" or "Consolation Prize" => LotteryPrizeTierIds.Consolation,
            "五等奖" or "Fifth Prize" => LotteryPrizeTierIds.Fifth,
            "四等奖" or "Fourth Prize" => LotteryPrizeTierIds.Fourth,
            "三等奖" or "Third Prize" => LotteryPrizeTierIds.Third,
            "二等奖" or "Second Prize" => LotteryPrizeTierIds.Second,
            "一等奖" or "First Prize" => LotteryPrizeTierIds.First,
            "特等奖" or "Grand Prize" => LotteryPrizeTierIds.Grand,
            _ => null
        };
        if (mapped is not null)
            return mapped;

        if (string.Equals(drawType, LotteryDrawTypes.Fixed, StringComparison.Ordinal))
        {
            return awardAmount switch
            {
                0 => LotteryPrizeTierIds.Consolation,
                100 => LotteryPrizeTierIds.Fifth,
                1_000 => LotteryPrizeTierIds.Fourth,
                5_000 => LotteryPrizeTierIds.Third,
                10_000 => LotteryPrizeTierIds.Second,
                _ => LotteryPrizeTierIds.First
            };
        }

        if (numerator <= 0 || denominator <= 0)
            return LotteryPrizeTierIds.Consolation;

        decimal ratio = numerator / (decimal)denominator;
        if (ratio <= 0.001m)
            return LotteryPrizeTierIds.Consolation;
        if (ratio <= 0.002m)
            return LotteryPrizeTierIds.Fifth;
        if (ratio <= 0.01m)
            return LotteryPrizeTierIds.Fourth;
        if (ratio <= 0.02m)
            return LotteryPrizeTierIds.Third;
        if (ratio <= 0.1m)
            return LotteryPrizeTierIds.First;
        return LotteryPrizeTierIds.Grand;
    }
}
