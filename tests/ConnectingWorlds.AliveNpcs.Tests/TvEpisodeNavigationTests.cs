using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvEpisodeNavigationTests
{
    [Fact]
    public void SortNewestFirst_OrdersAcrossSeasonAndYearBoundaries()
    {
        TvEpisode[] episodes =
        {
            Episode("spring-1", 1, "spring", 1),
            Episode("winter-28", 1, "winter", 28),
            Episode("next-spring-1", 2, "spring", 1)
        };

        IReadOnlyList<TvEpisode> sorted = TvEpisodeNavigation.SortNewestFirst(episodes);

        Assert.Equal(
            new[] { "next-spring-1", "winter-28", "spring-1" },
            sorted.Select(episode => episode.Id));
    }

    [Fact]
    public void FindAdjacent_MovesToOlderAndNewerEpisodes()
    {
        IReadOnlyList<TvEpisode> episodes = TvEpisodeNavigation.SortNewestFirst(new[]
        {
            Episode("day-1", 1, "spring", 1),
            Episode("day-3", 1, "spring", 3),
            Episode("day-5", 1, "spring", 5)
        });

        TvEpisode? older = TvEpisodeNavigation.FindOlder(episodes, "day-3");
        TvEpisode? newer = TvEpisodeNavigation.FindNewer(episodes, "day-3");

        Assert.Equal("day-1", older?.Id);
        Assert.Equal("day-5", newer?.Id);
    }

    [Fact]
    public void FindAdjacent_ReturnsNullAtArchiveBoundaries()
    {
        IReadOnlyList<TvEpisode> episodes = TvEpisodeNavigation.SortNewestFirst(new[]
        {
            Episode("day-1", 1, "spring", 1),
            Episode("day-3", 1, "spring", 3)
        });

        Assert.Null(TvEpisodeNavigation.FindOlder(episodes, "day-1"));
        Assert.Null(TvEpisodeNavigation.FindNewer(episodes, "day-3"));
    }

    private static TvEpisode Episode(string id, int year, string season, int day)
    {
        return new TvEpisode
        {
            Id = id,
            ProgramId = "world_news",
            Year = year,
            Season = season,
            Day = day
        };
    }

    [Fact]
    public void ResolveDisplayed_KeepsSelectedOlderEpisode()
    {
        TvEpisode older = Episode("day-1", 1, "spring", 1);
        TvEpisode newer = Episode("day-2", 1, "spring", 2);
        IReadOnlyList<TvEpisode> episodes = TvEpisodeNavigation.SortNewestFirst(new[] { older, newer });

        TvEpisode? selected = TvEpisodeNavigation.ResolveDisplayed(episodes, "day-1", newer);

        Assert.Equal("day-1", selected?.Id);
    }
}
