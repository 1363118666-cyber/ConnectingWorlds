using System;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal static class WorldCommerceAppRegistrar
{
    public static IDisposable? Register(
        IModHelper helper,
        IMonitor monitor,
        string ownerModId,
        IAliveNpcsComputerApi computer,
        WorldCommerceModule module)
    {
        var textures = new WorldCommerceTextureCache(helper, monitor);
        Microsoft.Xna.Framework.Graphics.Texture2D? icon = textures.TryLoad("ui/app.png");
        IDisposable? app = computer.RegisterComputerApp(
            ownerModId,
            "WorldCommerce",
            () => helper.Translation.Get("world-commerce.app.name").ToString(),
            icon,
            null,
            () =>
            {
                if (!Context.IsWorldReady)
                    return null;
                module.EnsureProductKnowledge();
                return new WorldCommerceMenu(helper.Translation, module, textures);
            });
        monitor.Log("World Commerce app registered.", LogLevel.Info);
        return app;
    }
}