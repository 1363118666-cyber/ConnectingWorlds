using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class ProductNameKnowledgeServiceTests
{
    private const string KnowledgeId = "world-commerce.product.camera.morrow-vale-m2";

    [Fact]
    public void Save_KeepsCustomNameAndMergesItIntoExistingKnowledgeKeywords()
    {
        var state = new WorldCommerceSaveData();
        var bridge = new FakeBridge();
        bridge.Entries[KnowledgeId] = new WorldKnowledgeBridgeEntry
        {
            Id = KnowledgeId,
            Content = "Player-edited background",
            Keywords = new List<string> { "\u76F8\u673A", "camera" },
            MatchMode = WorldKnowledgeBridgeMatchMode.All,
            Enabled = false
        };

        ProductDisplayNameUpdateResult result = ProductNameKnowledgeService.Save(
            state,
            Offer(),
            "\u8001\u83AB\u65C1\u8F74",
            bridge,
            () => true);

        Assert.Equal(ProductNameOverrideStatus.Saved, result.NameStatus);
        Assert.Equal(ProductNameKnowledgeSyncStatus.Saved, result.KnowledgeStatus);
        Assert.Equal("\u8001\u83AB\u65C1\u8F74", state.ProductNameOverrides["camera.morrow-vale-m2"]);

        WorldKnowledgeBridgeEntry saved = bridge.Entries[KnowledgeId];
        Assert.Equal("Player-edited background", saved.Content);
        Assert.Equal(WorldKnowledgeBridgeMatchMode.All, saved.MatchMode);
        Assert.False(saved.Enabled);
        Assert.Equal(new[] { "\u76F8\u673A", "camera", "\u8001\u83AB\u65C1\u8F74" }, saved.Keywords);
    }

    [Fact]
    public void Save_RepairsMissingCommerceSourceAfterRename()
    {
        var state = new WorldCommerceSaveData();
        var bridge = new FakeBridge();
        bridge.Entries[KnowledgeId] = new WorldKnowledgeBridgeEntry
        {
            Id = KnowledgeId,
            Content = "Player-edited background",
            Keywords = new List<string> { "camera" },
            SourcePresetId = "",
            SourcePresetVersion = 1,
            SourceLocale = "en"
        };

        ProductDisplayNameUpdateResult result = ProductNameKnowledgeService.Save(
            state,
            Offer(),
            "\u8001\u83AB\u65C1\u8F74",
            bridge,
            () => true);

        Assert.Equal(ProductNameKnowledgeSyncStatus.Saved, result.KnowledgeStatus);
        WorldKnowledgeBridgeEntry saved = bridge.Entries[KnowledgeId];
        Assert.Equal("world-commerce", saved.SourcePresetId);
        Assert.Equal(1, saved.SourcePresetVersion);
        Assert.Equal("en", saved.SourceLocale);
    }
    [Fact]
    public void Save_KeepsNameWhenWorldKnowledgeIsUnavailable()
    {
        var state = new WorldCommerceSaveData();
        var bridge = new FakeBridge { IsAvailable = false };

        ProductDisplayNameUpdateResult result = ProductNameKnowledgeService.Save(
            state,
            Offer(),
            "\u8001\u83AB\u65C1\u8F74",
            bridge,
            () => true);

        Assert.Equal(ProductNameOverrideStatus.Saved, result.NameStatus);
        Assert.Equal(ProductNameKnowledgeSyncStatus.Unavailable, result.KnowledgeStatus);
        Assert.Equal("\u8001\u83AB\u65C1\u8F74", state.ProductNameOverrides["camera.morrow-vale-m2"]);
        Assert.Empty(bridge.Saved);
    }

    [Fact]
    public void Save_DoesNotTouchKnowledgeWhenNameCannotBePersisted()
    {
        var state = new WorldCommerceSaveData();
        var bridge = new FakeBridge();

        ProductDisplayNameUpdateResult result = ProductNameKnowledgeService.Save(
            state,
            Offer(),
            "\u8001\u83AB\u65C1\u8F74",
            bridge,
            () => false);

        Assert.Equal(ProductNameOverrideStatus.PersistenceFailed, result.NameStatus);
        Assert.Equal(ProductNameKnowledgeSyncStatus.NotRequested, result.KnowledgeStatus);
        Assert.Empty(state.ProductNameOverrides);
        Assert.Empty(bridge.Saved);
    }

    [Fact]
    public void Save_ReportsKnowledgeFailureAfterNameWasPersisted()
    {
        var state = new WorldCommerceSaveData();
        var bridge = new FakeBridge { SaveStatus = WorldKnowledgeBridgeSaveStatus.SaveFailed };

        ProductDisplayNameUpdateResult result = ProductNameKnowledgeService.Save(
            state,
            Offer(),
            "\u8001\u83AB\u65C1\u8F74",
            bridge,
            () => true);

        Assert.Equal(ProductNameOverrideStatus.Saved, result.NameStatus);
        Assert.Equal(ProductNameKnowledgeSyncStatus.Failed, result.KnowledgeStatus);
        Assert.Equal("\u8001\u83AB\u65C1\u8F74", state.ProductNameOverrides["camera.morrow-vale-m2"]);
    }

    private static ProductOffer Offer()
    {
        var catalog = ProductCatalog.Create(
            new ProductCatalogData
            {
                Categories = new List<string> { "photography" },
                Products = new List<ProductDefinition>
                {
                    new()
                    {
                        ProductId = "camera.morrow-vale-m2",
                        CategoryId = "photography",
                        Price = 2400,
                        DeliveryDays = 3,
                        RetentionDays = 14,
                        KnowledgeId = KnowledgeId,
                        KnowledgeVersion = 1
                    }
                }
            },
            new WorldCommerceContentData
            {
                Products = new Dictionary<string, ProductContent>
                {
                    ["camera.morrow-vale-m2"] = new()
                    {
                        Name = "Morrow & Vale M2",
                        Description = "Description",
                        StyleName = "Style",
                        KnowledgeSummary = "Background",
                        KnowledgeTitle = "Camera",
                        Keywords = new List<string> { "camera", "\u76F8\u673A" },
                        MemoryTemplate = "{player} gave {npc} {product}."
                    }
                }
            },
            new Dictionary<string, WorldCommerceContentData>());
        Assert.True(catalog.TryGet("camera.morrow-vale-m2", "en", out ProductOffer? offer));
        return offer!;
    }

    private sealed class FakeBridge : IWorldKnowledgeEntryBridge
    {
        public bool IsAvailable { get; set; } = true;
        public WorldKnowledgeBridgeSaveStatus SaveStatus { get; set; } = WorldKnowledgeBridgeSaveStatus.Saved;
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
            if (this.SaveStatus == WorldKnowledgeBridgeSaveStatus.Saved)
                this.Entries[entry.Id] = entry.Clone();
            return new WorldKnowledgeBridgeSaveResult
            {
                Status = this.SaveStatus,
                Entry = this.SaveStatus == WorldKnowledgeBridgeSaveStatus.Saved ? entry.Clone() : null
            };
        }

        public WorldKnowledgeBridgePreview Preview(string npcName, string text)
        {
            return new WorldKnowledgeBridgePreview();
        }
    }
}