using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class PlaceDeleteConfirmationTests
{
    [Fact]
    public void ClickingDeleteOnceOnlyRequestsConfirmation()
    {
        var confirmation = new PlaceDeleteConfirmation();

        PlaceDeleteClickResult result = confirmation.Click(onDeleteButton: true);

        Assert.Equal(PlaceDeleteClickResult.RequestConfirmation, result);
        Assert.True(confirmation.IsPending);
    }

    [Fact]
    public void ClickingDeleteAgainConfirmsAndClosesThePrompt()
    {
        var confirmation = new PlaceDeleteConfirmation();
        confirmation.Click(onDeleteButton: true);

        PlaceDeleteClickResult result = confirmation.Click(onDeleteButton: true);

        Assert.Equal(PlaceDeleteClickResult.Confirmed, result);
        Assert.False(confirmation.IsPending);
    }

    [Fact]
    public void ClickingElsewhereCancelsWithoutDeleting()
    {
        var confirmation = new PlaceDeleteConfirmation();
        confirmation.Click(onDeleteButton: true);

        PlaceDeleteClickResult result = confirmation.Click(onDeleteButton: false);

        Assert.Equal(PlaceDeleteClickResult.Cancelled, result);
        Assert.False(confirmation.IsPending);
        Assert.Equal(PlaceDeleteClickResult.None, confirmation.Click(onDeleteButton: false));
    }
}