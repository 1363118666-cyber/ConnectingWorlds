using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldEffectBranchTests
{
    [Fact]
    public void Normalize_ClampsImportanceAndCleansCollections()
    {
        var branch = new WorldEffectBranch
        {
            Id = " branch ",
            HandlerId = " price ",
            ImportanceMin = 9,
            ImportanceMax = -2,
            Weight = 0,
            LocationIds = null!,
            AngleIds = null!,
            CauseTags = null!,
            FollowUpTags = null!,
            InterestTags = null!
        };

        branch.Normalize();

        Assert.Equal("branch", branch.Id);
        Assert.Equal("price", branch.HandlerId);
        Assert.Equal(5, branch.ImportanceMin);
        Assert.Equal(5, branch.ImportanceMax);
        Assert.Equal(1, branch.Weight);
        Assert.Empty(branch.LocationIds);
        Assert.Empty(branch.AngleIds);
        Assert.Empty(branch.CauseTags);
        Assert.Empty(branch.FollowUpTags);
        Assert.Empty(branch.InterestTags);
    }
}
