using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal static class EconomyEffectConfigLoader
{
    public static EconomyEffectConfig Load(
        IModHelper helper,
        IMonitor monitor,
        WorldChannelContentCatalog content)
    {
        EconomyEffectConfig config = new();
        try
        {
            config = helper.Data.ReadJsonFile<EconomyEffectConfig>(WorldChannelAssetPaths.EconomyEffects)
                ?? EconomyEffectConfig.CreateDefault();
        }
        catch (System.Exception ex)
        {
            monitor.Log($"Could not read economy effect config: {ex.Message}", LogLevel.Warn);
        }

        config.Normalize();
        content.Apply(config);
        return config;
    }
}