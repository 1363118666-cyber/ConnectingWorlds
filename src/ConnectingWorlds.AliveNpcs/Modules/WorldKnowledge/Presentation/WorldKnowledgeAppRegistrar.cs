using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;

/// <summary>Loads the World Knowledge icon and registers its farm-computer app.</summary>
internal static class WorldKnowledgeAppRegistrar
{
    public static IDisposable? Register(
        IModHelper helper,
        IMonitor monitor,
        string ownerModId,
        IAliveNpcsComputerApi computer,
        WorldKnowledgeModule module)
    {
        Texture2D? icon = LoadTexture(helper, monitor, WorldKnowledgeAssetPaths.AppIcon, "World Knowledge icon");
        IDisposable? app = computer.RegisterComputerApp(
            ownerModId,
            "WorldKnowledge",
            () => helper.Translation.Get("world-knowledge.app.name").ToString(),
            icon,
            null,
            () => Context.IsWorldReady
                ? new WorldKnowledgeMenu(helper.Translation, module)
                : null);
        monitor.Log("World Knowledge app registered.", LogLevel.Info);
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