using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal sealed class WorldTravelHud
{
    private static readonly Color Panel = new(248, 238, 214);
    private static readonly Color Ink = new(63, 43, 29);
    private static readonly Color Accent = new(38, 126, 123);
    private static readonly Color AccentDark = new(25, 82, 82);

    private readonly ITranslationHelper translation;
    private readonly WorldTravelModule module;

    public WorldTravelHud(ITranslationHelper translation, WorldTravelModule module)
    {
        this.translation = translation;
        this.module = module;
    }

    public void Draw(SpriteBatch b)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu is not null || Game1.eventUp)
            return;

        if (this.module.ActiveSession is not null)
        {
            Rectangle panel = new(16, 16, 430, 64);
            b.Draw(Game1.staminaRect, panel, Panel * 0.96f);
            this.DrawOutline(b, panel, AccentDark);
            string messageKey = this.module.ActiveSession!.ReturnPending
                ? "world-travel.hud.returning"
                : "world-travel.hud.active";
            string message = this.T(messageKey).ToString()
                .Replace("{key}", this.module.ReturnDestinationKeyName, StringComparison.Ordinal);
            this.DrawText(b, message, new Vector2(panel.X + 12, panel.Y + 10), Ink, 0.72f);
            Rectangle button = this.ReturnButton(panel);
            b.Draw(Game1.staminaRect, button, Accent);
            this.DrawOutline(b, button, AccentDark);
            this.DrawCenteredText(b, this.T("world-travel.hud.return"), button, Color.White, 0.70f);
            return;
        }

        if (this.module.WaitingOrder is not null)
        {
            Rectangle panel = new(16, 16, 470, 52);
            b.Draw(Game1.staminaRect, panel, Panel * 0.96f);
            this.DrawOutline(b, panel, new Color(170, 140, 93));
            this.DrawText(b, this.T("world-travel.hud.waiting"), new Vector2(panel.X + 12, panel.Y + 14), Ink, 0.70f);
        }
    }

    public bool TryHandleClick(int x, int y)
    {
        if (this.module.ActiveSession is null)
            return false;
        Rectangle panel = new(16, 16, 430, 64);
        if (!this.ReturnButton(panel).Contains(x, y))
            return false;
        this.module.TryReturnHome();
        return true;
    }

    private Rectangle ReturnButton(Rectangle panel) =>
        new(panel.Right - 112, panel.Y + 16, 98, 32);

    private string T(string key) => this.translation.Get(key).ToString();

    private void DrawOutline(SpriteBatch b, Rectangle rect, Color color)
    {
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, rect.Width, 1), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Bottom - 1, rect.Width, 1), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, 1, rect.Height), color);
        b.Draw(Game1.staminaRect, new Rectangle(rect.Right - 1, rect.Y, 1, rect.Height), color);
    }

    private void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 2f), Color.Black * 0.18f,
            0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private void DrawCenteredText(SpriteBatch b, string text, Rectangle rect, Color color, float scale)
    {
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        this.DrawText(b, text,
            new Vector2(rect.Center.X - size.X / 2f, rect.Center.Y - size.Y / 2f),
            color, scale);
    }
}