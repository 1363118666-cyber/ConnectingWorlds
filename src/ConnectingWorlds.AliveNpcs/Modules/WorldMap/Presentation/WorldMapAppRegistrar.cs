using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal static class WorldMapAppRegistrar
{
    public static IDisposable? Register(
        IModHelper helper,
        IMonitor monitor,
        string ownerModId,
        IAliveNpcsComputerApi computer,
        WorldMapModule module)
    {
        Texture2D? icon = LoadTexture(helper, monitor, WorldMapAssetPaths.AppIcon, "World Map icon");
        try
        {
            IDisposable? app = computer.RegisterComputerApp(
                ownerModId,
                WorldMapModuleInfo.AppId,
                () => helper.Translation.Get("world-map.app.name").ToString(),
                icon,
                null,
                () =>
                {
                    if (!Context.IsWorldReady)
                        return null;
                    module.BeginEditingSession();
                    return new WorldMapMenu(helper.Translation, module);
                });
            monitor.Log("World Map app registered.", LogLevel.Info);
            return app;
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not register the World Map app: {ex.Message}", LogLevel.Error);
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