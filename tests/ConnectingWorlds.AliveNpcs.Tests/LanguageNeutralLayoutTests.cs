using System;
using System.IO;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LanguageNeutralLayoutTests
{
    [Fact]
    public void WorldTvBodyLineHeightDoesNotUseAChineseGlyphAsAMetric()
    {
        string root = FindModuleRoot();
        string state = File.ReadAllText(Path.Combine(
            root,
            "Modules",
            "WorldChannel",
            "Presentation",
            "WorldTvMenu.State.cs"));

        Assert.DoesNotContain("MeasureString(\"国\")", state);
        Assert.Contains("LineSpacing", state);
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