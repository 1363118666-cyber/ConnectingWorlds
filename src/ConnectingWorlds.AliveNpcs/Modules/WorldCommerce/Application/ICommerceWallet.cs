namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Narrow wallet port so purchase and refund rules can be tested without game state.</summary>
public interface ICommerceWallet
{
    int Money { get; }
    bool TrySpend(int amount);
    void Refund(int amount);
}