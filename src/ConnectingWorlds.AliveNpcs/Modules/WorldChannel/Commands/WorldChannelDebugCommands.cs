using System;
using System.Globalization;
using ConnectingWorlds.AliveNpcs.Shared.World;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Registers and implements the optional world-channel debug commands.</summary>
internal sealed class WorldChannelDebugCommands
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly WorldFactService facts;
    private readonly WorldContextProvider worldContext;
    private readonly PriceEffectService priceEffects;
    private readonly TvService tv;

    public WorldChannelDebugCommands(
        IModHelper helper,
        IMonitor monitor,
        WorldFactService facts,
        WorldContextProvider worldContext,
        PriceEffectService priceEffects,
        TvService tv)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.facts = facts;
        this.worldContext = worldContext;
        this.priceEffects = priceEffects;
        this.tv = tv;
    }

    public void Register()
    {
        this.helper.ConsoleCommands.Add(
            "cw_facts",
            "List recent world facts. Usage: cw_facts [count]",
            (_, args) => this.PrintFacts(args));

        this.helper.ConsoleCommands.Add("cw_context", "Show the cached world context prompt block.", (_, _) => this.PrintContext());
        this.helper.ConsoleCommands.Add("cw_newsplan", "Show today's World TV airing plan.", (_, _) => this.PrintNewsPlan());
        this.helper.ConsoleCommands.Add("cw_prices", "Show active world price effects.", (_, _) => this.PrintPrices());

        this.helper.ConsoleCommands.Add(
            "cw_forceeconomy",
            "Test switch: force economic effects and bypass price/lottery pacing. Usage: cw_forceeconomy [on|off]",
            (_, args) => this.SetForceEconomicEffects(args));
    }

    private void PrintContext()
    {
        if (!Context.IsWorldReady)
        {
            this.monitor.Log("Load a save before using cw_context.", LogLevel.Warn);
            return;
        }

        this.worldContext.Refresh();
        string? block = this.worldContext.GetCachedBlock();
        if (string.IsNullOrWhiteSpace(block))
        {
            this.monitor.Log("No world context block is currently active.", LogLevel.Info);
            return;
        }

        this.monitor.Log($"World context block ({block.Length} chars):", LogLevel.Info);
        this.monitor.Log(block, LogLevel.Info);
    }

    private void PrintFacts(string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.monitor.Log("Load a save before using cw_facts.", LogLevel.Warn);
            return;
        }

        int count = 10;
        if (args.Length > 0 && (!int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count <= 0))
        {
            this.monitor.Log("Usage: cw_facts [count]", LogLevel.Warn);
            return;
        }

        var facts = this.facts.GetRecent(count);
        if (facts.Count == 0)
        {
            this.monitor.Log("No world facts stored yet.", LogLevel.Info);
            return;
        }

        this.monitor.Log($"Recent world facts ({facts.Count}):", LogLevel.Info);
        foreach (WorldFact fact in facts)
        {
            string effectText = fact.Effect is null
                ? "无"
                : $"{fact.Effect.HandlerId}/{fact.Effect.BranchId} · {fact.Effect.PromptText}";
            string spotlightText = string.IsNullOrWhiteSpace(fact.SpotlightNpcName)
                ? ""
                : $" · 镜头 {fact.SpotlightNpcName}";
            string headlineText = string.IsNullOrWhiteSpace(fact.Headline) ? "" : $" · 标题 {fact.Headline}";
            this.monitor.Log(
                $"  [{fact.Year} {fact.Season} {fact.Day}] 重要性 {fact.Importance}/5 · {fact.LocationName} · 角度 {fact.AngleId}" + (fact.ChainDepth > 0 ? $" · 链路 {fact.ChainDepth} 层，承接 {fact.ParentFactId}" : "") + headlineText + $" · 效果 {effectText}" + spotlightText + $" — {fact.Summary}",
                LogLevel.Info);
        }
    }

    private void SetForceEconomicEffects(string[] args)
    {
        if (args.Length == 0)
        {
            this.monitor.Log(
                $"World TV test mode is {(this.tv.ForceEconomicEffects ? "on" : "off")}. Usage: cw_forceeconomy [on|off]",
                LogLevel.Info);
            return;
        }

        string value = (args[0] ?? "").Trim().ToLowerInvariant();
        bool? enabled = value switch
        {
            "on" or "true" or "1" => true,
            "off" or "false" or "0" => false,
            _ => null
        };
        if (enabled is null)
        {
            this.monitor.Log("Usage: cw_forceeconomy [on|off]", LogLevel.Warn);
            return;
        }

        this.tv.ForceEconomicEffects = enabled.Value;
        if (enabled.Value && Context.IsWorldReady && this.tv.GetTodayEpisode() is not null)
        {
            this.monitor.Log("Today's episode already exists; the test switch applies to the next newly generated episode.", LogLevel.Warn);
        }

        this.monitor.Log(
            enabled.Value
                ? "World TV test mode: forced economic effects ON. Price cooldowns, category cooldowns, the active-effect cap and the 7-day lottery cooldown are bypassed for newly generated episodes."
                : "World TV test mode: forced economic effects OFF. Normal price and lottery pacing is restored.",
            LogLevel.Info);
    }

    private void PrintNewsPlan()
    {
        if (!Context.IsWorldReady)
        {
            this.monitor.Log("Load a save before using cw_newsplan.", LogLevel.Warn);
            return;
        }

        this.tv.RefreshDailyPlan();
        TvEpisode? episode = this.tv.GetTodayEpisode();
        string status = !this.tv.TodayPlan.AirsToday
            ? "not airing today"
            : episode is not null
                ? "ready"
                : this.tv.IsGenerating ? "generating" : "waiting to generate";
        this.monitor.Log(
            $"World TV plan: airs={this.tv.TodayPlan.AirsToday}, status={status}, forceEconomy={(this.tv.ForceEconomicEffects ? "on" : "off")}, episode={episode?.Id ?? "none"}.",
            LogLevel.Info);
    }

    private void PrintPrices()
    {
        if (!Context.IsWorldReady)
        {
            this.monitor.Log("Load a save before using cw_prices.", LogLevel.Warn);
            return;
        }

        int today = (int)Game1.stats.DaysPlayed;
        IReadOnlyList<PriceEffect> effects = this.priceEffects.GetActiveEffects(today);
        if (effects.Count == 0)
        {
            this.monitor.Log("No active world price effects.", LogLevel.Info);
            return;
        }

        foreach (PriceEffect effect in effects)
        {
            this.monitor.Log(
                $"  [{effect.Impact.Kind}] {effect.Impact.CategoryGroupId} x{effect.Impact.Multiplier:0.00}, days {effect.Impact.StartTotalDay}-{effect.Impact.EndTotalDay}, remaining {effect.Impact.RemainingDays(today)}",
                LogLevel.Info);
        }
    }
}