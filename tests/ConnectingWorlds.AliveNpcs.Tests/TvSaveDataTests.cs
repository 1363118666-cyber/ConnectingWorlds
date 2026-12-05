using System.Collections.Generic;
using System.Text.Json;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TvSaveDataTests
{
    [Fact]
    public void SaveData_TracksSettledLotteryIds()
    {
        Assert.NotNull(typeof(TvSaveData).GetProperty("SettledLotteryIds"));
    }

    [Fact]
    public void Normalize_UpgradesSchemaForSettledLotteryState()
    {
        var state = new TvSaveData { SchemaVersion = 6 };

        state.Normalize();

        Assert.Equal(9, state.SchemaVersion);
    }

    [Fact]
    public void Normalize_TrimsAndDeduplicatesSettledLotteryIds()
    {
        var state = new TvSaveData
        {
            SettledLotteryIds = new List<string> { " lottery:a ", "", "lottery:a", "lottery:b" }
        };

        state.Normalize();

        Assert.Equal(new[] { "lottery:a", "lottery:b" }, state.SettledLotteryIds);
    }

    [Fact]
    public void Deserialize_LegacyEpisodeDefaultsToPublicAndNoAudience()
    {
        const string json = "{\"SchemaVersion\":7,\"Episodes\":{\"world_news_1_spring_1\":{\"Id\":\"world_news_1_spring_1\",\"ProgramId\":\"world_news\"}}}";

        TvSaveData state = JsonSerializer.Deserialize<TvSaveData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        state.Normalize();

        Assert.Equal(9, state.SchemaVersion);
        TvEpisode episode = state.Episodes["world_news_1_spring_1"];
        Assert.Equal(WorldFactVisibility.Public, episode.Visibility);
        Assert.Null(episode.TargetedAudience);
    }

    [Fact]
    public void Deserialize_LegacyFactDefaultsToPublicVisibility()
    {
        const string json = "{\"SchemaVersion\":3,\"Facts\":[{\"Id\":\"tv:world_news_1_spring_1\",\"SourceType\":\"tv\"}]}";

        WorldFactSaveData state = JsonSerializer.Deserialize<WorldFactSaveData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        state.Normalize();

        Assert.Equal(4, state.SchemaVersion);
        Assert.Equal(WorldFactVisibility.Public, state.Facts[0].Visibility);
    }

    [Fact]
    public void Deserialize_LegacyEpisodeGetsPublicStandard()
    {
        const string json = "{\"SchemaVersion\":8,\"Episodes\":{\"e\":{\"Id\":\"e\",\"ProgramId\":\"world_news\"}}}";

        TvSaveData state = JsonSerializer.Deserialize<TvSaveData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        state.Normalize();

        Assert.Equal(9, state.SchemaVersion);
        Assert.Equal(NewsReach.Public, state.Episodes["e"].Reach);
        Assert.Equal(NewsLayout.Standard, state.Episodes["e"].Layout);
    }

    [Fact]
    public void Deserialize_LegacyTargetedAudienceMigratesToTargeted()
    {
        const string json = "{\"SchemaVersion\":8,\"Episodes\":{\"targeted\":{\"Id\":\"targeted\",\"Visibility\":1,\"TargetedAudience\":{\"EpisodeId\":\"targeted\",\"AnchorNpcName\":\"Emily\",\"CircleId\":\"sisters\",\"Recipients\":[{\"NpcName\":\"Emily\",\"Role\":0}]}}}}";

        TvSaveData state = JsonSerializer.Deserialize<TvSaveData>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        state.Normalize();

        TvEpisode episode = state.Episodes["targeted"];
        Assert.Equal(NewsReach.Targeted, episode.Reach);
        Assert.Equal(NewsLayout.Standard, episode.Layout);
        Assert.Equal(WorldFactVisibility.ProgramOnly, episode.Visibility);
    }}
