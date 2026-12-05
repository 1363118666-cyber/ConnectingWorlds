using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>
/// Supplies untranslated templates for one locale. Missing values return null so the
/// caller can fall back to the default language.
/// </summary>
internal interface IWorldChannelTextSource
{
    string? Get(string key, IReadOnlyDictionary<string, string>? tokens);
}

/// <summary>
/// Resolves player-facing world-channel text without ever exposing a translation key
/// or an empty string. The fallback source is expected to be the default language.
/// </summary>
internal sealed class WorldChannelText
{
    private const string MissingText = "…";
    private static readonly Regex TokenPattern = new(@"\{\{\s*([^{}]+?)\s*\}\}", RegexOptions.Compiled);

    private readonly IWorldChannelTextSource Current;
    private readonly IWorldChannelTextSource? Fallback;

    public WorldChannelText(IWorldChannelTextSource current, IWorldChannelTextSource? fallback = null)
    {
        this.Current = current ?? throw new ArgumentNullException(nameof(current));
        this.Fallback = fallback;
    }

    public string HostName => this.Get("world-tv.host.name");
    public string TopicSeparator
    {
        get
        {
            string separator = this.Get("world-tv.settings.topics-separator");
            return string.Equals(separator, ",", StringComparison.Ordinal) ? ", " : separator;
        }
    }

    public string ProgramName(string? configuredName)
    {
        return string.IsNullOrWhiteSpace(configuredName)
            ? this.Get("world-tv.program")
            : configuredName.Trim();
    }

    public string Get(string key, IReadOnlyDictionary<string, string>? tokens = null)
    {
        return this.TryGet(key, tokens) ?? MissingText;
    }

    public string? TryGet(string key, IReadOnlyDictionary<string, string>? tokens = null)
    {
        string? value = this.Read(this.Current, key);
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal))
            value = this.Fallback is null ? null : this.Read(this.Fallback, key);
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal))
            return null;

        return Render(value, tokens);
    }

    public string Category(string categoryGroupId, string? legacyLabel = null)
    {
        string id = NormalizeId(categoryGroupId);
        if (id.Length > 0 && this.TryGet($"world-tv.category.{id}") is { } translated)
            return translated;

        string label = (legacyLabel ?? "").Trim();
        return label.Length > 0 ? label : categoryGroupId;
    }

    public string Direction(string effectKind)
    {
        string key = string.Equals(effectKind, EconomicEffectKinds.ShopDiscount, StringComparison.Ordinal)
            ? "world-tv.direction.shop"
            : "world-tv.direction.sell";
        return this.Get(key);
    }

    public string Wheel(LotteryResult result)
    {
        result.Normalize();
        if (this.TryGet($"world-tv.lottery.wheel.{NormalizeId(result.WheelId)}") is { } translated)
            return translated;
        if (!string.IsNullOrWhiteSpace(result.WheelName))
            return result.WheelName.Trim();
        return NormalizeId(result.WheelId);
    }

    public string WheelKind(LotteryResult result)
    {
        return this.Get(result.HasPercentage
            ? "world-tv.lottery.wheel-kind.percentage"
            : "world-tv.lottery.wheel-kind.fixed");
    }

    public string PrizeTier(LotteryResult result)
    {
        result.Normalize();
        if (this.TryGet($"world-tv.lottery.prize.{NormalizeId(result.PrizeTierId)}") is { } translated)
            return translated;
        if (!string.IsNullOrWhiteSpace(result.PrizeTier))
            return result.PrizeTier.Trim();
        return NormalizeId(result.PrizeTierId);
    }

    public string WinnerName(LotteryResult result)
    {
        result.Normalize();
        if (!string.IsNullOrWhiteSpace(result.WinnerDisplayName))
            return result.WinnerDisplayName.Trim();
        if (!string.IsNullOrWhiteSpace(result.WinnerInternalName))
            return result.WinnerInternalName.Trim();
        return this.Get(result.WinnerIsPlayer
            ? "world-tv.lottery.winner.player"
            : "world-tv.lottery.winner.npc");
    }

    private string? Read(IWorldChannelTextSource source, string key)
    {
        try
        {
            return source.Get(key, null)?.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static string Render(string template, IReadOnlyDictionary<string, string>? tokens)
    {
        if (tokens is null || tokens.Count == 0)
            return template;

        return TokenPattern.Replace(template, match =>
        {
            string key = match.Groups[1].Value.Trim();
            return tokens.TryGetValue(key, out string? value) ? value ?? "" : "";
        }).Trim();
    }

    private static string NormalizeId(string? value)
    {
        return (value ?? "").Trim().ToLowerInvariant();
    }
}
