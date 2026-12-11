using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal static class WorldTravelAppRegistrar
{
    public static IDisposable? Register(
        IModHelper helper,
        IMonitor monitor,
        string ownerModId,
        IAliveNpcsComputerApi computer,
        WorldTravelModule module)
    {
        Texture2D? icon = LoadTexture(helper, monitor, WorldTravelAssetPaths.AppIcon, "World Travel icon");
        try
        {
            IDisposable? app = computer.RegisterComputerApp(
                ownerModId,
                WorldTravelModuleInfo.AppId,
                () => helper.Translation.Get("world-travel.app.name").ToString(),
                icon,
                null,
                () =>
                {
                    if (!Context.IsWorldReady)
                        return null;
                    module.EnsureMenuReady();
                    return new WorldTravelMenu(helper.Translation, module);
                });
            monitor.Log("World Travel app registered.", LogLevel.Info);
            return app;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not register the World Travel app: {ex.Message}", LogLevel.Error);
            return null;
        }
    }

    private static Texture2D? LoadTexture(IModHelper helper, IMonitor monitor, string path, string description)
    {
        try
        {
            return helper.ModContent.Load<Texture2D>(path);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not load the {description}: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
}