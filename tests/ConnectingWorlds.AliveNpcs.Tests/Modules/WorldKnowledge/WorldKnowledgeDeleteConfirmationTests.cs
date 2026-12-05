using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class WorldKnowledgeDeleteConfirmationTests
{
    [Fact]
    public void SameEntryRequiresARealSecondClick()
    {
        var confirmation = new WorldKnowledgeDeleteConfirmation();

        Assert.False(confirmation.Request("place"));
        Assert.True(confirmation.IsPendingFor("place"));
        Assert.True(confirmation.Request("place"));
        Assert.False(confirmation.IsPendingFor("place"));
    }

    [Fact]
    public void SelectingAnotherEntryCancelsThePendingDelete()
    {
        var confirmation = new WorldKnowledgeDeleteConfirmation();
        Assert.False(confirmation.Request("place"));

        Assert.False(confirmation.Request("person"));

        Assert.True(confirmation.IsPendingFor("person"));
        Assert.False(confirmation.IsPendingFor("place"));
    }
}