using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Small code-drawn icon set used until the final texture pass.</summary>
internal static class WorldCommerceIcons
{
    private static readonly Color Ink = new(54, 39, 25);
    private static readonly Color Paper = new(255, 244, 214);
    private static readonly Color Gold = new(238, 181, 67);
    private static readonly Color Brown = new(126, 76, 42);
    private static readonly Color Green = new(93, 154, 96);
    private static readonly Color Red = new(176, 65, 54);

    public static void DrawWallet(SpriteBatch b, Rectangle r)
    {
        DrawOutline(b, r, Ink, Brown);
        int coin = System.Math.Max(6, r.Height / 3);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width - coin - 4, r.Y + (r.Height - coin) / 2, coin, coin), Gold);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width - coin - 2, r.Y + (r.Height - coin) / 2 + 2, System.Math.Max(2, coin - 4), System.Math.Max(2, coin - 4)), Paper);
    }

    public static void DrawBag(SpriteBatch b, Rectangle r)
    {
        int handle = System.Math.Max(4, r.Height / 5);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4, r.Y + handle, r.Width / 2, handle), Brown);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 8, r.Y + handle * 2, r.Width - r.Width / 4, r.Height - handle * 2), Brown);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 8 + 4, r.Y + handle * 2 + 4, System.Math.Max(1, r.Width - r.Width / 4 - 8), System.Math.Max(1, r.Height - handle * 2 - 8)), Paper);
    }

    public static void DrawReceipt(SpriteBatch b, Rectangle r)
    {
        DrawOutline(b, r, Ink, Paper);
        for (int i = 0; i < 3; i++)
        {
            int y = r.Y + r.Height / 4 + i * System.Math.Max(3, r.Height / 6);
            b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 5, y, System.Math.Max(2, r.Width * 3 / 5), 1), Brown);
        }
    }

    public static void DrawBook(SpriteBatch b, Rectangle r)
    {
        DrawOutline(b, r, Ink, Gold);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 5, r.Y + 3, 2, System.Math.Max(1, r.Height - 6)), Brown);
    }

    public static void DrawLock(SpriteBatch b, Rectangle r)
    {
        int bodyHeight = System.Math.Max(6, r.Height * 2 / 3);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 3, r.Y, System.Math.Max(2, r.Width / 3), 2), Ink);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 3, r.Y, 2, System.Math.Max(2, r.Height / 3)), Ink);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width * 2 / 3 - 2, r.Y, 2, System.Math.Max(2, r.Height / 3)), Ink);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 6, r.Y + r.Height / 3, r.Width * 2 / 3, bodyHeight), Ink);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 6 + 3, r.Y + r.Height / 3 + 3, System.Math.Max(1, r.Width * 2 / 3 - 6), System.Math.Max(1, bodyHeight - 6)), Gold);
    }

    public static void DrawPerson(SpriteBatch b, Rectangle r)
    {
        int head = System.Math.Max(4, r.Width / 3);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + (r.Width - head) / 2, r.Y + r.Height / 8, head, head), Gold);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4, r.Y + r.Height / 2, r.Width / 2, r.Height / 3), Brown);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 3, r.Y + r.Height * 3 / 5, r.Width / 3, r.Height / 4), Paper);
    }

    public static void DrawCalendar(SpriteBatch b, Rectangle r)
    {
        DrawOutline(b, r, Ink, Paper);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, System.Math.Max(3, r.Height / 4)), Red);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4, r.Y + r.Height / 2, 3, 3), Brown);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 2, r.Y + r.Height / 2, 3, 3), Brown);
    }

    public static void DrawBack(SpriteBatch b, Rectangle r)
    {
        int thickness = System.Math.Max(2, r.Width / 8);
        int midY = r.Y + r.Height / 2;
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 5, midY - thickness / 2, r.Width * 3 / 5, thickness), Ink);
        for (int i = 0; i < r.Height / 3; i++)
        {
            int width = System.Math.Max(1, thickness - i / 3);
            b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4 + i, midY - i - thickness / 2, width, thickness), Ink);
            b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4 + i, midY + i - thickness / 2, width, thickness), Ink);
        }
    }

    public static void DrawWarning(SpriteBatch b, Rectangle r)
    {
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 3, r.Y + r.Height / 5, r.Width / 3, r.Height / 2), Red);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 2 - 1, r.Y + r.Height * 3 / 4, 3, 3), Paper);
    }

    public static void DrawCoin(SpriteBatch b, Rectangle r)
    {
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, r.Height), Gold);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + 2, r.Y + 2, System.Math.Max(1, r.Width - 4), System.Math.Max(1, r.Height - 4)), Paper);
    }

    public static void DrawCheck(SpriteBatch b, Rectangle r)
    {
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 4, r.Y + r.Height / 2, 2, r.Height / 3), Green);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 2, r.Y + r.Height / 2 - 2, 2, r.Height / 3), Green);
        b.Draw(Game1.staminaRect, new Rectangle(r.X + r.Width / 2, r.Y + r.Height * 3 / 4, 2, 2), Green);
    }

    private static void DrawOutline(SpriteBatch b, Rectangle r, Color outer, Color inner)
    {
        b.Draw(Game1.staminaRect, r, outer);
        b.Draw(
            Game1.staminaRect,
            new Rectangle(r.X + 2, r.Y + 2, System.Math.Max(1, r.Width - 4), System.Math.Max(1, r.Height - 4)),
            inner);
    }
}