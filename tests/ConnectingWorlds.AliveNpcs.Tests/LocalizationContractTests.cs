using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LocalizationContractTests
{
    [Fact]
    public void DefaultAndChineseTranslationFilesHaveMatchingNonEmptyKeys()
    {
        Dictionary<string, string> english = TestLocalization.Load("default.json");
        Dictionary<string, string> chinese = TestLocalization.Load("zh.json");

        Assert.Equal(
            english.Keys.OrderBy(key => key, System.StringComparer.Ordinal),
            chinese.Keys.OrderBy(key => key, System.StringComparer.Ordinal));
        Assert.All(english, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), pair.Key));
        Assert.All(chinese, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), pair.Key));
    }

    [Fact]
    public void MissingLocalizedKeyFallsBackToEnglishAndNeverReturnsTheKeyName()
    {
        WorldChannelText text = TestLocalization.CreateWithLocalized(
            new Dictionary<string, string>
            {
                ["world-tv.toast.title"] = "Local toast"
            });

        Assert.Equal("Da Fei Yu", text.HostName);
        Assert.DoesNotContain("world-tv.host.name", text.HostName);
        Assert.False(string.IsNullOrWhiteSpace(text.Get("world-tv.missing-for-test")));
        Assert.DoesNotContain("world-tv.missing-for-test", text.Get("world-tv.missing-for-test"));
    }

    [Fact]
    public void FormattingReplacesTokensAndNeverLeavesPlaceholders()
    {
        WorldChannelText text = TestLocalization.Create("en");

        string title = text.Get(
            "world-tv.fact.title",
            new Dictionary<string, string>
            {
                ["program"] = "World News",
                ["location"] = "Zuzu City"
            });

        Assert.Equal("World News · Zuzu City", title);
        Assert.DoesNotContain("{{", title);
        Assert.DoesNotContain("}}", title);
    }
    [Fact]
    public void ToastAndHudShortTextUsesLocalizedTemplates()
    {
        WorldChannelText english = TestLocalization.Create("en");
        WorldChannelText chinese = TestLocalization.Create("zh");

        string englishToast = english.Get("world-tv.toast.title", new Dictionary<string, string>
        {
            ["host"] = english.HostName
        });
        string chineseToast = chinese.Get("world-tv.toast.title", new Dictionary<string, string>
        {
            ["host"] = chinese.HostName
        });

        Assert.Equal("Today's News · Da Fei Yu", englishToast);
        Assert.Equal("今日新闻 · 大肥鱼", chineseToast);
        Assert.Equal("Market effect", english.Get("world-tv.hud.title"));
        Assert.Equal("市场影响", chinese.Get("world-tv.hud.title"));
        Assert.Equal("New report from Zuzu City", english.Get("world-tv.toast.fallback", new Dictionary<string, string>
        {
            ["location"] = "Zuzu City"
        }));
    }
    [Fact]
    public void AppBrandKeysRemainUnchangedInThisStage()
    {
        WorldChannelText english = TestLocalization.Create("en");
        WorldChannelText chinese = TestLocalization.Create("zh");

        Assert.Equal("World TV", english.Get("world-tv.app.name"));
        Assert.Equal("世界电视", chinese.Get("world-tv.app.name"));
    }

    [Fact]
    public void TopicSeparatorUsesTheCurrentLanguage()
    {
        Assert.Equal(", ", TestLocalization.Create("en").TopicSeparator);
        Assert.Equal("、", TestLocalization.Create("zh").TopicSeparator);
    }

    [Fact]
    public void DistributionLabelKeysExistInBothLanguages()
    {
        WorldChannelText english = TestLocalization.Create("en");
        WorldChannelText chinese = TestLocalization.Create("zh");

        Assert.Equal("Coverage: public broadcast", english.Get("world-tv.reach.public"));
        Assert.Equal("覆盖范围：公开播报", chinese.Get("world-tv.reach.public"));
        Assert.Equal(
            "Coverage: private word · known to Jodi",
            english.Get("world-tv.reach.targeted.named", new Dictionary<string, string> { ["names"] = "Jodi" }));
        Assert.Equal(
            "Likely audience: Jodi",
            english.Get("world-tv.audience.targeted.named", new Dictionary<string, string> { ["names"] = "Jodi" }));
        Assert.Equal(
            "可能受众人群：Jodi",
            chinese.Get("world-tv.audience.targeted.named", new Dictionary<string, string> { ["names"] = "Jodi" }));
        Assert.Equal("Coverage: public broadcast", english.Get("world-tv.audience.public"));
        Assert.Equal("传播范围：公开短讯", chinese.Get("world-tv.audience.public-brief"));
        Assert.Equal("Likely audience: not yet confirmed", english.Get("world-tv.audience.targeted.unnamed"));
        Assert.Equal("可能受众人群：尚未确认", chinese.Get("world-tv.audience.targeted.unnamed"));
    }}
