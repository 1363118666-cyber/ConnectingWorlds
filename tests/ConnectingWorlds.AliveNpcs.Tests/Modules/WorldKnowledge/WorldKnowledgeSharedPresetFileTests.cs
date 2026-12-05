using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeSharedPresetFileTests
{
    [Fact]
    public void RenameChangesTheDisplayNameWithoutChangingEntries()
    {
        string root = CreateTempRoot();
        string imports = Path.Combine(root, "imports");
        Directory.CreateDirectory(imports);
        string path = Path.Combine(imports, "shared.json");
        WritePack(path, "Old Name", "place", "Old fact.");

        try
        {
            bool renamed = WorldKnowledgeSharedPresetFiles.TryRenameDisplayName(
                path,
                "  New Name  ",
                new[] { imports });

            Assert.True(renamed);
            string json = File.ReadAllText(path, Encoding.UTF8);
            WorldKnowledgePresetPack pack =
                JsonSerializer.Deserialize<WorldKnowledgePresetPack>(json)!;
            Assert.Equal("New Name", pack.Name);
            Assert.Single(pack.Entries);
            Assert.Equal("Old fact.", pack.Entries[0].Content);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void EmptyRenameIsRejected()
    {
        string root = CreateTempRoot();
        string imports = Path.Combine(root, "imports");
        Directory.CreateDirectory(imports);
        string path = Path.Combine(imports, "shared.json");
        WritePack(path, "Old Name", "place", "Old fact.");

        try
        {
            bool renamed = WorldKnowledgeSharedPresetFiles.TryRenameDisplayName(
                path,
                "   ",
                new[] { imports });

            Assert.False(renamed);
            WorldKnowledgePresetPack pack = JsonSerializer.Deserialize<WorldKnowledgePresetPack>(
                File.ReadAllText(path, Encoding.UTF8))!;
            Assert.Equal("Old Name", pack.Name);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void DeleteOnlyAcceptsFilesInsideSharedFolders()
    {
        string root = CreateTempRoot();
        string imports = Path.Combine(root, "imports");
        string outside = Path.Combine(root, "outside.json");
        Directory.CreateDirectory(imports);
        string shared = Path.Combine(imports, "shared.json");
        WritePack(shared, "Shared", "place", "Fact.");
        WritePack(outside, "Outside", "place", "Fact.");

        try
        {
            Assert.False(WorldKnowledgeSharedPresetFiles.TryDelete(outside, new[] { imports }));
            Assert.True(File.Exists(outside));

            Assert.True(WorldKnowledgeSharedPresetFiles.TryDelete(shared, new[] { imports }));
            Assert.False(File.Exists(shared));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempRoot()
    {
        string root = Path.Combine(
            Path.GetTempPath(),
            "cw-world-knowledge-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static void WritePack(string path, string name, string id, string content)
    {
        var pack = new WorldKnowledgePresetPack
        {
            SchemaVersion = 1,
            Id = "test-pack",
            Version = 1,
            Name = name,
            Entries = new List<WorldKnowledgeEntry>
            {
                new()
                {
                    Id = id,
                    Title = name,
                    Content = content,
                    Keywords = new List<string> { name }
                }
            }
        };
        File.WriteAllText(path, JsonSerializer.Serialize(pack), new UTF8Encoding(false));
    }
}