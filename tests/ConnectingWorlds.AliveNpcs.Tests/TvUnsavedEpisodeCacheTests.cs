using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvUnsavedEpisodeCacheTests
{
    [Fact]
    public void Select_MatchingSaveAndDayReturnsPendingEpisode()
    {
        var cache = new TvUnsavedCacheData();
        cache.PendingBySave["save-a"] = Episode("world_news_1_spring_4");
        cache.PendingBySave["save-b"] = Episode("world_news_1_spring_4");

        TvEpisode? selected = TvUnsavedEpisodeSelection.Select(
            cache,
            saveKey: "save-a",
            expectedEpisodeId: "world_news_1_spring_4");

        Assert.Equal("world_news_1_spring_4", selected?.Id);
    }

    [Fact]
    public void Normalize_RepairsMissingDictionaryAndNormalizesEpisodeText()
    {
        var cache = new TvUnsavedCacheData
        {
            PendingBySave = null!
        };

        cache.Normalize();
        cache.PendingBySave["save-a"] = new TvEpisode
        {
            Id = " world_news_1_spring_4 ",
            ProgramId = " world_news ",
            Season = " spring ",
            Body = " cached "
        };
        cache.Normalize();

        TvEpisode episode = cache.PendingBySave["save-a"];
        Assert.Equal("world_news_1_spring_4", episode.Id);
        Assert.Equal("world_news", episode.ProgramId);
        Assert.Equal("spring", episode.Season);
        Assert.Equal("cached", episode.Body);
    }
    [Fact]
    public void Select_RejectsPendingEpisodeFromAnotherDay()
    {
        var cache = new TvUnsavedCacheData();
        cache.PendingBySave["save-a"] = Episode("world_news_1_spring_3");

        TvEpisode? selected = TvUnsavedEpisodeSelection.Select(
            cache,
            saveKey: "save-a",
            expectedEpisodeId: "world_news_1_spring_4");

        Assert.Null(selected);
    }

    [Fact]
    public void Select_DoesNotLeakBetweenSaves()
    {
        var cache = new TvUnsavedCacheData();
        cache.PendingBySave["save-a"] = Episode("world_news_1_spring_4");

        TvEpisode? selected = TvUnsavedEpisodeSelection.Select(
            cache,
            saveKey: "save-b",
            expectedEpisodeId: "world_news_1_spring_4");

        Assert.Null(selected);
    }

    private static TvEpisode Episode(string id)
    {
        return new TvEpisode
        {
            Id = id,
            ProgramId = "world_news",
            Year = 1,
            Season = "spring",
            Day = 4,
            Body = "cached"
        };
    }
}
