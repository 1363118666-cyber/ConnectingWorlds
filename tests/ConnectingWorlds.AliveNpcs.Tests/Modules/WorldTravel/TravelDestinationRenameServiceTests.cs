using System;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelDestinationRenameServiceTests
{
    [Fact]
    public void TryRename_TrimsAndPersistsDisplayName()
    {
        TravelDestination destination = Destination();
        bool saved = false;

        TravelDestinationRenameResult result = TravelDestinationRenameService.TryRename(
            destination,
            "  沙漠营地  ",
            () => { saved = true; return true; });

        Assert.Equal(TravelDestinationRenameStatus.Success, result.Status);
        Assert.Equal("沙漠营地", destination.DisplayName);
        Assert.True(saved);
    }

    [Fact]
    public void TryRename_RejectsEmptyName()
    {
        TravelDestination destination = Destination();

        TravelDestinationRenameResult result = TravelDestinationRenameService.TryRename(
            destination,
            "   ",
            () => true);

        Assert.Equal(TravelDestinationRenameStatus.EmptyName, result.Status);
        Assert.Equal("Desert", destination.DisplayName);
    }

    [Fact]
    public void TryRename_RestoresOriginalNameWhenSaveFails()
    {
        TravelDestination destination = Destination();
        DateTime originalUpdated = destination.UpdatedUtc;

        TravelDestinationRenameResult result = TravelDestinationRenameService.TryRename(
            destination,
            "新名字",
            () => false);

        Assert.Equal(TravelDestinationRenameStatus.SaveFailed, result.Status);
        Assert.Equal("Desert", destination.DisplayName);
        Assert.Equal(originalUpdated, destination.UpdatedUtc);
    }

    private static TravelDestination Destination() => new()
    {
        DestinationId = "dest-1",
        DisplayName = "Desert",
        LocationUniqueName = "Desert",
        TileX = 20,
        TileY = 15,
        TicketPrice = 1000,
        IsConfirmed = true,
        CreatedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        UpdatedUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)
    };
}