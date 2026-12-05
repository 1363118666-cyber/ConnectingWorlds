using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Draws world-channel HUD notifications and price-effect status.</summary>
internal sealed class WorldChannelHud
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly WorldChannelText text;
    private readonly PriceEffectService priceEffects;
    private Texture2D? economicEffectIcon;
    private int lastHudEffectDay = -1;
    private NewsToastState newsToast = new(7.0);

    public WorldChannelHud(
        IModHelper helper,
        IMonitor monitor,
        WorldChannelText text,
        PriceEffectService priceEffects)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.text = text;
        this.priceEffects = priceEffects;
        this.LoadEconomicEffectIcon();
    }

    public void OnEpisodeReady(TvEpisode episode)
    {
        string headline = string.IsNullOrWhiteSpace(episode.Headline)
            ? this.text.Get("world-tv.toast.fallback", new Dictionary<string, string>
            {
                ["location"] = episode.LocationName
            })
            : episode.Headline;
        this.newsToast.Queue(headline);
        this.monitor.Log($"World TV news toast queued: {headline}.", LogLevel.Info);
    }

    public void Render(RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        int today = (int)Game1.stats.DaysPlayed;
        IReadOnlyList<PriceEffect> effects = this.priceEffects.GetActiveEffects(today);
        bool canDrawHud = Game1.displayHUD
            && !Game1.eventUp
            && Game1.activeClickableMenu is null;
        bool toastVisible = this.newsToast.Update(
            Game1.currentGameTime.ElapsedGameTime.TotalSeconds,
            canDrawHud);

        if (effects.Count > 0)
        {
            (int hudX, int hudY) = PriceHudLayout.GetIconTopLeft(Game1.uiViewport.X, Game1.uiViewport.Y);
            Rectangle box = new(hudX, hudY, 40, 40);
            if (this.lastHudEffectDay != today)
            {
                this.lastHudEffectDay = today;
                this.monitor.Log(
                    $"World price HUD: effects={effects.Count}, displayHUD={Game1.displayHUD}, eventUp={Game1.eventUp}, menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}, uiViewport={Game1.uiViewport}, box={box}, iconLoaded={this.economicEffectIcon is not null}.",
                    LogLevel.Info);
            }

            if (canDrawHud)
                this.DrawPriceHud(e.SpriteBatch, box, effects, today);
        }

        if (toastVisible && canDrawHud)
            this.DrawNewsToast(e.SpriteBatch);
    }

    public void Reset()
    {
        this.lastHudEffectDay = -1;
        this.newsToast = new NewsToastState(7.0);
    }

    private void DrawPriceHud(SpriteBatch b, Rectangle box, IReadOnlyList<PriceEffect> effects, int today)
    {
        this.DrawEconomicEffectHudIcon(b, box, effects.Count);
        if (!box.Contains(Game1.getMouseX(), Game1.getMouseY()))
            return;

        List<string> lines = effects
            .Select(effect => this.DescribeHudEffect(effect, today))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
        if (lines.Count == 0)
            return;

        IClickableMenu.drawHoverText(
            b,
            string.Join("\n", lines),
            Game1.smallFont,
            boldTitleText: this.helper.Translation.Get("world-tv.hud.title").ToString());
    }

    private void DrawNewsToast(SpriteBatch b)
    {
        string title = this.text.Get("world-tv.toast.title", new Dictionary<string, string>
        {
            ["host"] = this.text.HostName
        });
        int maxWidth = Math.Min(620, Math.Max(280, Game1.uiViewport.Width - 64));
        string headline = Game1.parseText(
            this.newsToast.Headline,
            Game1.smallFont,
            Math.Max(160, maxWidth - 32));
        Vector2 titleSize = Game1.smallFont.MeasureString(title);
        Vector2 headlineSize = Game1.smallFont.MeasureString(headline);
        int width = Math.Clamp(
            (int)Math.Ceiling(Math.Max(titleSize.X, headlineSize.X)) + 40,
            320,
            maxWidth);
        int height = (int)Math.Ceiling(titleSize.Y + headlineSize.Y) + 28;
        int x = (Game1.uiViewport.Width - width) / 2;
        int y = Math.Max(24, (Game1.uiViewport.Height - height) / 2);

        var box = new Rectangle(x, y, width, height);
        b.Draw(Game1.staminaRect, box, new Color(48, 33, 24) * 0.94f);
        Color border = new(225, 180, 92);
        b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Y, box.Width, 2), border);
        b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), border);
        b.Draw(Game1.staminaRect, new Rectangle(box.X, box.Y, 2, box.Height), border);
        b.Draw(Game1.staminaRect, new Rectangle(box.Right - 2, box.Y, 2, box.Height), border);

        Vector2 titlePosition = new(box.X + 16, box.Y + 8);
        b.DrawString(Game1.smallFont, title, titlePosition + new Vector2(1f, 2f), Color.Black * 0.65f, 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, title, titlePosition, new Color(246, 205, 118), 0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);

        Vector2 headlinePosition = new(box.X + 16, box.Y + 12 + titleSize.Y);
        b.DrawString(Game1.smallFont, headline, headlinePosition + new Vector2(1f, 2f), Color.Black * 0.7f, 0f, Vector2.Zero, 0.95f, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, headline, headlinePosition, new Color(250, 236, 205), 0f, Vector2.Zero, 0.95f, SpriteEffects.None, 1f);
    }

    private void DrawEconomicEffectHudIcon(SpriteBatch b, Rectangle bounds, int count)
    {
        if (this.economicEffectIcon is not null)
        {
            b.Draw(this.economicEffectIcon, bounds, Color.White);
        }
        else
        {
            Color outer = new(34, 23, 17);
            Color fill = new(77, 49, 31);
            Color gold = new(225, 170, 82);
            b.Draw(Game1.staminaRect, bounds, outer);
            var inner = new Rectangle(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4);
            b.Draw(Game1.staminaRect, inner, fill);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, inner.Width, 2), gold);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y + inner.Height - 2, inner.Width, 2), gold);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, 2, inner.Height), gold);
            b.Draw(Game1.staminaRect, new Rectangle(inner.X + inner.Width - 2, inner.Y, 2, inner.Height), gold);

            int arrowX = bounds.Center.X - 2;
            int arrowY = bounds.Y + 13;
            b.Draw(Game1.staminaRect, new Rectangle(arrowX - 2, arrowY + 8, 4, 16), gold);
            b.Draw(Game1.staminaRect, new Rectangle(arrowX - 8, arrowY + 8, 16, 4), gold);
            b.Draw(Game1.staminaRect, new Rectangle(arrowX - 5, arrowY + 4, 10, 4), gold);
            b.Draw(Game1.staminaRect, new Rectangle(arrowX - 2, arrowY, 4, 4), gold);
        }

        if (count <= 1)
            return;

        var badge = new Rectangle(bounds.X + bounds.Width - 14, bounds.Y - 4, 16, 16);
        b.Draw(Game1.staminaRect, badge, new Color(172, 54, 42));
        string text = count.ToString();
        Vector2 size = Game1.smallFont.MeasureString(text) * 0.75f;
        b.DrawString(
            Game1.smallFont,
            text,
            new Vector2(badge.Center.X - size.X / 2f, badge.Center.Y - size.Y / 2f),
            Color.White,
            0f,
            Vector2.Zero,
            0.75f,
            SpriteEffects.None,
            1f);
    }

    private string DescribeHudEffect(PriceEffect effect, int today)
    {
        int remaining = effect.Impact.RemainingDays(today);
        if (remaining <= 0)
            return "";

        string key = effect.Impact.Kind == EconomicEffectKinds.ShopDiscount
            ? "world-tv.hud.shop"
            : "world-tv.hud.sell";
        return this.helper.Translation.Get(key, new
        {
            category = this.text.Category(effect.Impact.CategoryGroupId, effect.Impact.CategoryLabel),
            multiplier = effect.Impact.Multiplier.ToString("0.00"),
            days = remaining
        }).ToString();
    }

    private void LoadEconomicEffectIcon()
    {
        string assetPath = WorldChannelAssetPaths.EconomicEffectIcon;
        string path = Path.Combine(
            this.helper.DirectoryPath,
            assetPath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path))
            return;

        try
        {
            this.economicEffectIcon = this.helper.ModContent.Load<Texture2D>(assetPath);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not load the economic effect icon: {ex.Message}", LogLevel.Warn);
        }
    }
}