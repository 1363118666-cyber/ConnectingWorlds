using System;
using System.IO;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeLocalizationArchitectureTests
{
    [Fact]
    public void BuiltInKnowledgeUsesLocalizedPresetAssetsInsteadOfHardcodedChineseCatalog()
    {
        string root = FindModuleRoot();
        string legacyCatalog = Path.Combine(
            root,
            "Modules",
            "WorldKnowledge",
            "Application",
            "WorldKnowledgeDefaultCatalog.cs");
        string storePath = Path.Combine(
            root,
            "Modules",
            "WorldKnowledge",
            "Persistence",
            "WorldKnowledgeStore.cs");

        Assert.False(
            File.Exists(legacyCatalog),
            "Built-in knowledge must come from localized preset assets, not a hardcoded Chinese catalog.");
        Assert.DoesNotContain("WorldKnowledgeDefaultCatalog", File.ReadAllText(storePath));

        foreach (string locale in new[] { "default", "zh", "pt" })
        {
            Assert.True(File.Exists(Path.Combine(
                root,
                "assets",
                "world-knowledge",
                "presets",
                locale,
                "world_channel_locations.json")));
        }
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