using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class WorldCommerceSearchTests
{
    [Fact]
    public void FilterProducts_MatchesCurrentNameOfficialNameAndKeywords()
    {
        ProductOffer camera = Product(
            "camera",
            "Morrow & Vale M2",
            "\u65C1\u8F74",
            "rangefinder");
        ProductOffer film = Product(
            "film",
            "Sunmill Color 400",
            "\u80F6\u5377",
            "35mm");
        var products = new[] { camera, film };

        Assert.Same(camera, Assert.Single(WorldCommerceSearch.FilterProducts(
            products,
            "\u8001\u83AB\u65C1\u8F74",
            product => product.Definition.ProductId == "camera" ? "\u8001\u83AB\u65C1\u8F74" : "400")));
        Assert.Same(camera, Assert.Single(WorldCommerceSearch.FilterProducts(products, "morrow", _ => "")));
        Assert.Same(camera, Assert.Single(WorldCommerceSearch.FilterProducts(products, "rangefinder", _ => "")));
        Assert.Same(film, Assert.Single(WorldCommerceSearch.FilterProducts(products, "sunmill 35mm", _ => "")));
    }

    [Fact]
    public void FilterProducts_RequiresEverySearchTermToMatch()
    {
        ProductOffer camera = Product("camera", "Morrow & Vale M2", "\u76F8\u673A", "rangefinder");

        Assert.Empty(WorldCommerceSearch.FilterProducts(new[] { camera }, "morrow film", _ => ""));
    }

    [Fact]
    public void FilterRecipients_MatchesDisplayNameAndInternalNameIgnoringCase()
    {
        var recipients = new[]
        {
            new CommerceRecipient("Haley", "\u6D77\u8389"),
            new CommerceRecipient("Abigail", "\u963F\u6BD4\u76D6\u5C14")
        };

        Assert.Equal("\u6D77\u8389", Assert.Single(WorldCommerceSearch.FilterRecipients(recipients, "\u6D77")).DisplayName);
        Assert.Equal("Abigail", Assert.Single(WorldCommerceSearch.FilterRecipients(recipients, "abig")).NpcName);
    }

    private static ProductOffer Product(string id, string officialName, params string[] keywords)
    {
        return new ProductOffer
        {
            Definition = new ProductDefinition
            {
                ProductId = id,
                CategoryId = "gift",
                Price = 100,
                DeliveryDays = 1,
                KnowledgeId = "world-commerce.product." + id,
                RetentionDays = 7,
                Enabled = true
            },
            Content = new ProductContent
            {
                Name = officialName,
                Description = "Description",
                StyleName = "Style",
                KnowledgeSummary = "Background",
                KnowledgeTitle = officialName,
                Keywords = new List<string>(keywords),
                MemoryTemplate = "{player} gave {npc} {product}."
            }
        };
    }
}