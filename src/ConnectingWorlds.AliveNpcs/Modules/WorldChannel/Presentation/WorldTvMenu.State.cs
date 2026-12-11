using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;


namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>World TV menu page state, settings inputs, typewriter, line wrapping, and display text.</summary>
internal sealed partial class WorldTvMenu
{
    private void RebuildInputs()
    {
        CommitInputs();
        Inputs.Clear();

        if (Content.Height < 300)
            return;

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.name").ToString(),
            NameField,
            Tv.Program.Name,
            value =>
            {
                Tv.Program.Name = TvTextInput.Sanitize(value);
                Tv.Save();
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.topics").ToString(),
            TopicsField,
            string.Join(this.Text.TopicSeparator, Tv.Program.Topics),
            value =>
            {
                Tv.Program.Topics = value
                    .Split(new[] { ',', '，', '、' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => part.Trim())
                    .Where(part => part.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                Tv.Save();
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.tone").ToString(),
            ToneField,
            Tv.Program.Tone,
            value =>
            {
                Tv.Program.Tone = TvTextInput.Sanitize(value);
                Tv.Save();
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.daily-chance").ToString(),
            DailyChanceField,
            Tv.Program.DailyAirChancePercent.ToString(),
            value =>
            {
                if (int.TryParse(value, out int percent))
                {
                    Tv.Program.DailyAirChancePercent = Math.Clamp(percent, 0, 100);
                    Tv.Save();
                    Tv.RefreshDailyPlan();
                }
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.low-weight").ToString(),
            LowWeightField,
            Tv.Program.LowImportanceWeight.ToString(),
            value =>
            {
                if (int.TryParse(value, out int weight))
                {
                    Tv.Program.LowImportanceWeight = Math.Clamp(weight, 0, 1000);
                    Tv.Save();
                }
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.medium-weight").ToString(),
            MediumWeightField,
            Tv.Program.MediumImportanceWeight.ToString(),
            value =>
            {
                if (int.TryParse(value, out int weight))
                {
                    Tv.Program.MediumImportanceWeight = Math.Clamp(weight, 0, 1000);
                    Tv.Save();
                }
            }));

        Inputs.Add(new TvTextInput(
            Translation.Get("world-tv.settings.high-weight").ToString(),
            HighWeightField,
            Tv.Program.HighImportanceWeight.ToString(),
            value =>
            {
                if (int.TryParse(value, out int weight))
                {
                    Tv.Program.HighImportanceWeight = Math.Clamp(weight, 0, 1000);
                    Tv.Save();
                }
            }));
    }
    private void RefreshLines(TvEpisode? episode)
    {
        if (episode == null)
        {
            Lines.Clear();
            RenderedEpisodeId = null;
            RenderedContentWidth = BodyTextWidth;
            RenderedBodyLength = -1;
            RenderedAudienceNotice = "";
            return;
        }
        bool typewriterActive = string.Equals(PresentedEpisodeId, episode.Id, StringComparison.Ordinal) && Typewriter.IsActive;
        string body = typewriterActive ? Typewriter.VisibleText : (episode.Body ?? "");
        string audienceNotice = typewriterActive
            ? ""
            : NewsDistributionLabelComposer.BuildAudienceNotice(episode, Text, NpcDisplayNameResolver.Resolve);
        string displayBody = NewsDistributionLabelComposer.AppendAudienceNotice(body, audienceNotice);
        if (string.Equals(RenderedEpisodeId, episode.Id, StringComparison.Ordinal)
            && RenderedContentWidth == BodyTextWidth
            && RenderedBodyLength == body.Length
            && string.Equals(RenderedAudienceNotice, audienceNotice, StringComparison.Ordinal))
        {
            return;
        }
        RenderedEpisodeId = episode.Id;
        RenderedContentWidth = BodyTextWidth;
        RenderedBodyLength = body.Length;
        RenderedAudienceNotice = audienceNotice;
        ScrollOffset = 0;
        Lines.Clear();
        displayBody = displayBody.Replace("\r\n", "\n").Replace('\r', '\n').Replace('^', '\n');
        string[] array = displayBody.Split('\n');
        foreach (string paragraph in array)
        {
            if (paragraph.Length == 0)
            {
                Lines.Add("");
            }
            else
            {
                Lines.AddRange(Wrap(paragraph, Math.Max(80, BodyTextWidth)));
            }
        }
    }

    private void EnsureEpisodePresentation(TvEpisode? episode)
    {
        if (episode == null)
        {
            PrepareEpisodePresentation(null);
        }
        else if (!string.Equals(PresentedEpisodeId, episode.Id, StringComparison.Ordinal))
        {
            PrepareEpisodePresentation(episode);
        }
    }

    private void PrepareEpisodePresentation(TvEpisode? episode)
    {
        PresentedEpisodeId = episode?.Id;
        Typewriter = new TvTypewriter(40.0);
        if (episode != null && !episode.Seen)
        {
            Typewriter.Start(episode.Id, episode.Body ?? "");
        }
    }

    private void AdvanceTypewriter(TvEpisode episode)
    {
        if (string.Equals(PresentedEpisodeId, episode.Id, StringComparison.Ordinal) && Typewriter.Update(Game1.currentGameTime.ElapsedGameTime.TotalSeconds) && episode.MarkSeen())
        {
            Tv.Save();
        }
    }

    private bool TryRevealTypewriter()
    {
        if (!Typewriter.IsActive || !Typewriter.RevealAll())
        {
            return false;
        }
        TvEpisode? episode = GetDisplayedEpisode();
        if (episode != null && episode.MarkSeen())
        {
            Tv.Save();
        }
        return true;
    }


    private TvEpisode? GetDisplayedEpisode()
    {
        TvEpisode? fallback = Tv.GetDisplayEpisode();
        TvEpisode? selected = TvEpisodeNavigation.ResolveDisplayed(Tv.GetEpisodesNewestFirst(), DisplayedEpisodeId, fallback);
        if (selected != null)
        {
            DisplayedEpisodeId = selected.Id;
        }
        return selected;
    }


    private int GetVisibleLineCount()
    {
        int lineHeight = GetBodyLineHeight();
        int usableHeight = Math.Max(1, Content.Height - BodyPadding * 2 - EconomicTextOffset - 8);
        return Math.Max(1, usableHeight / lineHeight);
    }

    private string? BuildEconomicImpactText(TvEpisode episode)
    {
        LotteryResult? lottery = episode.Effect?.Lottery;
        if (lottery != null)
        {
            return LotteryPromptPolicy.BuildDisplayText(lottery, Text);
        }
        EconomicImpact? impact = episode.EconomicImpact;
        if (impact == null)
        {
            WorldEffectPlan? effect = episode.Effect;
            if (effect == null || effect.IsPrice || string.IsNullOrWhiteSpace(effect.DisplayText))
            {
                return null;
            }
            return effect.DisplayText;
        }
        int remaining = impact.RemainingDays((int)Game1.stats.DaysPlayed);
        if (remaining <= 0)
        {
            return null;
        }
        string key = ((impact.Kind == "ShopDiscount") ? "world-tv.effect.shop" : "world-tv.effect.sell");
        return Translation.Get(key, new
        {
            category = Text.Category(impact.CategoryGroupId, impact.CategoryLabel),
            multiplier = impact.Multiplier.ToString("0.00"),
            days = remaining
        }).ToString();
    }

    private int GetBodyLineHeight()
    {
        return Game1.smallFont.LineSpacing + 7;
    }


    private string GetBroadcastName()
    {
        return Text.Get("world-tv.subtitle.live", new Dictionary<string, string>
        {
            ["program"] = GetProgramName(),
            ["host"] = Text.HostName
        });
    }

    private string GetProgramName()
    {
        string name = Tv.Program.Name;
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }
        return Text.ProgramName("");
    }

    private string GetCadenceName()
    {
        return Translation.Get("world-tv.cadence." + Tv.Program.Cadence).ToString();
    }

    private string GetDayName()
    {
        string key = "world-tv.weekday." + Tv.Program.DayOfWeek.ToLowerInvariant();
        string value = Translation.Get(key).ToString();
        if (!string.Equals(value, key, StringComparison.Ordinal))
        {
            return value;
        }
        return Tv.Program.DayOfWeek;
    }

    private string BuildDateLine(int year, string seasonValue, int day)
    {
        string seasonKey = "world-tv.season." + seasonValue;
        string season = Translation.Get(seasonKey).ToString();
        if (string.Equals(season, seasonKey, StringComparison.Ordinal))
        {
            season = seasonValue;
        }
        return Translation.Get("world-tv.date", new { season, day, year }).ToString();
    }

    private static IEnumerable<string> Wrap(string text, int maxWidth)
    {
        int constraint = Math.Max(40, (int)((float)maxWidth / 1f));
        string[] array = Game1.parseText(text, Game1.smallFont, constraint).Split('\n');
        foreach (string line in array)
        {
            if (line.Length > 0)
            {
                yield return line;
            }
        }
    }
}
