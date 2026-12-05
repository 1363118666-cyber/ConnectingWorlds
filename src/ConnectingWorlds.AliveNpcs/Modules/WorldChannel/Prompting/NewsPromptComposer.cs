using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Core.Localization;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Builds the English prompt skeleton and injects the current game language.</summary>
internal sealed class NewsPromptComposer
{
    private readonly IPromptTemplateSource templates;
    private readonly GameLanguageService languages;

    public NewsPromptComposer(IPromptTemplateSource templates, GameLanguageService languages)
    {
        this.templates = templates;
        this.languages = languages;
    }

    public (string SystemPrompt, string UserPrompt) Build(
        TvProgram program,
        WorldChannelText text,
        TvEpisodeSlot slot,
        WorldLocation location,
        WorldNewsAngle? angle,
        WorldFact? parent)
    {
        GameLanguageSnapshot language = this.languages.Current;
        string languageName = language.PromptLanguage;
        string hostName = text.HostName;
        string programName = text.ProgramName(program.Name);
        string topics = program.Topics.Count > 0
            ? string.Join(", ", program.Topics)
            : "everyday news";
        string programTone = string.IsNullOrWhiteSpace(program.Tone)
            ? "lively, on-site"
            : program.Tone;
        bool isLottery = slot.Effect?.Lottery is not null;
        LotteryResult? lottery = slot.Effect?.Lottery;

        WorldStoryAnchors anchors = WorldStoryAnchorSelector.Select(
            location,
            angle?.Tags ?? new List<string>(),
            $"{slot.SaveId}|{slot.Key}|story-anchor");
        string landmarkText = anchors.Landmark is null
            ? "none"
            : $"{anchors.Landmark.Name} ({anchors.Landmark.Description})";
        string groupText = anchors.Group is null
            ? "none"
            : $"{anchors.Group.Name} (interests: {string.Join("/", anchors.Group.Interests)})";
        string constraints = location.Constraints.Count > 0
            ? string.Join("; ", location.Constraints)
            : "none";

        if (isLottery)
        {
            landmarkText = "Zuzu City variety studio stage (live lights, prize wheel, and audience seats)";
            groupText = "live audience and studio staff (focused on the lottery result and the winner's reaction)";
        }

        string angleText = angle is null
            ? "Choose one concrete angle from the episode location that best carries this episode's change in importance."
            : angle.Description;
        string parentText = parent is null
            ? "none (standalone story)"
            : $"Year {parent.Year}, {parent.Season} {parent.Day} · {parent.LocationName} · importance {parent.Importance}/5 · {parent.Summary}";
        string effectText = slot.Effect is null
            ? "This episode has no extra code effect. Do not claim any change in price, discount, inventory, or other game state."
            : string.IsNullOrWhiteSpace(slot.Effect.PromptText)
                ? slot.Effect.DisplayText
                : slot.Effect.PromptText;
        string causeText = slot.Effect is null
            ? "Write one concrete on-site change around the episode angle; do not invent price or state changes."
            : string.IsNullOrWhiteSpace(slot.EffectCauseHint)
                ? "Create one concrete event around the episode angle that naturally causes the required change."
                : slot.EffectCauseHint;
        string lengthText = isLottery
            ? "Write 5 to 7 short sentences."
            : NewsPromptPolicy.GetLengthInstruction(slot.Importance, slot.Layout);
        string factBoundary = BuildFactBoundary(isLottery);
        string task = BuildTask(slot, lottery, text);
        string extraRules = isLottery
            ? "This episode is a lucky-audience lottery report: the sponsor, winner, wheel, prize tier, and exact award are code facts. Do not change numbers, omit results, or turn the lottery into market news."
            : "";
        string spotlightBlock = BuildSpotlightBlock(slot.SpotlightPersona);
        string locationText = isLottery
            ? $"Zuzu City variety studio (Zuzu City): a live lucky-audience lottery. Sponsor fact: {text.Get("world-tv.lottery.sponsor")}"
            : $"{location.Name}: {location.Summary}";

        Dictionary<string, string> systemReplacements = new(StringComparer.OrdinalIgnoreCase)
        {
            ["LANGUAGE"] = languageName,
            ["HOST_NAME"] = hostName,
            ["FACT_BOUNDARY"] = factBoundary,
            ["EXTRA_RULES"] = extraRules
        };

        Dictionary<string, string> userReplacements = new(StringComparer.OrdinalIgnoreCase)
        {
            ["LANGUAGE"] = languageName,
            ["YEAR"] = slot.Year.ToString(),
            ["SEASON"] = slot.Season,
            ["DAY"] = slot.Day.ToString(),
            ["IMPORTANCE"] = slot.Importance.ToString(),
            ["IMPORTANCE_DESCRIPTION"] = DescribeImportance(slot.Importance),
            ["LENGTH"] = lengthText,
            ["EFFECT_FACT"] = effectText,
            ["CAUSE_DIRECTION"] = causeText,
            ["LOCATION"] = locationText,
            ["LOCATION_TONE"] = string.IsNullOrWhiteSpace(location.Tone) ? "neutral" : location.Tone,
            ["LANDMARK"] = landmarkText,
            ["GROUP"] = groupText,
            ["ANGLE"] = angleText,
            ["CONSTRAINTS"] = constraints,
            ["PARENT"] = parentText,
            ["LINK_TYPE"] = parent is null ? "none" : slot.LinkType,
            ["HOST_NAME"] = hostName,
            ["PROGRAM_NAME"] = programName,
            ["TOPICS"] = topics,
            ["PROGRAM_TONE"] = programTone,
            ["SPOTLIGHT_BLOCK"] = spotlightBlock,
            ["TASK"] = task
        };

        string? system = this.templates.Render("news_episode_system", systemReplacements);
        string? user = this.templates.Render("news_episode_user", userReplacements);
        if (system is not null && user is not null)
            return (system, user);

        return BuildFallback(languageName, hostName, slot, location, angleText, effectText, task);
    }

