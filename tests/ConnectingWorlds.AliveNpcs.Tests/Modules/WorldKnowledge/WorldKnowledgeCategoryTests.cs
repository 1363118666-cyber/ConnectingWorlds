using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeCategoryTests
{
    [Fact]
    public void ProductEntryNormalizationRestoresCommerceSource()
    {
        var entry = new WorldKnowledgeEntry
        {
            Id = "world-commerce.product.camera",
            Content = "Camera background",
            Keywords = new List<string> { "camera" },
            SourcePresetId = ""
        };

        entry.Normalize();

        Assert.Equal("world-commerce", entry.SourcePresetId);
    }
    [Theory]
    [InlineData("world-channel-locations", WorldKnowledgeCategory.Location)]
    [InlineData("world-map", WorldKnowledgeCategory.Location)]
    [InlineData("world-map.location.place-one", WorldKnowledgeCategory.Location)]
    [InlineData("world-commerce", WorldKnowledgeCategory.Commerce)]
    [InlineData("world-commerce.product.tea", WorldKnowledgeCategory.Commerce)]
    [InlineData("", WorldKnowledgeCategory.Other)]
    [InlineData("custom-note", WorldKnowledgeCategory.Other)]
    public void SourcePresetDeterminesTheCategory(string sourcePresetId, WorldKnowledgeCategory expected)
    {
        var entry = new WorldKnowledgeEntry { Id = "entry", SourcePresetId = sourcePresetId };

        Assert.Equal(expected, WorldKnowledgeSourceClassifier.Classify(entry));
    }



    [Theory]
    [InlineData("world-map.location.place-one", WorldKnowledgeCategory.Location)]
    [InlineData("world-commerce.product.tea", WorldKnowledgeCategory.Commerce)]
    [InlineData("world-location-zuzu-city", WorldKnowledgeCategory.Other)]
    [InlineData("player-note", WorldKnowledgeCategory.Other)]
    public void MissingSourceUsesOnlyKnownStableIdPrefixes(
        string id,
        WorldKnowledgeCategory expected)
    {
        var entry = new WorldKnowledgeEntry { Id = id, SourcePresetId = "" };

        Assert.Equal(expected, WorldKnowledgeSourceClassifier.Classify(entry));
    }

    [Fact]
    public void LocationAndCommerceEntriesGatherUnderTheirOwnTabs()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            Entry("location", "world-channel-locations", "market"),
            Entry("map", "world-map", "market"),
            Entry("commerce", "world-commerce", "market"),
            Entry("legacy", "", "market")
        };

        Assert.Equal(
            new[] { "location", "map" },
            WorldKnowledgeSourceClassifier.Filter(entries, WorldKnowledgeCategory.Location)
                .Select(entry => entry.Id));
        Assert.Equal(
            new[] { "commerce" },
            WorldKnowledgeSourceClassifier.Filter(entries, WorldKnowledgeCategory.Commerce)
                .Select(entry => entry.Id));
        Assert.Equal(
            new[] { "legacy" },
            WorldKnowledgeSourceClassifier.Filter(entries, WorldKnowledgeCategory.Other)
                .Select(entry => entry.Id));
        Assert.Equal(4, WorldKnowledgeSourceClassifier.Filter(entries, WorldKnowledgeCategory.All).Count);
    }

    [Fact]
    public void FilteringTheListDoesNotChangeKeywordMatching()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            Entry("location", "world-channel-locations", "market"),
            Entry("commerce", "world-commerce", "market")
        };
        var context = new WorldKnowledgeDialogueContext { PlayerMessage = "I visited the market." };

        WorldKnowledgeSelection before = WorldKnowledgeSelector.Select(entries, context);
        _ = WorldKnowledgeSourceClassifier.Filter(entries, WorldKnowledgeCategory.Commerce);
        WorldKnowledgeSelection after = WorldKnowledgeSelector.Select(entries, context);

        Assert.Equal(new[] { "commerce", "location" }, before.Entries.Select(entry => entry.Id));
        Assert.Equal(before.Entries.Select(entry => entry.Id), after.Entries.Select(entry => entry.Id));
    }

    private static WorldKnowledgeEntry Entry(string id, string source, string keyword)
    {
        return new WorldKnowledgeEntry
        {
            Id = id,
            Title = id,
            Content = id + " fact",
            Keywords = new List<string> { keyword },
            SourcePresetId = source
        };
    }
}