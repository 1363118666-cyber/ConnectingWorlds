using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceKnowledgeCatalogTests
{
    [Fact]
    public void CategoriesStartWithAllBuiltInsThenCustomCategoriesFromWorldKnowledge()
    {
        IReadOnlyList<PlaceKnowledgeCategory> categories = PlaceKnowledgeCatalog.BuildCategories(
            new[]
            {
                new WorldKnowledgeBridgeCategory { Id = "custom-people", Name = "Characters" }
            });

        Assert.Equal(
            new[]
            {
                WorldKnowledgeBridgeCategoryIds.All,
                WorldKnowledgeBridgeCategoryIds.Location,
                WorldKnowledgeBridgeCategoryIds.Commerce,
                WorldKnowledgeBridgeCategoryIds.Other,
                "custom-people"
            },
            categories.Select(category => category.Id));
        Assert.Equal("Characters", categories.Last().CustomName);
        Assert.False(categories.Last().IsBuiltIn);
    }

    [Fact]
    public void FilteringUsesTheWorldKnowledgeStableCategoryId()
    {
        var entries = new[]
        {
            Entry("place", WorldKnowledgeBridgeCategoryIds.Location),
            Entry("goods", WorldKnowledgeBridgeCategoryIds.Commerce),
            Entry("people", "custom-people")
        };

        Assert.Equal(
            new[] { "people" },
            PlaceKnowledgeCatalog.Filter(entries, "custom-people").Select(entry => entry.Id));
        Assert.Equal(3, PlaceKnowledgeCatalog.Filter(entries, WorldKnowledgeBridgeCategoryIds.All).Count);
    }

    private static WorldKnowledgeBridgeEntry Entry(string id, string categoryId) => new()
    {
        Id = id,
        CategoryId = categoryId,
        Title = id,
        Content = id + " facts",
        Keywords = new List<string> { id },
        Enabled = true
    };
}
