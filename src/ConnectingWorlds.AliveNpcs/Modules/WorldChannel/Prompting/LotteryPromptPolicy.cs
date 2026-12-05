using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class LotteryPromptPolicy
{
    public static string BuildFacts(LotteryResult result, WorldChannelText text)
    {
        result.Normalize();
        string wheel = text.Wheel(result);
        string tier = text.PrizeTier(result);
        string wheelKind = text.WheelKind(result);
        string wealthBase = result.WinnerIsPlayer
            ? $"; wealth basis: {result.WealthBase.ToString("#,##0")} G in the player's wallet at generation"
            : "";
        string reward = result.HasPercentage
            ? $"{result.PercentageLabel} ({result.PercentageNumerator}/{result.PercentageDenominator}); award: {result.AmountLabel}{wealthBase}"
            : $"award: {result.AmountLabel}";
        string ownership = result.WinnerIsPlayer
            ? "the prize was already paid to the player when the episode was generated"
            : "the player received no prize; their wallet is unchanged";
        return $"Lucky audience: {text.WinnerName(result)}; Wheel: {wheel} ({wheelKind}); Prize tier: {tier}; {reward}; Sponsor: {text.Get("world-tv.lottery.sponsor")}; Ownership: {ownership}";
    }

    public static string BuildDisplayText(LotteryResult result, WorldChannelText text)
    {
        result.Normalize();
        string detail;
        if (result.HasPercentage)
        {
            string key = result.WinnerIsPlayer
                ? "world-tv.lottery.detail.percentage.player"
                : "world-tv.lottery.detail.percentage.npc";
            detail = text.Get(key, new Dictionary<string, string>
            {
                ["percent"] = result.PercentageLabel,
                ["numerator"] = result.PercentageNumerator.ToString(),
                ["denominator"] = result.PercentageDenominator.ToString(),
                ["amount"] = result.AmountLabel
            });
        }
        else
        {
            detail = result.AmountLabel;
        }

        return text.Get("world-tv.lottery.display", new Dictionary<string, string>
        {
            ["winner"] = text.WinnerName(result),
            ["wheel"] = text.Wheel(result),
            ["tier"] = text.PrizeTier(result),
            ["detail"] = detail
        });
    }

    public static string BuildFallbackBody(LotteryResult result, WorldChannelText text)
    {
        result.Normalize();
        string percentage = result.HasPercentage
            ? text.Get("world-tv.lottery.percentage-clause", new Dictionary<string, string>
            {
                ["percent"] = result.PercentageLabel,
                ["numerator"] = result.PercentageNumerator.ToString(),
                ["denominator"] = result.PercentageDenominator.ToString()
            })
            : "";
        string ownership = text.Get(result.WinnerIsPlayer
            ? "world-tv.lottery.ownership.player"
            : "world-tv.lottery.ownership.npc");

        return text.Get("world-tv.lottery.fallback", new Dictionary<string, string>
        {
            ["host"] = text.HostName,
            ["sponsor"] = text.Get("world-tv.lottery.sponsor"),
            ["winner"] = text.WinnerName(result),
            ["wheel"] = text.Wheel(result),
            ["wheel_kind"] = text.WheelKind(result),
            ["tier"] = text.PrizeTier(result),
            ["amount"] = result.AmountLabel,
            ["percentage"] = percentage,
            ["ownership"] = ownership
        });
    }

    public static string BuildInstruction(LotteryResult result, WorldChannelText text)
    {
        result.Normalize();
        string wheel = text.Wheel(result);
        string tier = text.PrizeTier(result);
        string wheelKind = text.WheelKind(result);
        string attribution = result.WinnerIsPlayer
            ? "The player is this episode's lucky audience member. Use the player's name. The award was already settled when the episode was generated; do not describe it as a future payment or a second payment."
            : "The player is not the lucky audience member. State clearly that the player did not receive this award; do not say the player's wallet increased.";
        string percentage = result.HasPercentage
            ? $"; the drawn percentage is {result.PercentageLabel} ({result.PercentageNumerator}/{result.PercentageDenominator})"
            : "";
        return "This is a lucky-audience lottery from the Zuzu City variety studio. Sponsor fact: "
            + text.Get("world-tv.lottery.sponsor")
            + $". The body must naturally state this sponsor fact, the lucky audience member ({text.WinnerName(result)}), the wheel ({wheel} / {wheelKind}), the prize tier ({tier}), and the exact award ({result.AmountLabel}{percentage}). Then describe the host's on-site reaction to the win. All lottery results are code facts; do not change them or add extra money. "
            + attribution;
    }
}
