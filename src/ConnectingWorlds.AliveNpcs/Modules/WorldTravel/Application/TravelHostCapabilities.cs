namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelHostCapabilities
{
    public static bool CanStartTravel(
        bool dialogueContextAvailable,
        bool targetedMemoryAvailable)
        => dialogueContextAvailable && targetedMemoryAvailable;
}
