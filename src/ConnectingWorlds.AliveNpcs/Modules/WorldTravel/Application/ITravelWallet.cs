namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public interface ITravelWallet
{
    int Money { get; }
    bool TrySpend(int amount);
    void Refund(int amount);
}