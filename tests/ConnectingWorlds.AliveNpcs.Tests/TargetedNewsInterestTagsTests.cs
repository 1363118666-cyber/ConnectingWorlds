using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class TargetedNewsInterestTagsTests
{
    [Fact]
    public void Build_UsesAngleAndGroupTagsWithoutEffect()
    {
        List<string> tags = TargetedNewsInterestTags.Build(
            new[] { "community", "retail" },
            new[] { "food", "community" },
            null);

        Assert.Equal(new[] { "community", "retail", "food" }, tags);
    }

    [Fact]
    public void Build_AddsEffectTagsAndDeduplicatesCaseInsensitively()
    {
        List<string> tags = TargetedNewsInterestTags.Build(
            new[] { "community" },
            new[] { "food" },
            new[] { "FOOD", "cooking" });

        Assert.Equal(new[] { "community", "food", "cooking" }, tags);
    }
}