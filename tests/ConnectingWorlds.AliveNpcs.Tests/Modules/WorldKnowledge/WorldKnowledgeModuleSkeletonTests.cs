using System.IO;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeModuleSkeletonTests
{
    [Fact]
    public void SaveDataStartsAsAnEmptyLibrary()
    {
        var data = new WorldKnowledgeSaveData();

        data.Normalize();

        Assert.Equal(WorldKnowledgeSaveData.CurrentSchemaVersion, data.SchemaVersion);
        Assert.Empty(data.Entries);
        Assert.Equal("world-knowledge", WorldKnowledgeSaveKeys.Library);
    }

    [Fact]
    public void ModuleSkeletonUsesItsOwnPersistenceBoundary()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldKnowledge");
        string modulePath = Path.Combine(module, "WorldKnowledgeModule.cs");
        string storePath = Path.Combine(module, "Persistence", "WorldKnowledgeStore.cs");
        string persistencePath = Path.Combine(
            module,
            "Persistence",
            "SmapiWorldKnowledgePersistence.cs");

        Assert.True(File.Exists(modulePath));
        Assert.True(File.Exists(storePath));
        Assert.True(File.Exists(persistencePath));

        string moduleSource = File.ReadAllText(modulePath);
        string storeSource = File.ReadAllText(storePath);
        string persistenceSource = File.ReadAllText(persistencePath);
        Assert.Contains("WorldKnowledgeStore", moduleSource);
        Assert.Contains("SmapiWorldKnowledgePersistence", moduleSource);
        Assert.Contains("ClearRecoveryCacheAfterSuccessfulSave", moduleSource);
        Assert.Contains("ReadSaveData<WorldKnowledgeSaveData>", persistenceSource);
        Assert.Contains("WriteSaveData", persistenceSource);
        Assert.Contains("WriteGlobalData", persistenceSource);
        Assert.DoesNotContain("using AliveNpcs.", moduleSource);
        Assert.DoesNotContain("using AliveNpcs.", storeSource);
    }

    [Fact]
    public void ModEntryBootstrapsWorldKnowledgeAlongsideWorldChannel()
    {
        string root = FindModuleRoot();
        string source = File.ReadAllText(Path.Combine(root, "ModEntry.cs"));

        Assert.Contains("new WorldChannelModule", source);
        Assert.Contains("new WorldKnowledgeModule", source);
        Assert.True(source.Contains("WorldKnowledgeModule", System.StringComparison.Ordinal));
    }

    private static string FindModuleRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ConnectingWorlds.AliveNpcs");
            if (Directory.Exists(candidate))
                return candidate;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find src/ConnectingWorlds.AliveNpcs.");
    }
}
