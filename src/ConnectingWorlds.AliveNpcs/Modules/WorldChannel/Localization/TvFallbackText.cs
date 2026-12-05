using System.Collections.Generic;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class TvFallbackText
{
    public static string BuildHeadline(string? locationName, WorldEffectPlan? effect, WorldChannelText text)
    {
        string location = string.IsNullOrWhiteSpace(locationName)
            ? text.Get("world-tv.world")
            : locationName.Trim();

        if (effect?.Lottery is { } lottery)
        {
            return text.Get("world-tv.fallback-headline.lottery", new Dictionary<string, string>
            {
                ["winner"] = text.WinnerName(lottery),
                ["tier"] = text.PrizeTier(lottery)
            });
        }

        if (effect is { IsPrice: true })
        {
            return text.Get("world-tv.fallback-headline.price", new Dictionary<string, string>
            {
                ["location"] = location,
                ["category"] = text.Category(effect.CategoryGroupId, effect.CategoryLabel),
                ["direction"] = text.Direction(effect.Kind)
            });
        }

        return text.Get("world-tv.fallback-headline.generic", new Dictionary<string, string>
        {
            ["location"] = location
        });
    }

    public static string BuildBody(string? locationName, WorldEffectPlan? effect, WorldChannelText text)
    {
        string location = string.IsNullOrWhiteSpace(locationName)
            ? text.Get("world-tv.world")
            : locationName.Trim();
        string body = text.Get("world-tv.fallback", new Dictionary<string, string>
        {
            ["location"] = location
        });

        if (effect?.Lottery is { } lottery)
        {
            return body + "\n\n" + LotteryPromptPolicy.BuildFallbackBody(lottery, text);
        }

        if (effect is { IsPrice: true })
        {
            string suffix = text.Get("world-tv.effect.fallback", new Dictionary<string, string>
            {
                ["category"] = text.Category(effect.CategoryGroupId, effect.CategoryLabel),
                ["direction"] = text.Direction(effect.Kind),
                ["multiplier"] = effect.Magnitude.ToString("0.00"),
                ["days"] = effect.DurationDays.ToString()
            });
            return body + "\n\n" + suffix;
        }

        return effect is not null && !string.IsNullOrWhiteSpace(effect.DisplayText)
            ? body + "\n\n" + effect.DisplayText
            : body;
    }
}
