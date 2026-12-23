using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgePresetExportTests
{
    [Fact]
    public void ExportedPackCanBeSerializedSharedAndImported()
    {
        var source = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "place",
                    Title = "Zuzu City",
                    Content = "The city is beyond the valley.",
                    Keywords = new List<string> { "Zuzu City" }
                },
                new()
                {
                    Id = "person",
                    Title = "Aster",
                    Content = "Aster works at the railway station.",
                    Keywords = new List<string> { "Aster" }
                }
            }
        };

        WorldKnowledgePresetPack pack =
            WorldKnowledgePresetExporter.CreatePack("Farmer's notes", source.Entries);
        string json = JsonSerializer.Serialize(pack, JsonOptions());
        WorldKnowledgePresetPack shared =
            JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json, JsonOptions())!;
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, shared, "en");

        Assert.Equal(2, result.Added);
        Assert.Equal(source.Entries[0].Content, destination.Entries[0].Content);
        Assert.Equal(source.Entries[1].Content, destination.Entries[1].Content);
        Assert.Equal("world-knowledge-player-export", destination.Entries[0].SourcePresetId);
    }

    [Fact]
    public void ExportImportPreservesImplicitLocationAndCommerceCategories()
    {
        var source = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "place",
                    Content = "Place fact",
                    Keywords = new List<string> { "place" },
                    SourcePresetId = "world-channel-locations"
                },
                new()
                {
                    Id = "goods",
                    Content = "Goods fact",
                    Keywords = new List<string> { "goods" },
                    SourcePresetId = "world-commerce"
                }
            }
        };

        WorldKnowledgePresetPack pack =
            WorldKnowledgePresetExporter.CreatePack("Notes", source.Entries);
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImporter.Import(destination, pack, "en");

        Assert.Equal(
            WorldKnowledgeCategoryIds.Location,
            destination.Entries.Single(entry => entry.Id == "place").CategoryId);
        Assert.Equal(
            WorldKnowledgeCategoryIds.Commerce,
            destination.Entries.Single(entry => entry.Id == "goods").CategoryId);
    }

    [Fact]
    public void ExportImportPreservesRequiredKnowledgeLinks()
    {
        var source = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "farmhouse",
                    Content = "The farmhouse has a blue roof.",
                    Keywords = new List<string> { "farmhouse" }
                },
                new()
                {
                    Id = "kitchen",
                    Content = "The kitchen has an old stove.",
                    Keywords = new List<string> { "kitchen" },
                    RequiredKnowledgeIds = new List<string> { "farmhouse" }
                }
            }
        };

        WorldKnowledgePresetPack pack =
            WorldKnowledgePresetExporter.CreatePack("Notes", source.Entries);
        string json = JsonSerializer.Serialize(pack, JsonOptions());
        WorldKnowledgePresetPack shared =
            JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json, JsonOptions())!;
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImporter.Import(destination, shared, "en");

        WorldKnowledgeEntry kitchen = destination.Entries.Single(entry => entry.Id == "kitchen");
        Assert.Equal(new[] { "farmhouse" }, kitchen.RequiredKnowledgeIds);
    }

    [Fact]
    public void ImportRepairsTheCategoryOfAnExistingSameIdEntryWithoutOverwritingItsText()
    {
        var destination = new WorldKnowledgeSaveData
        {
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "person",
                    Content = "Locally edited fact",
                    Keywords = new List<string> { "person" },
                    SourcePresetId = "world-knowledge-player-export"
                }
            }
        };
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Categories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "person",
                    CategoryId = "custom-people",
                    Content = "Pack fact that must not replace the local edit",
                    Keywords = new List<string> { "person" }
                }
            }
        };

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, pack, "en");

        WorldKnowledgeEntry entry = Assert.Single(destination.Entries);
        Assert.Equal("custom-people", Assert.Single(destination.CustomCategories).Id);
        Assert.Equal("custom-people", entry.CategoryId);
        Assert.Equal("Locally edited fact", entry.Content);
        Assert.Equal(0, result.Added);
        Assert.Equal(1, result.Updated);
        Assert.Equal(0, result.Skipped);

        WorldKnowledgePresetImportResult repeated =
            WorldKnowledgePresetImporter.Import(destination, pack, "en");
        Assert.Equal(0, repeated.Added);
        Assert.Equal(0, repeated.Updated);
        Assert.Equal(1, repeated.Skipped);
        Assert.Equal("custom-people", Assert.Single(destination.Entries).CategoryId);
    }
    [Fact]
    public void ImportRepairDoesNotOverwriteAValidExistingCategory()
    {
        var destination = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-existing", Name = "Existing" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "other-entry",
                    CategoryId = WorldKnowledgeCategoryIds.Other,
                    Content = "Kept in other",
                    Keywords = new List<string> { "other" }
                },
                new()
                {
                    Id = "custom-entry",
                    CategoryId = "custom-existing",
                    Content = "Kept in existing custom category",
                    Keywords = new List<string> { "custom" }
                }
            }
        };
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Categories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-imported", Name = "Imported" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "other-entry",
                    CategoryId = "custom-imported",
                    Content = "Pack other",
                    Keywords = new List<string> { "other" }
                },
                new()
                {
                    Id = "custom-entry",
                    CategoryId = "custom-imported",
                    Content = "Pack custom",
                    Keywords = new List<string> { "custom" }
                }
            }
        };

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, pack, "en");

        Assert.Equal(WorldKnowledgeCategoryIds.Other, destination.Entries[0].CategoryId);
        Assert.Equal("custom-existing", destination.Entries[1].CategoryId);
        Assert.Equal(0, result.Updated);
        Assert.Equal(2, result.Skipped);
    }
    [Fact]
    public void ImportReusesAnExistingSameNameCategoryAndRemapsTheEntry()
    {
        var destination = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-existing", Name = "People" }
            }
        };
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Categories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-imported", Name = " people " }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "person",
                    CategoryId = "custom-imported",
                    Content = "Fact",
                    Keywords = new List<string> { "person" }
                }
            }
        };

        WorldKnowledgePresetImporter.Import(destination, pack, "en");

        Assert.Equal("custom-existing", Assert.Single(destination.CustomCategories).Id);
        Assert.Equal("custom-existing", Assert.Single(destination.Entries).CategoryId);
    }

    [Fact]
    public void ImportReusesAnExistingSameIdCategoryWithoutRenamingIt()
    {
        var destination = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "Local People" }
            }
        };
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Categories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "People" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "person",
                    CategoryId = "custom-people",
                    Content = "Fact",
                    Keywords = new List<string> { "person" }
                }
            }
        };

        WorldKnowledgePresetImporter.Import(destination, pack, "en");

        WorldKnowledgeCategoryDefinition category = Assert.Single(destination.CustomCategories);
        Assert.Equal("Local People", category.Name);
        Assert.Equal("custom-people", Assert.Single(destination.Entries).CategoryId);
    }

    [Fact]
    public void ImportKeepsBuiltInLocationAndCommerceAssignments()
    {
        var destination = new WorldKnowledgeSaveData();
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "place",
                    CategoryId = WorldKnowledgeCategoryIds.Location,
                    Content = "Place fact",
                    Keywords = new List<string> { "place" }
                },
                new()
                {
                    Id = "goods",
                    CategoryId = WorldKnowledgeCategoryIds.Commerce,
                    Content = "Goods fact",
                    Keywords = new List<string> { "goods" }
                }
            }
        };

        WorldKnowledgePresetImporter.Import(destination, pack, "en");

        Assert.Equal(
            WorldKnowledgeCategoryIds.Location,
            destination.Entries.Single(entry => entry.Id == "place").CategoryId);
        Assert.Equal(
            WorldKnowledgeCategoryIds.Commerce,
            destination.Entries.Single(entry => entry.Id == "goods").CategoryId);
    }

    [Fact]
    public void ImportFallsBackToOtherOnlyWhenTheCategoryIsUnknown()
    {
        var destination = new WorldKnowledgeSaveData();
        var pack = new WorldKnowledgePresetPack
        {
            Id = "shared-pack",
            Version = 1,
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "unknown",
                    CategoryId = "custom-not-defined",
                    Content = "Unknown category fact",
                    Keywords = new List<string> { "unknown" }
                }
            }
        };

        WorldKnowledgePresetImporter.Import(destination, pack, "en");

        Assert.Empty(destination.CustomCategories);
        Assert.Equal(WorldKnowledgeCategoryIds.Other, Assert.Single(destination.Entries).CategoryId);
    }
    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
    [Fact]
    public void ExportFileNameRemovesCharactersThatCannotBeSharedAcrossSystems()
    {
        string fileName =
            WorldKnowledgePresetExporter.CreateFileName("Farmer/Name", new DateTime(2026, 12, 4, 15, 30, 45));

        Assert.Equal("world-knowledge-Farmer-Name-20261204-153045.json", fileName);
    }
    [Fact]
    public void CustomCategoryAssignmentsSurviveAnExportAndImportRoundTrip()
    {
        var source = new WorldKnowledgeSaveData
        {
            CustomCategories = new List<WorldKnowledgeCategoryDefinition>
            {
                new() { Id = "custom-people", Name = "人物" }
            },
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = "person",
                    CategoryId = "custom-people",
                    Title = "Aster",
                    Content = "Aster works at the railway station.",
                    Keywords = new List<string> { "Aster" }
                }
            }
        };

        WorldKnowledgePresetPack pack =
            WorldKnowledgePresetExporter.CreatePack("Notes", source.Entries, source.CustomCategories);
        string json = JsonSerializer.Serialize(pack, JsonOptions());
        WorldKnowledgePresetPack shared =
            JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json, JsonOptions())!;
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, shared, "zh");

        WorldKnowledgeCategoryDefinition category = Assert.Single(destination.CustomCategories);
        Assert.Equal("人物", category.Name);
        Assert.Equal(category.Id, Assert.Single(destination.Entries).CategoryId);
        Assert.Equal(1, result.Added);
    }
}
