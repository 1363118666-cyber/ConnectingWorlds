using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LocalizationPersistenceTests
{
    [Fact]
    public void SaveKeysRemainStable()
    {
        Assert.Equal("world-tv", WorldChannelSaveKeys.Tv);
        Assert.Equal("world-facts", WorldChannelSaveKeys.Facts);
        Assert.Equal("world-price-effects", WorldChannelSaveKeys.PriceEffects);
        Assert.Equal("world-tv-unsaved", WorldChannelSaveKeys.PendingEpisode);
    }

    [Fact]
    public void DateFieldsSurviveSerializationUnchanged()
    {
        var episode = new TvEpisode
        {
            Id = "world_news_2_fall_13",
            Year = 2,
            Season = "fall",
            Day = 13
        };

        string json = JsonSerializer.Serialize(episode);
        TvEpisode restored = JsonSerializer.Deserialize<TvEpisode>(json)!;

        Assert.Equal(2, restored.Year);
        Assert.Equal("fall", restored.Season);
        Assert.Equal(13, restored.Day);
        Assert.Equal("world_news_2_fall_13", restored.Id);
    }
}
