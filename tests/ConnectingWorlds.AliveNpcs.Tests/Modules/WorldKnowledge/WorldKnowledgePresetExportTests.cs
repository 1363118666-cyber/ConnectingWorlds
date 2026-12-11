using System;
using System.Collections.Generic;
using System.Text.Json;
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
        string json = JsonSerializer.Serialize(pack);
        WorldKnowledgePresetPack shared =
            JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json)!;
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, shared, "en");

        Assert.Equal(2, result.Added);
        Assert.Equal(source.Entries[0].Content, destination.Entries[0].Content);
        Assert.Equal(source.Entries[1].Content, destination.Entries[1].Content);
        Assert.Equal("world-knowledge-player-export", destination.Entries[0].SourcePresetId);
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
        string json = JsonSerializer.Serialize(pack);
        WorldKnowledgePresetPack shared =
            JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json)!;
        var destination = new WorldKnowledgeSaveData();

        WorldKnowledgePresetImportResult result =
            WorldKnowledgePresetImporter.Import(destination, shared, "zh");

        WorldKnowledgeCategoryDefinition category = Assert.Single(destination.CustomCategories);
        Assert.Equal("人物", category.Name);
        Assert.Equal(category.Id, Assert.Single(destination.Entries).CategoryId);
        Assert.Equal(1, result.Added);
    }
}
