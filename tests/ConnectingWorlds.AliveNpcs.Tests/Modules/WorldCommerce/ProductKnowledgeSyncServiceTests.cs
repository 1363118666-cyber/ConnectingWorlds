using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class ProductKnowledgeSyncServiceTests
{
    [Fact]
    public void Sync_AddsMissingProductKnowledgeOnly()
    {
        var bridge = new FakeBridge();
        ProductCatalog catalog = Catalog("camera", "sword");

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "en", bridge);

        Assert.Equal(ProductKnowledgeSyncStatus.Completed, result.Status);
        Assert.Equal(2, result.Added);
        Assert.Equal(0, result.Skipped);
        Assert.Equal(0, result.Failed);
        Assert.Equal(2, bridge.Saved.Count);
    }

    [Fact]
    public void Sync_UsesLocalizedProductContentForRequestedLocale()
    {
        var localized = new Dictionary<string, WorldCommerceContentData>
        {
            ["zh"] = new()
            {
                Products = new Dictionary<string, ProductContent>
                {
                    ["camera"] = new()
                    {
                        Name = "\u76F8\u673A",
                        Description = "\u63CF\u8FF0",
                        StyleName = "\u6B3E\u5F0F",
                        KnowledgeSummary = "\u4E2D\u6587\u80CC\u666F",
                        KnowledgeTitle = "\u4E2D\u6587\u6807\u9898",
                        Keywords = new List<string> { "\u76F8\u673A" },
                        MemoryTemplate = "{player} gave {npc} {product}."
                    }
                }
            }
        };
        var bridge = new FakeBridge();
        ProductCatalog catalog = Catalog(new[] { "camera" }, localized);

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "zh", bridge);

        Assert.Equal(ProductKnowledgeSyncStatus.Completed, result.Status);
        WorldKnowledgeBridgeEntry entry = Assert.Single(bridge.Saved);
        Assert.Equal("\u4E2D\u6587\u6807\u9898", entry.Title);
        Assert.Equal("\u4E2D\u6587\u80CC\u666F", entry.Content);
        Assert.Equal("zh", entry.SourceLocale);
    }

    [Fact]
    public void Sync_DoesNotOverwriteAnExistingPlayerEntry()
    {
        var bridge = new FakeBridge();
        bridge.Entries["world-commerce.product.camera"] = new WorldKnowledgeBridgeEntry
        {
            Id = "world-commerce.product.camera",
            Content = "Player-edited background",
            Keywords = new List<string> { "camera" }
        };
        ProductCatalog catalog = Catalog("camera");

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "en", bridge);

        Assert.Equal(0, result.Added);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(bridge.Saved);
        Assert.Equal("Player-edited background", bridge.Entries["world-commerce.product.camera"].Content);
    }

    [Fact]
    public void Sync_UpgradesUntouchedPresetAndPreservesPlayerEdits()
    {
        var bridge = new FakeBridge();
        bridge.Entries["world-commerce.product.camera"] = new WorldKnowledgeBridgeEntry
        {
            Id = "world-commerce.product.camera",
            Title = "Old title",
            Content = "Background for camera",
            Keywords = new List<string> { "my keyword" },
            MatchMode = WorldKnowledgeBridgeMatchMode.All,
            Enabled = false,
            SourcePresetId = "world-commerce",
            SourcePresetVersion = 1,
            SourceLocale = "en"
        };
        ProductCatalog catalog = Catalog(
            new[] { "camera" },
            null,
            version: 2,
            knowledgeSummary: "Nameless camera background",
            previousSummaries: new[] { "Background for camera" });

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "en", bridge);

        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Added);
        WorldKnowledgeBridgeEntry saved = Assert.Single(bridge.Saved);
        Assert.Equal("Nameless camera background", saved.Content);
        Assert.Equal("world-commerce", saved.SourcePresetId);
        Assert.Equal(2, saved.SourcePresetVersion);
        Assert.Equal(new[] { "my keyword" }, saved.Keywords);
        Assert.Equal(WorldKnowledgeBridgeMatchMode.All, saved.MatchMode);
        Assert.False(saved.Enabled);
    }

    [Fact]
    public void Sync_DoesNotUpgradePresetContentThePlayerAlreadyEdited()
    {
        var bridge = new FakeBridge();
        bridge.Entries["world-commerce.product.camera"] = new WorldKnowledgeBridgeEntry
        {
            Id = "world-commerce.product.camera",
            Content = "My own camera lore",
            Keywords = new List<string> { "camera" },
            SourcePresetId = "world-commerce",
            SourcePresetVersion = 1,
            SourceLocale = "en"
        };
        ProductCatalog catalog = Catalog(
            new[] { "camera" },
            null,
            version: 2,
            knowledgeSummary: "Nameless camera background",
            previousSummaries: new[] { "Background for camera" });

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "en", bridge);

        Assert.Equal(0, result.Updated);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(bridge.Saved);
        Assert.Equal("My own camera lore", bridge.Entries["world-commerce.product.camera"].Content);
    }

    [Fact]
    public void Sync_ReportsUnavailableWithoutAttemptingWrites()
    {
        var bridge = new FakeBridge { IsAvailable = false };
        ProductCatalog catalog = Catalog("camera");

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(catalog, "en", bridge);

        Assert.Equal(ProductKnowledgeSyncStatus.Unavailable, result.Status);
        Assert.Empty(bridge.Saved);
    }

    private static ProductCatalog Catalog(params string[] ids)
    {
        return Catalog(ids, null);
    }

    private static ProductCatalog Catalog(
        string[] ids,
        IReadOnlyDictionary<string, WorldCommerceContentData>? localized,
        int version = 1,
        string? knowledgeSummary = null,
        IReadOnlyList<string>? previousSummaries = null)
    {
        var definitions = new List<ProductDefinition>();
        var content = new Dictionary<string, ProductContent>();
        foreach (string id in ids)
        {
            definitions.Add(new ProductDefinition
            {
                ProductId = id,
                CategoryId = "gift",
                Price = 100,
                DeliveryDays = 1,
                RetentionDays = 7,
                KnowledgeId = "world-commerce.product." + id,
                KnowledgeVersion = version,
                Enabled = true
            });
            content[id] = new ProductContent
            {
                Name = id,
                Description = "Description",
                StyleName = "Style",
                KnowledgeSummary = knowledgeSummary ?? "Background for " + id,
                KnowledgeTitle = id,
                Keywords = new List<string> { id },
                MemoryTemplate = "{player} gave {npc} {product}.",
                PreviousKnowledgeSummaries = previousSummaries is null
                    ? new List<string>()
                    : new List<string>(previousSummaries)
            };
        }

        return ProductCatalog.Create(
            new ProductCatalogData
            {
                Categories = new List<string> { "gift" },
                Products = definitions
            },
            new WorldCommerceContentData { Products = content },
            localized ?? new Dictionary<string, WorldCommerceContentData>());
    }

    private sealed class FakeBridge : IWorldKnowledgeEntryBridge
    {
        public bool IsAvailable { get; set; } = true;
        public Dictionary<string, WorldKnowledgeBridgeEntry> Entries { get; } =
            new(StringComparer.OrdinalIgnoreCase);
        public List<WorldKnowledgeBridgeEntry> Saved { get; } = new();

        public WorldKnowledgeBridgeEntry? GetEntry(string knowledgeId)
        {
            return this.Entries.TryGetValue(knowledgeId, out WorldKnowledgeBridgeEntry? entry)
                ? entry.Clone()
                : null;
        }

        public WorldKnowledgeBridgeSaveResult SaveEntry(WorldKnowledgeBridgeEntry entry)
        {
            this.Saved.Add(entry.Clone());
            this.Entries[entry.Id] = entry.Clone();
            return new WorldKnowledgeBridgeSaveResult
            {
                Status = WorldKnowledgeBridgeSaveStatus.Saved,
                Entry = entry.Clone()
            };
        }

        public WorldKnowledgeBridgePreview Preview(string npcName, string text)
        {
            return new WorldKnowledgeBridgePreview();
        }
    }
}
