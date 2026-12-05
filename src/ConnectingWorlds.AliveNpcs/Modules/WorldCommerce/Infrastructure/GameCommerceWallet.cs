using System;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Game-state wallet used only after pure purchase validation succeeds.</summary>
internal sealed class GameCommerceWallet : ICommerceWallet
{
    public int Money => Game1.player?.Money ?? 0;

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || Game1.player is null || Game1.player.Money < amount)
            return false;

        Game1.player.Money -= amount;
        return true;
    }

    public void Refund(int amount)
    {
        if (amount > 0 && Game1.player is not null)
            Game1.player.Money += amount;
    }
}