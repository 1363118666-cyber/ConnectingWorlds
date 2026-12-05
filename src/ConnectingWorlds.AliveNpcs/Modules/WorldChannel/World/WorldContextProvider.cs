using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AliveNpcs.Api;
using ConnectingWorlds.AliveNpcs.Core.Localization;
using StardewModdingAPI;
using StardewValley;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>
/// Builds one compact, cached world-news block for AliveNpcs dialogue prompts.
/// The provider may run on a background thread, so it only returns a cached string.
/// </summary>
internal sealed class WorldContextProvider
{
    private const int MaxChars = 1800;
    private const int MaxFactChars = 900;
    private const int MaxFacts = 4;

    private readonly WorldFactService Facts;
    private readonly IPromptTemplateSource Templates;
    private readonly GameLanguageService Languages;
    private readonly object Sync = new();
    private string? CachedBlock;

    public WorldContextProvider(
        WorldFactService facts,
        IPromptTemplateSource templates,
        GameLanguageService languages)
    {
        this.Facts = facts;
        this.Templates = templates;
        this.Languages = languages;
        this.Facts.Changed += this.Refresh;
    }

    /// <summary>Called by AliveNpcs every time it builds a dialogue prompt.</summary>
    public string? GetBlock(ExperimentalRuntimeHookContext context)
    {
        return this.GetCachedBlock();
    }

    public string? GetCachedBlock()
    {
        lock (this.Sync)
            return this.CachedBlock;
    }

    /// <summary>Rebuild the cached block on the game thread.</summary>
    public void Refresh()
    {
        try
        {
            if (!Context.IsWorldReady)
            {
                this.SetBlock(null);
                return;
            }

            int currentDay = ToTotalDay(Game1.year, Game1.currentSeason, Game1.dayOfMonth);
            List<WorldFact> facts = this.Facts.GetPublicRecent(100)
                .Where(fact => IsActive(fact, currentDay))
                .OrderByDescending(fact => fact.Importance + (fact.Effect?.ContextBoost ?? 0))
                .ThenByDescending(fact => ToTotalDay(fact.Year, fact.Season, fact.Day))
                .ThenBy(fact => fact.Id, StringComparer.Ordinal)
                .Take(MaxFacts)
                .ToList();

            if (facts.Count == 0)
            {
                this.SetBlock(null);
                return;
            }

            StringBuilder factsBuilder = new();
            foreach (WorldFact fact in facts)
            {
                string line = WorldFactContextFormatter.FormatLine(fact, SummaryLimit(fact.Importance)) + "\n";
                if (factsBuilder.Length + line.Length > MaxFactChars)
                    break;

                factsBuilder.Append(line);
            }

            string factsText = factsBuilder.ToString().Trim();
            if (factsText.Length == 0)
            {
                this.SetBlock(null);
                return;
            }

            string language = this.Languages.Current.PromptLanguage;
            string? block = this.Templates.Render(
                "world_context",
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["LANGUAGE"] = language,
                    ["FACTS"] = factsText
                });

            if (string.IsNullOrWhiteSpace(block))
                block = BuildFallbackBlock(factsText, language);

            if (block.Length > MaxChars)
                block = block[..MaxChars].TrimEnd() + "…";

            this.SetBlock(block);
        }
        catch (Exception)
        {
            // A prompt provider must never break dialogue generation.
            this.SetBlock(null);
        }
    }

    public void Clear()
    {
        this.SetBlock(null);
    }

    private static string BuildFallbackBlock(string facts, string language)
    {
        return "The host prompt's output-language rule is authoritative. Write any reply in " + language + ".\n\n"
            + "[World news background]\n"
            + "The following are public broadcasts and newspaper items from outside Pelican Town. They are background only, not the current conversation topic. Most conversations should not mention the news. Only mention one item briefly when the current topic, location, or the villager's personality or interests naturally connect. Do not list every item and do not invent facts beyond these summaries.\n"
            + "If the player directly asks about recent news, you may answer with one relevant item. If nothing is relevant, say you have not heard anything; do not invent.\n"
            + "If you also have private memories from your own experience, prefer a relevant private memory over a public item when answering a question about news.\n"
            + "Fact values may be in the source language. Express them naturally in " + language + ".\n\n"
            + facts;
    }

    private static bool IsActive(WorldFact fact, int currentDay)
    {
        int createdDay = ToTotalDay(fact.Year, fact.Season, fact.Day);
        int age = currentDay - createdDay;
        return age >= 0 && age < RetentionDays(fact.Importance);
    }

    private static int RetentionDays(int importance)
    {
        return importance switch
        {
            <= 1 => 1,
            2 => 3,
            3 => 7,
            4 => 14,
            _ => 30
        };
    }

    private static int SummaryLimit(int importance)
    {
        return importance switch
        {
            <= 1 => 80,
            2 => 80,
            3 => 110,
            4 => 150,
            _ => 180
        };
    }

    private void SetBlock(string? block)
    {
        lock (this.Sync)
            this.CachedBlock = string.IsNullOrWhiteSpace(block) ? null : block;
    }

    private static int ToTotalDay(int year, string season, int day)
    {
        int seasonIndex = (season ?? "").ToLowerInvariant() switch
        {
            "spring" => 0,
            "summer" => 1,
            "fall" => 2,
            "winter" => 3,
            _ => 0
        };

        return (year - 1) * 112 + seasonIndex * 28 + (day - 1);
    }
}