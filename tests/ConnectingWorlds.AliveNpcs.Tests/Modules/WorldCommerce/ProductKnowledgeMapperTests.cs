using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class ProductKnowledgeMapperTests
{
    [Fact]
    public void FromOffer_UsesStableKnowledgeIdAndOwnershipFields()
    {
        ProductOffer offer = Offer();

        WorldKnowledgeBridgeEntry entry = ProductKnowledgeMapper.FromOffer(offer, "zh");

        Assert.Equal("world-commerce.product.camera", entry.Id);
        Assert.Equal("Camera background", entry.Content);
        Assert.Equal("Camera", entry.Title);
        Assert.Equal(new[] { "camera", "snapshot" }, entry.Keywords);
        Assert.Equal(WorldKnowledgeBridgeMatchMode.All, entry.MatchMode);
        Assert.True(entry.Enabled);
        Assert.Equal("world-commerce", entry.SourcePresetId);
        Assert.Equal(3, entry.SourcePresetVersion);
        Assert.Equal("zh", entry.SourceLocale);
    }

    [Fact]
    public void FromOffer_UsesActualFallbackContentLocale()
    {
        ProductOffer offer = Offer("en");

        WorldKnowledgeBridgeEntry entry = ProductKnowledgeMapper.FromOffer(offer, "de");

        Assert.Equal("en", entry.SourceLocale);
    }

    [Fact]
    public void FromOffer_DoesNotCopyPriceOrOrderStateIntoKnowledge()
    {
        WorldKnowledgeBridgeEntry entry = ProductKnowledgeMapper.FromOffer(Offer(), "en");

        Assert.DoesNotContain("100", entry.Content);
        Assert.DoesNotContain("Order", entry.Content);
    }

    private static ProductOffer Offer(string contentLocale = "")
    {
        return new ProductOffer
        {
            Definition = new ProductDefinition
            {
                ProductId = "camera",
                CategoryId = "gift",
                Price = 100,
                DeliveryDays = 1,
                RetentionDays = 7,
                KnowledgeId = "world-commerce.product.camera",
                KnowledgeVersion = 3,
                KnowledgeMatchMode = "All",
                Enabled = true
            },
            Content = new ProductContent
            {
                Name = "Camera",
                Description = "Description",
                StyleName = "Style",
                KnowledgeSummary = "Camera background",
                KnowledgeTitle = "Camera",
                Keywords = new List<string> { "camera", "snapshot" },
                MemoryTemplate = "{player} gave {npc} {product}."
            },
            ContentLocale = contentLocale
        };
    }
}