namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class TravelCompanionState
{
    public string NpcName { get; set; } = "";
    public string MemoryId { get; set; } = "";
    public string NoShowMemoryId { get; set; } = "";
    public bool NoShowMemoryInjected { get; set; }
    public bool ReturnedTripMemoryInjected { get; set; }

    public void Normalize(string orderId)
    {
        NpcName = (NpcName ?? "").Trim();
        MemoryId = (MemoryId ?? "").Trim();
        if (MemoryId.Length == 0 && NpcName.Length > 0)
            MemoryId = TravelMemoryIds.Trip(orderId, NpcName);
        NoShowMemoryId = (NoShowMemoryId ?? "").Trim();
        if (NoShowMemoryId.Length == 0 && NpcName.Length > 0)
            NoShowMemoryId = TravelMemoryIds.NoShow(orderId, NpcName);
    }
}