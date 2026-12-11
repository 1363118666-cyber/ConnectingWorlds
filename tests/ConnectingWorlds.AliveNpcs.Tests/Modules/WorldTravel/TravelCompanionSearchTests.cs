using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelCompanionSearchTests
{
    private static readonly TravelCompanionOption[] Options =
    {
        new("Abigail", "阿比盖尔"),
        new("Sebastian", "塞巴斯蒂安"),
        new("Emily", "艾米丽")
    };

    [Fact]
    public void Filter_MatchesLocalizedDisplayName()
    {
        var matches = TravelCompanionSearch.Filter(Options, "阿比");

        TravelCompanionOption match = Assert.Single(matches);
        Assert.Equal("Abigail", match.NpcName);
    }

    [Fact]
    public void Filter_MatchesInternalNameCaseInsensitively()
    {
        var matches = TravelCompanionSearch.Filter(Options, "sebas");

        TravelCompanionOption match = Assert.Single(matches);
        Assert.Equal("Sebastian", match.NpcName);
    }

    [Fact]
    public void Filter_WithBlankQueryReturnsAllOptionsInOrder()
    {
        var matches = TravelCompanionSearch.Filter(Options, "   ");

        Assert.Equal(new[] { "Abigail", "Sebastian", "Emily" }, matches.Select(option => option.NpcName));
    }
}