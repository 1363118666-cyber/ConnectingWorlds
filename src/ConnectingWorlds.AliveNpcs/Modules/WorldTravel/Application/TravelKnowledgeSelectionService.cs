using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelKnowledgeSelectionService
{
    public static TravelKnowledgeSelectionResult TrySelect(
        TravelDestination? destination,
        WorldKnowledgeBridgeEntry? entry,
        System.Func<bool>? persist)
    {
        if (destination is null)
            return new TravelKnowledgeSelectionResult { Status = TravelKnowledgeSelectionStatus.DestinationMissing };
        if (entry is null
            || !entry.Enabled
            || string.IsNullOrWhiteSpace(entry.Id)
            || string.IsNullOrWhiteSpace(entry.Content))
        {
            return new TravelKnowledgeSelectionResult { Status = TravelKnowledgeSelectionStatus.NoKnowledge };
        }

        TravelKnowledgeState previous = TravelKnowledgeSnapshot.Capture(destination);
        TravelKnowledgeSnapshot.Apply(
            destination,
            entry,
            destination.LocationUniqueName,
            "",
            destination.LocationUniqueName);

        bool saved = false;
        try
        {
            saved = persist?.Invoke() == true;
        }
        catch
        {
            saved = false;
        }

        if (!saved)
        {
            TravelKnowledgeSnapshot.Restore(destination, previous);
            return new TravelKnowledgeSelectionResult { Status = TravelKnowledgeSelectionStatus.SaveFailed };
        }

        return new TravelKnowledgeSelectionResult
        {
            Status = TravelKnowledgeSelectionStatus.Success,
            Entry = entry.Clone()
        };
    }
}