    private static string BuildFactBoundary(bool isLottery)
    {
        return isLottery
            ? "Write only around [EPISODE ANGLE]. You may create unnamed audience members and staff, but do not add major locations, countries, organizations, or groups; do not invent death, war, major disasters, disease, political conflict, or crime. The lottery award must use only the code-provided fact; do not add extra money."
            : "Write only around [EPISODE ANGLE]. Use at most one location detail, landmark, or group when needed; do not introduce them one by one. You may create unnamed minor characters, goods, and details, but do not add major locations, countries, organizations, or groups. Do not invent death, war, major disasters, disease, political conflict, crime, disappearances, or huge sums of money.";
    }

    private static string BuildTask(TvEpisodeSlot slot, LotteryResult? lottery, WorldChannelText text)
    {
        if (lottery is not null)
            return LotteryPromptPolicy.BuildInstruction(lottery, text);

        return slot.Effect is null
            ? "Write one concrete moment you personally encountered on site, around [EPISODE ANGLE]. This episode has no extra code effect. Do not write price, discount, inventory, or persistent state changes. Do not write about how far the news spread, and do not add a summary or meaning. Keep one story core."
            : "Write one concrete moment you personally encountered on site: show how one change affected a person or a concrete thing at that moment, and naturally produced [REQUIRED FACT CHANGE]. Do not use the location profile item by item, do not write about how far the news spread, and do not add a summary or meaning. Keep one story core.";
    }

    private static string BuildSpotlightBlock(string? persona)
    {
        if (string.IsNullOrWhiteSpace(persona))
            return "";

        return "[NPC CREATIVE LENS — INTERNAL, DO NOT OUTPUT]\n"
            + $"The following is only creative reference, not a news fact: {persona}\n"
            + "Use this person's interests, concerns, and way of observing only to choose details. Do not mention this person or turn the story into a character profile.";
    }

    private static string DescribeImportance(int importance)
    {
        return importance switch
        {
            <= 1 => "Everyday minor event; keep it brief and do not inflate it.",
            2 => "Ordinary news; report the facts directly.",
            3 => "Notable but still everyday news.",
            4 => "Important news; you may show impact and follow-up, but do not invent disasters, deaths, or war.",
            _ => "Major news; you may show long-term impact, but do not invent disasters, deaths, war, or other facts not provided."
        };
    }

    private static (string SystemPrompt, string UserPrompt) BuildFallback(
        string languageName,
        string hostName,
        TvEpisodeSlot slot,
        WorldLocation location,
        string angleText,
        string effectText,
        string task)
    {
        string system = "MANDATORY RULE: RESPOND EXCLUSIVELY IN " + languageName + ".\n\n"
            + $"You are {hostName}, a field reporter for World News.\n"
            + "Write one concrete on-site news story. The code-provided facts are authoritative; do not change numbers, names, dates, or results.\n"
            + "Output only one strict JSON object: {\"headline\":\"...\",\"body\":\"...\"}\n\n"
            + "ABSOLUTE RULE: The response MUST be in " + languageName + ". NEVER respond in a different language.";
        string user = "OUTPUT LANGUAGE: " + languageName + "\n"
            + $"Today: Year {slot.Year}, {slot.Season} {slot.Day}.\n"
            + $"Importance: {slot.Importance}/5.\n"
            + $"Required fact change: {effectText}\n"
            + $"Location: {location.Name}: {location.Summary}\n"
            + $"Angle: {angleText}\n"
            + $"Task: {task}\n"
            + $"Write the final headline and body in {languageName}.";
        return (system, user);
    }
}