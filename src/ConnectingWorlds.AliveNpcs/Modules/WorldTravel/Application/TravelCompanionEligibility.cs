namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelCompanionEligibility
{
    public static bool IsEligible(bool exists, bool disabled) => exists && !disabled;
}