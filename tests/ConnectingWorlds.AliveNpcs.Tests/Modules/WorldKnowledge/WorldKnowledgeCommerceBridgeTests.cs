using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldKnowledge;

public sealed class WorldKnowledgeCommerceBridgeTests
{
    [Theory]
    [InlineData(300)]
    [InlineData(475)]
    public void BridgeEntryMigratesEveryLegacyDefaultLimitToTheExpandedLimit(int legacyLimit)
    {
        var entry = new WorldKnowledgeBridgeEntry { MaxChars = legacyLimit };

        entry.Normalize();

        Assert.Equal(2_000, WorldKnowledgeBridgeEntry.DefaultMaxChars);
        Assert.Equal(WorldKnowledgeBridgeEntry.DefaultMaxChars, entry.MaxChars);
    }
    [Fact]
    public void SaveEntry_AddsThenUpdatesSameId()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries);

        WorldKnowledgeBridgeSaveResult added = bridge.SaveEntry(Entry("world-commerce.product.camera", "Camera background"));
        WorldKnowledgeBridgeSaveResult updated = bridge.SaveEntry(Entry("world-commerce.product.camera", "Updated background"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, added.Status);
        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, updated.Status);
        Assert.Single(entries);
        Assert.Equal("Updated background", entries[0].Content);
        Assert.Equal("world-commerce", entries[0].SourcePresetId);
    }

    [Fact]
    public void SaveEntry_ForcesCommerceSourcePreset()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries);
        WorldKnowledgeBridgeEntry payload = Entry(
            "world-commerce.product.camera",
            "Camera background");
        payload.SourcePresetId = "player-import";

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(payload);

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        WorldKnowledgeEntry saved = Assert.Single(entries);
        Assert.Equal("world-commerce", saved.SourcePresetId);
    }
    [Fact]
    public void SaveEntry_PreservesRequiredKnowledgeLinksThroughTheSharedBridge()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            new()
            {
                Id = "farmhouse",
                Content = "Farmhouse fact",
                Keywords = new List<string> { "farmhouse" }
            }
        };
        var bridge = CreateBridge(entries);
        WorldKnowledgeBridgeEntry kitchen = Entry("kitchen", "Kitchen fact");
        kitchen.RequiredKnowledgeIds = new List<string> { "farmhouse" };

        bridge.SaveEntry(kitchen);

        WorldKnowledgeBridgeEntry loaded = bridge.GetEntry("kitchen")!;
        Assert.Equal(new[] { "farmhouse" }, loaded.RequiredKnowledgeIds);
        Assert.Equal(new[] { "farmhouse" }, entries.Single(entry => entry.Id == "kitchen").RequiredKnowledgeIds);
    }

    [Fact]
    public void SaveEntry_UsesTheConfiguredOwnerSourcePreset()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries, sourcePresetId: "world-map");
        WorldKnowledgeBridgeEntry payload = Entry("world-map.location.place-a", "Map place fact");
        payload.SourcePresetId = "";

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(payload);

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        Assert.Equal("world-map", Assert.Single(entries).SourcePresetId);
    }
    [Fact]
    public void SaveEntry_RejectsInvalidPayload()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries);

        WorldKnowledgeBridgeSaveResult missingId = bridge.SaveEntry(Entry("", "Content"));
        WorldKnowledgeBridgeSaveResult missingContent = bridge.SaveEntry(Entry("id", ""));
        WorldKnowledgeBridgeSaveResult missingKeywords = bridge.SaveEntry(new WorldKnowledgeBridgeEntry
        {
            Id = "id",
            Content = "Content"
        });

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Invalid, missingId.Status);
        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Invalid, missingContent.Status);
        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Invalid, missingKeywords.Status);
        Assert.Empty(entries);
    }

    [Fact]
    public void SaveEntry_ReturnsUnavailableWhenStoreIsNotLoaded()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries, isAvailable: () => false);

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(Entry("id", "Content"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Unavailable, result.Status);
        Assert.Empty(entries);
    }

    [Fact]
    public void SaveEntry_ReturnsSaveFailedWhenStoreRejectsSave()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = new WorldKnowledgeCommerceBridge(
            () => true,
            () => entries.Select(entry => entry.Clone()).ToList(),
            _ => false,
            (_, _) => new WorldKnowledgeSelection());

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(Entry("id", "Content"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.SaveFailed, result.Status);
    }

    [Fact]
    public void SaveEntry_RollsBackInMemoryWhenPersistenceFails()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            new()
            {
                Id = "existing",
                Title = "Existing",
                Content = "Original",
                Keywords = new List<string> { "original" }
            }
        };
        var bridge = new WorldKnowledgeCommerceBridge(
            () => true,
            () => entries.Select(entry => entry.Clone()).ToList(),
            updated =>
            {
                entries.Clear();
                entries.AddRange(updated.Select(entry => entry.Clone()));
                return false;
            },
            (_, _) => new WorldKnowledgeSelection());

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(Entry("new-id", "New content"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.SaveFailed, result.Status);
        WorldKnowledgeEntry remaining = Assert.Single(entries);
        Assert.Equal("existing", remaining.Id);
        Assert.Equal("Original", remaining.Content);
    }

    [Fact]
    public void SaveEntry_ClearsTheFirstTransientEntryWhenPersistenceFails()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = new WorldKnowledgeCommerceBridge(
            () => true,
            () => entries.Select(entry => entry.Clone()).ToList(),
            updated =>
            {
                entries.Clear();
                entries.AddRange(updated.Select(entry => entry.Clone()));
                return false;
            },
            (_, _) => new WorldKnowledgeSelection());

        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(Entry("new-id", "New content"));

        Assert.Equal(WorldKnowledgeBridgeSaveStatus.SaveFailed, result.Status);
        Assert.Empty(entries);
    }

    [Fact]
    public void GetEntryAndPreview_ReturnCopiesOfCurrentData()
    {
        var entries = new List<WorldKnowledgeEntry>();
        var bridge = CreateBridge(entries);
        bridge.SaveEntry(Entry("id", "Content"));

        WorldKnowledgeBridgeEntry? entry = bridge.GetEntry("id");
        WorldKnowledgeBridgePreview preview = bridge.Preview("Haley", "camera");

        Assert.NotNull(entry);
        Assert.Equal("Camera", entry!.Title);
        Assert.Equal("camera", entry.Keywords[0]);
        Assert.Contains("prompt", preview.PromptBlock);
    }

    [Fact]
    public void CategoryAssignmentIsPreservedWhenAnotherModuleEditsTheEntry()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            new()
            {
                Id = "world-commerce.product.camera",
                CategoryId = "custom-people",
                Title = "Camera",
                Content = "Camera background",
                Keywords = new List<string> { "camera" },
                SourcePresetId = "world-commerce"
            }
        };
        var bridge = CreateBridge(entries);

        WorldKnowledgeBridgeEntry? before = bridge.GetEntry("world-commerce.product.camera");
        WorldKnowledgeBridgeEntry payload = Entry("world-commerce.product.camera", "Updated background");
        payload.CategoryId = "custom-people";
        WorldKnowledgeBridgeSaveResult result = bridge.SaveEntry(payload);

        Assert.Equal("custom-people", before!.CategoryId);
        Assert.Equal(WorldKnowledgeBridgeSaveStatus.Saved, result.Status);
        Assert.Equal("custom-people", Assert.Single(entries).CategoryId);
    }
    [Fact]
    public void ReadOnlyCatalogUsesWorldKnowledgeCategoryResolutionAndDefinitions()
    {
        var entries = new List<WorldKnowledgeEntry>
        {
            new()
            {
                Id = "world-map.location.park",
                Title = "Park",
                Content = "A quiet park",
                Keywords = new List<string> { "park" },
                Enabled = true,
                SourcePresetId = WorldKnowledgeBridgeSources.WorldMap
            },
            new()
            {
                Id = "custom-person",
                CategoryId = "custom-people",
                Title = "Person",
                Content = "A person fact",
                Keywords = new List<string> { "person" },
                Enabled = true
            }
        };
        var categories = new[]
        {
            new WorldKnowledgeCategoryDefinition { Id = "custom-people", Name = "Characters" }
        };
        var bridge = new WorldKnowledgeCommerceBridge(
            () => true,
            () => entries.Select(entry => entry.Clone()).ToList(),
            _ => true,
            (_, _) => new WorldKnowledgeSelection(),
            WorldKnowledgeBridgeSources.Commerce,
            () => categories,
            resolveCategoryIds: true);

        IReadOnlyList<WorldKnowledgeBridgeEntry> catalog = bridge.GetEntries();

        Assert.Equal(
            WorldKnowledgeBridgeCategoryIds.Location,
            catalog.Single(entry => entry.Id == "world-map.location.park").CategoryId);
        Assert.Equal("custom-people", catalog.Single(entry => entry.Id == "custom-person").CategoryId);
        Assert.Equal("Characters", Assert.Single(bridge.GetCategories()).Name);
    }

    private static WorldKnowledgeCommerceBridge CreateBridge(
        List<WorldKnowledgeEntry> entries,
        Func<bool>? isAvailable = null,
        string? sourcePresetId = null)
    {
        return new WorldKnowledgeCommerceBridge(
            isAvailable ?? (() => true),
            () => entries.Select(entry => entry.Clone()).ToList(),
            updated =>
            {
                entries.Clear();
                entries.AddRange(updated.Select(entry => entry.Clone()));
                return true;
            },
            (_, _) => new WorldKnowledgeSelection
            {
                PromptBlock = "prompt",
                Entries = new[]
                {
                    new WorldKnowledgeEntry { Id = "id", Title = "Camera", Content = "Content" }
                }
            },
            sourcePresetId ?? WorldKnowledgeBridgeSources.Commerce);
    }

    private static WorldKnowledgeBridgeEntry Entry(string id, string content)
    {
        return new WorldKnowledgeBridgeEntry
        {
            Id = id,
            Title = "Camera",
            Content = content,
            Keywords = new List<string> { "camera" },
            MatchMode = WorldKnowledgeBridgeMatchMode.Any,
            Enabled = true,
            SourcePresetId = "world-commerce",
            SourcePresetVersion = 1,
            SourceLocale = "en"
        };
    }
}