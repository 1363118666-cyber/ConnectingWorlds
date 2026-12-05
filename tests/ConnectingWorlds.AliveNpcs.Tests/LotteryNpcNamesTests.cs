using System.Linq;
using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class LotteryNpcNamesTests
{
    [Theory]
    [InlineData("Abigail", true)]
    [InlineData("abigail", true)]
    [InlineData("Leo", true)]
    [InlineData("SVE_Claire", false)]
    [InlineData("FlashShifter.SVECode", false)]
    [InlineData("", false)]
    public void IsVanillaVillager_OnlyAcceptsBaseGameVillagerNames(string name, bool expected)
    {
        Assert.Equal(expected, LotteryNpcNames.IsVanillaVillager(name));
    }

    [Fact]
    public void Filter_ExcludesModdedNpcsAndKeepsVanillaDisplayNames()
    {
        string[] available =
        {
            "Abigail",
            "SVE_Claire",
            "Leo",
            "Abigail"
        };

        var candidates = LotteryNpcNames.Filter(
            available,
            name => name switch
            {
                "Abigail" => "阿比盖尔",
                "Leo" => "雷欧",
                _ => "模组角色"
            });

        Assert.Equal(new[] { "Abigail", "Leo" }, candidates.Select(candidate => candidate.InternalName));
        Assert.Equal(new[] { "阿比盖尔", "雷欧" }, candidates.Select(candidate => candidate.DisplayName));
    }
}