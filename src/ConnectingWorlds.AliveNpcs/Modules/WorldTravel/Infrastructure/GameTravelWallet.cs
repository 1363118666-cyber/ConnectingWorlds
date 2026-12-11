using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal sealed class GameTravelWallet : ITravelWallet
{
    public int Money => Game1.player?.Money ?? 0;

    public bool TrySpend(int amount)
    {
        if (Game1.player is null || !TravelWalletRules.CanSpend(Game1.player.Money, amount))
            return false;
        if (amount > 0)
            Game1.player.Money -= amount;
        return true;
    }

    public void Refund(int amount)
    {
        if (amount > 0 && Game1.player is not null)
            Game1.player.Money += amount;
    }
}