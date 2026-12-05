using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Lazy, fail-safe loader for product and app art; code icons remain the fallback.</summary>
internal sealed class WorldCommerceTextureCache
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly Dictionary<string, Texture2D?> cache = new(StringComparer.OrdinalIgnoreCase);

    public WorldCommerceTextureCache(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public Texture2D? TryLoad(string? relativePath)
    {
        string raw = (relativePath ?? "").Trim().Replace('\\', '/');
        if (raw.Length == 0)
            return null;

        string assetPath = raw.StartsWith("assets/", StringComparison.OrdinalIgnoreCase)
            ? raw
            : "assets/world-commerce/" + raw.TrimStart('/');
        if (this.cache.TryGetValue(assetPath, out Texture2D? cached))
            return cached;

        string absolutePath = Path.Combine(
            this.helper.DirectoryPath,
            assetPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(absolutePath))
        {
            this.cache[assetPath] = null;
            return null;
        }

        try
        {
            Texture2D texture = this.helper.ModContent.Load<Texture2D>(assetPath);
            this.cache[assetPath] = texture;
            return texture;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not load World Commerce texture {assetPath}: {ex.Message}", LogLevel.Warn);
            this.cache[assetPath] = null;
            return null;
        }
    }

    public void DrawProductIcon(SpriteBatch b, ProductDefinition definition, Rectangle bounds)
    {
        Texture2D? texture = this.TryLoad(definition?.IconPath);
        if (texture is null)
        {
            WorldCommerceIcons.DrawBag(b, bounds);
            return;
        }

        float scale = Math.Min(
            bounds.Width / (float)Math.Max(1, texture.Width),
            bounds.Height / (float)Math.Max(1, texture.Height));
        int width = Math.Max(1, (int)(texture.Width * scale));
        int height = Math.Max(1, (int)(texture.Height * scale));
        var destination = new Rectangle(
            bounds.Center.X - width / 2,
            bounds.Center.Y - height / 2,
            width,
            height);
        b.Draw(texture, destination, Color.White);
    }
}
