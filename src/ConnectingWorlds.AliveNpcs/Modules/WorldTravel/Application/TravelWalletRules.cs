namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelWalletRules
{
    public static bool CanSpend(int money, int amount) => amount >= 0 && money >= amount;
}