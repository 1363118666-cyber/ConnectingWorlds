using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Loads World TV presentation assets and registers the AliveNpcs computer app.</summary>
internal static class WorldTvAppRegistrar
{
    public static IDisposable? Register(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        WorldChannelText text,
        TvService tv,
        IAliveNpcsApi? aliveNpcs,
        IAliveNpcsComputerApi computer)
    {
        Texture2D? icon = LoadTexture(helper, monitor, WorldChannelAssetPaths.AppIcon, "World TV icon");
        Texture2D? studioArt = LoadTexture(helper, monitor, WorldChannelAssetPaths.StudioArt, "World TV studio art");
        Texture2D? frameArt = LoadTexture(helper, monitor, WorldChannelAssetPaths.NewsFrame, "World TV frame art");
        Texture2D? backgroundArt = LoadTexture(helper, monitor, WorldChannelAssetPaths.NewsBackground, "World TV background art");
        Texture2D? headerArt = LoadTexture(helper, monitor, WorldChannelAssetPaths.NewsHeader, "World TV header art");

        IDisposable? app = computer.RegisterComputerApp(
            ownerModId: manifest.UniqueID,
            appId: "WorldTv",
            getName: () => helper.Translation.Get("world-tv.app.name").ToString(),
            iconTexture: icon,
            iconSourceRect: null,
            createMenu: () => Context.IsWorldReady
                ? new WorldTvMenu(helper.Translation, text, tv, aliveNpcs, studioArt, frameArt, backgroundArt, headerArt)
                : null);

        monitor.Log("World TV app registered.", LogLevel.Info);
        return app;
    }

    private static Texture2D? LoadTexture(
        IModHelper helper,
        IMonitor monitor,
        string assetPath,
        string description)
    {
        try
        {
            return helper.ModContent.Load<Texture2D>(assetPath);
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not load the {description}: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }
}