using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelKnowledgeMatcherTests
{
    private static WorldKnowledgeBridgeEntry Entry(
        string id,
        string title,
        string content,
        params string[] keywords) => new()
    {
        Id = id,
        Title = title,
        Content = content,
        Keywords = new List<string>(keywords),
        Enabled = true,
        SourcePresetId = "world-channel-locations"
    };

    [Fact]
    public void FindBest_PrefersExactKeywordOverContentMention()
    {
        var entries = new[]
        {
            Entry("content", "Travel notes", "The desert is hot."),
            Entry("keyword", "Calico Desert", "A hot desert beyond the bus.", "desert")
        };

        WorldKnowledgeBridgeEntry? result = TravelKnowledgeMatcher.FindBest(entries, "Desert");

        Assert.NotNull(result);
        Assert.Equal("keyword", result!.Id);
    }

    [Fact]
    public void FindBest_IgnoresCommerceKnowledge()
    {
        var entries = new[]
        {
            new WorldKnowledgeBridgeEntry
            {
                Id = "product-desert",
                Title = "Desert",
                Content = "A product named Desert.",
                Keywords = new List<string> { "desert" },
                Enabled = true,
                SourcePresetId = "world-commerce"
            }
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "Desert"));
    }

    [Fact]
    public void FindBest_IgnoresDisabledAndEmptyEntries()
    {
        var entries = new[]
        {
            new WorldKnowledgeBridgeEntry { Id = "disabled", Title = "Desert", Content = "Text", Enabled = false },
            new WorldKnowledgeBridgeEntry { Id = "empty", Title = "Desert", Content = "", Enabled = true }
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "Desert"));
    }

    [Fact]
    public void FindBest_DoesNotMatchOnlyBecauseEntryHasLocationSource()
    {
        var entries = new[]
        {
            Entry("desert", "Calico Desert", "A hot desert beyond the bus.", "Calico Desert")
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "FarmHouse"));
    }

    [Fact]
    public void FindBest_DoesNotMatchLocationWordMentionedInContent()
    {
        var entries = new[]
        {
            Entry("grampleton", "Grampleton", "A small town beyond the valley.", "Grampleton")
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "Town"));
    }

    [Fact]
    public void FindBest_DoesNotMatchLocationFragmentInsideLongerWord()
    {
        var entries = new[]
        {
            Entry("regional-notes", "Regional notes", "Farmers bring vegetables to the market.", "market")
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "Farm"));
    }

    [Fact]
    public void FindBest_DoesNotMatchLocationFragmentInsideTitleWord()
    {
        var entries = new[]
        {
            Entry("springtown", "Springtown", "A quiet place.", "Springtown")
        };

        Assert.Null(TravelKnowledgeMatcher.FindBest(entries, "Town"));
    }

    [Fact]
    public void FindBest_AllowsContainedChineseKeyword()
    {
        var entries = new[]
        {
            Entry("desert", "卡利科沙漠", "山谷东边的炎热沙漠。", "卡利科沙漠")
        };

        WorldKnowledgeBridgeEntry? result = TravelKnowledgeMatcher.FindBest(entries, "沙漠");

        Assert.NotNull(result);
        Assert.Equal("desert", result!.Id);
    }

    [Theory]
    [InlineData("desert-zh", "卡利科沙漠", "卡利科沙漠", "沙漠")]
    [InlineData("desert-pt", "Deserto de Calico", "Calico", "Deserto de Calico")]
    public void FindBest_MatchesLocalizedAliasWhenInternalNameDoesNotMatch(
        string id,
        string title,
        string keyword,
        string localizedAlias)
    {
        var entries = new[]
        {
            Entry(id, title, "Localized location knowledge.", keyword)
        };

        WorldKnowledgeBridgeEntry? result = TravelKnowledgeMatcher.FindBest(
            entries,
            "Desert",
            localizedAlias);

        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
    }

    [Fact]
    public void Apply_CopiesEntrySnapshotAndFallsBackWhenMissing()
    {
        var destination = new TravelDestination();
        WorldKnowledgeBridgeEntry entry = Entry("desert", "Calico Desert", "A hot desert.", "desert", "cactus");

        TravelKnowledgeSnapshot.Apply(destination, entry, "Desert", "Default text", "Desert");

        Assert.Equal("desert", destination.KnowledgeEntryId);
        Assert.Equal("Calico Desert", destination.KnowledgeTitle);
        Assert.Equal("A hot desert.", destination.KnowledgeText);
        Assert.Equal(new[] { "desert", "cactus" }, destination.Keywords);

        var fallback = new TravelDestination();
        TravelKnowledgeSnapshot.Apply(fallback, null, "Desert", "Default text", "Desert");
        Assert.Equal("", fallback.KnowledgeEntryId);
        Assert.Equal("Desert", fallback.KnowledgeTitle);
        Assert.Equal("Default text", fallback.KnowledgeText);
        Assert.Equal(new[] { "Desert" }, fallback.Keywords);
    }
}