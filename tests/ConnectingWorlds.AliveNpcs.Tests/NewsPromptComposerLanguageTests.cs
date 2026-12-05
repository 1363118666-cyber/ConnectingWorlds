using System;
using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Core.Localization;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NewsPromptComposerLanguageTests
{
    [Fact]
    public void Build_InjectsCurrentGameLanguageIntoBothPrompts()
    {
        var source = new CapturingTemplateSource();
        var languages = new GameLanguageService(() => "zh-CN");
        var composer = new NewsPromptComposer(source, languages);

        (string system, string user) = composer.Build(
            Program(),
            TestLocalization.Create("zh"),
            Slot(),
            Location(),
            angle: null,
            parent: null);

        Assert.Contains("Chinese (中文)", system);
        Assert.Contains("Chinese (中文)", user);
        Assert.Equal("Chinese (中文)", source.LastReplacements["news_episode_system"]["LANGUAGE"]);
        Assert.Equal("Chinese (中文)", source.LastReplacements["news_episode_user"]["LANGUAGE"]);
        Assert.Contains("sentences", user);
        Assert.DoesNotContain("个中文字符", user);
    }

    [Fact]
    public void Build_UsesEnglishWhenTheGameLocaleIsUnknown()
    {
        var source = new CapturingTemplateSource();
        var languages = new GameLanguageService(() => "xx");
        var composer = new NewsPromptComposer(source, languages);

        (string system, string user) = composer.Build(
            Program(),
            TestLocalization.Create("en"),
            Slot(),
            Location(),
            angle: null,
            parent: null);

        Assert.Contains("English", system);
        Assert.Contains("English", user);
    }

    private static TvProgram Program()
    {
        return new TvProgram
        {
            Name = "",
            Topics = new List<string> { "local life" },
            Tone = ""
        };
    }

    private static TvEpisodeSlot Slot()
    {
        return new TvEpisodeSlot(
            Key: "world_news_1_spring_1",
            SaveId: 1UL,
            GenerationVersion: 1,
            Importance: 3,
            AngleId: "angle",
            AngleTags: new List<string>(),
            ParentFactId: "",
            ChainId: "",
            ChainDepth: 0,
            LinkType: "",
            EconomicImpact: null,
            Effect: null,
            EffectCauseHint: "",
            SpotlightNpcName: "",
            SpotlightInterestTags: new List<string>(),
            SpotlightPersona: "",
            ProgramId: "world_news",
            LocationId: "test",
            LocationName: "Test Location",
            Year: 1,
            Season: "spring",
            Day: 1);
    }

    private static WorldLocation Location()
    {
        return new WorldLocation
        {
            Id = "test",
            Name = "Test Location",
            Summary = "A quiet place.",
            Tone = "calm",
            Constraints = new List<string>()
        };
    }

    private sealed class CapturingTemplateSource : IPromptTemplateSource
    {
        public Dictionary<string, IReadOnlyDictionary<string, string>> LastReplacements { get; } =
            new(StringComparer.OrdinalIgnoreCase);

        public string? Render(string templateName, IReadOnlyDictionary<string, string> replacements)
        {
            this.LastReplacements[templateName] = replacements;
            string template = templateName == "news_episode_system"
                ? "SYSTEM {{LANGUAGE}}"
                : "USER {{LANGUAGE}} {{LENGTH}}";
            return PromptTemplateRenderer.Render(template, replacements);
        }
    }

    [Fact]
    public void Build_UsesBriefLengthForPublicBrief()
    {
        var source = new CapturingTemplateSource();
        var composer = new NewsPromptComposer(source, new GameLanguageService(() => "en"));

        composer.Build(
            Program(),
            TestLocalization.Create("en"),
            Slot() with { Layout = NewsLayout.Brief, Reach = NewsReach.Public },
            Location(),
            angle: null,
            parent: null);

        Assert.Equal("Write 1 to 2 short sentences.", source.LastReplacements["news_episode_user"]["LENGTH"]);
    }}