using System.Collections.Generic;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldStoryAnchorSelectorTests
{
    [Fact]
    public void Select_PrefersLandmarkAndGroupMatchingAngleTags()
    {
        var location = new WorldLocation
        {
            Landmarks = new List<WorldLandmark>
            {
                new() { Name = "旧港口", Tags = new List<string> { "shipping" } },
                new() { Name = "中央市场", Tags = new List<string> { "trade" } }
            },
            Groups = new List<WorldGroup>
            {
                new() { Name = "夜班船员", Tags = new List<string> { "shipping" } },
                new() { Name = "集市商人", Tags = new List<string> { "trade" } }
            }
        };

        WorldStoryAnchors anchors = WorldStoryAnchorSelector.Select(
            location,
            new List<string> { "trade" },
            "seed");

        Assert.Equal("中央市场", anchors.Landmark?.Name);
        Assert.Equal("集市商人", anchors.Group?.Name);
    }
}
