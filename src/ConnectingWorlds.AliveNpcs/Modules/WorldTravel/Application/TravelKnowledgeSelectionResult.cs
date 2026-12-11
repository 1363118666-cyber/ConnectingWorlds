using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelKnowledgeSelectionStatus
{
    Success = 0,
    DestinationMissing = 1,
    NoKnowledge = 2,
    SaveFailed = 3
}

public sealed class TravelKnowledgeSelectionResult
{
    public TravelKnowledgeSelectionStatus Status { get; init; }
    public WorldKnowledgeBridgeEntry? Entry { get; init; }
}