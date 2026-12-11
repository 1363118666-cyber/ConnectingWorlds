using System;
using ConnectingWorlds.AliveNpcs.Core.Config;
using GenericModConfigMenu;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Integrations.GenericModConfigMenu;

internal static class GenericModConfigMenuIntegration
{
    private const string ApiId = "spacechase0.GenericModConfigMenu";

    public static void Register(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        ModConfig config,
        Action apply)
    {
        try
        {
            IGenericModConfigMenuApi? api =
                helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(ApiId);
            if (api is null)
            {
                monitor.Log(
                    "Generic Mod Config Menu is not installed; in-game settings are unavailable, but the mod will keep running.",
                    LogLevel.Trace);
                return;
            }

            var backend = new GenericModConfigMenuBackend(api, manifest);
            ConfigMenuRegistration.Register(
                backend,
                config,
                key => helper.Translation.Get(key).ToString(),
                () => PersistConfig(helper, monitor, config),
                apply);
            monitor.Log("Generic Mod Config Menu page registered.", LogLevel.Trace);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not register the Generic Mod Config Menu page: {ex.Message}", LogLevel.Error);
        }
    }

    private static void PersistConfig(IModHelper helper, IMonitor monitor, ModConfig config)
    {
        try
        {
            helper.WriteConfig(config);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not save config from Generic Mod Config Menu: {ex.Message}", LogLevel.Error);
        }
    }
}