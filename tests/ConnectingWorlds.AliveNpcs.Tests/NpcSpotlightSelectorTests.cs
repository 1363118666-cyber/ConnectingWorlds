using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class NpcSpotlightSelectorTests
{
    [Fact]
    public void SelectName_ChoosesProfileWithMatchingInterest()
    {
        string? name = NpcSpotlightSelector.SelectName(
            Profiles(),
            new[] { "photography" },
            new[] { "Haley", "Abigail", "Willy" },
            _ => false,
            Array.Empty<string>(),
            "seed");

        Assert.Equal("Haley", name);
    }

    [Fact]
    public void SelectName_ReturnsNullWhenNoProfileMatches()
    {
        string? name = NpcSpotlightSelector.SelectName(
            Profiles(),
            new[] { "mining" },
            new[] { "Haley", "Willy" },
            _ => false,
            Array.Empty<string>(),
            "seed");

        Assert.Null(name);
    }

    [Fact]
    public void SelectName_ExcludesRecentlyUsedAndUnavailableNpcs()
    {
        string? name = NpcSpotlightSelector.SelectName(
            Profiles(),
            new[] { "art" },
            new[] { "Haley", "Emily" },
            npc => npc == "Emily",
            new[] { "Haley" },
            "seed");

        Assert.Null(name);
    }

    private static IReadOnlyList<NpcInterestProfile> Profiles()
    {
        return new List<NpcInterestProfile>
        {
            new() { NpcName = "Haley", InterestTags = new List<string> { "photography", "art" } },
            new() { NpcName = "Emily", InterestTags = new List<string> { "art", "fashion" } },
            new() { NpcName = "Abigail", InterestTags = new List<string> { "adventure" } }
        };
    }
}
