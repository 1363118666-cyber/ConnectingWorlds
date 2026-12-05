using ConnectingWorlds.AliveNpcs.Core.Localization;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class GameLanguageServiceTests
{
    [Theory]
    [InlineData("en", "en", "English", false)]
    [InlineData("zh-CN", "zh", "Chinese (中文)", false)]
    [InlineData("pt-BR", "pt", "Brazilian Portuguese (Português Brasileiro)", false)]
    [InlineData("de", "de", "German (Deutsch)", false)]
    public void KnownGameLocalesMapToPromptLanguages(
        string gameLocale,
        string promptLocale,
        string promptLanguage,
        bool isFallback)
    {
        GameLanguageSnapshot snapshot = GameLanguageResolver.Resolve(gameLocale);

        Assert.Equal(promptLocale, snapshot.PromptLocale);
        Assert.Equal(promptLanguage, snapshot.PromptLanguage);
        Assert.Equal(isFallback, snapshot.IsFallback);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("xx")]
    public void UnknownGameLocalesFallBackToEnglish(string? gameLocale)
    {
        GameLanguageSnapshot snapshot = GameLanguageResolver.Resolve(gameLocale);

        Assert.Equal("en", snapshot.PromptLocale);
        Assert.Equal("English", snapshot.PromptLanguage);
        Assert.True(snapshot.IsFallback);
    }

    [Fact]
    public void RefreshUpdatesTheSnapshotAndRaisesChangeOnce()
    {
        string locale = "en";
        var service = new GameLanguageService(() => locale);
        int changes = 0;
        service.Changed += _ => changes++;

        locale = "zh-CN";
        service.Refresh();
        service.Refresh();

        Assert.Equal("Chinese (中文)", service.Current.PromptLanguage);
        Assert.Equal(1, changes);
    }
}