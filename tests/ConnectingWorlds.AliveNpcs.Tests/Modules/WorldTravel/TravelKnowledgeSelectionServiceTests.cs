using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class TravelKnowledgeSelectionServiceTests
{
    [Fact]
    public void TrySelect_UsesChosenEntryAndPersists()
    {
        TravelDestination destination = Destination();
        var entry = new WorldKnowledgeBridgeEntry
        {
            Id = "knowledge-1",
            Title = "Calico Desert",
            Content = "A hot desert.",
            Enabled = true
        };
        bool saved = false;

        TravelKnowledgeSelectionResult result = TravelKnowledgeSelectionService.TrySelect(
            destination,
            entry,
            () => { saved = true; return true; });

        Assert.Equal(TravelKnowledgeSelectionStatus.Success, result.Status);
        Assert.Equal("knowledge-1", destination.KnowledgeEntryId);
        Assert.Equal("Calico Desert", destination.KnowledgeTitle);
        Assert.Equal("A hot desert.", destination.KnowledgeText);
        Assert.True(saved);
    }

    [Fact]
    public void TrySelect_RestoresPreviousKnowledgeWhenSaveFails()
    {
        TravelDestination destination = Destination();
        destination.KnowledgeEntryId = "old";
        destination.KnowledgeTitle = "Old title";
        destination.KnowledgeText = "Old text.";
        var entry = new WorldKnowledgeBridgeEntry
        {
            Id = "new",
            Title = "New title",
            Content = "New text.",
            Enabled = true
        };

        TravelKnowledgeSelectionResult result = TravelKnowledgeSelectionService.TrySelect(
            destination,
            entry,
            () => false);

        Assert.Equal(TravelKnowledgeSelectionStatus.SaveFailed, result.Status);
        Assert.Equal("old", destination.KnowledgeEntryId);
        Assert.Equal("Old title", destination.KnowledgeTitle);
        Assert.Equal("Old text.", destination.KnowledgeText);
    }

    private static TravelDestination Destination() => new()
    {
        DestinationId = "dest-1",
        DisplayName = "Desert",
        LocationUniqueName = "Desert",
        TileX = 20,
        TileY = 15,
        TicketPrice = 1000,
        IsConfirmed = true
    };
}