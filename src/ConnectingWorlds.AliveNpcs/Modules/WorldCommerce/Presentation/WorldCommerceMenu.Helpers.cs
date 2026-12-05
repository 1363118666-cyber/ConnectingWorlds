using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed partial class WorldCommerceMenu
{
    private Rectangle BodySurface()
    {
        return ToXna(WorldCommercePageLayout.BodySurface(this.layout));
    }

    private IReadOnlyList<ProductOffer> GetFilteredProducts()
    {
        return WorldCommerceSearch.FilterProducts(
            this.state.VisibleProducts,
            this.productSearch,
            this.module.GetProductDisplayName);
    }

    private IReadOnlyList<CommerceRecipient> GetFilteredRecipients()
    {
        return WorldCommerceSearch.FilterRecipients(
            this.cachedRecipients ?? Array.Empty<CommerceRecipient>(),
            this.recipientSearch);
    }

    private Rectangle BackButtonRect()
    {
        Rectangle header = ToXna(this.layout.Header);
        int size = Math.Clamp(header.Height - 10, 24, 34);
        return new Rectangle(header.X + 6, header.Y + (header.Height - size) / 2, size, size);
    }

    private Rectangle PrimaryButtonRect(Rectangle surface)
    {
        return ToXna(WorldCommercePageLayout.PrimaryButton(FromXna(surface)));
    }

    private Rectangle SecondaryButtonRect(Rectangle surface)
    {
        return ToXna(WorldCommercePageLayout.SecondaryButton(FromXna(surface)));
    }

    private Rectangle DetailBuyButton(Rectangle detail)
    {
        int width = Math.Max(60, detail.Width - 24);
        return new Rectangle(detail.X + 12, detail.Bottom - 40, width, 30);
    }

    private Rectangle NoteInputRect(Rectangle surface)
    {
        return ToXna(WorldCommercePageLayout.NoteInput(FromXna(surface)));
    }

    private (Rectangle Content, Rectangle Keywords, Rectangle Toggles) KnowledgeFieldRects(Rectangle surface)
    {
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(FromXna(surface));
        return (ToXna(fields.Content), ToXna(fields.Keywords), ToXna(fields.Toggles));
    }

    private Rectangle KnowledgeToggleRow(Rectangle surface)
    {
        return this.KnowledgeFieldRects(surface).Toggles;
    }

    private Rectangle KnowledgeAnyRect(Rectangle surface)
    {
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(FromXna(surface));
        return ToXna(fields.MatchAny);
    }

    private Rectangle KnowledgeAllRect(Rectangle surface)
    {
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(FromXna(surface));
        return ToXna(fields.MatchAll);
    }

    private Rectangle KnowledgeEnabledRect(Rectangle surface)
    {
        WorldCommerceKnowledgeLayout fields = WorldCommercePageLayout.KnowledgeFields(FromXna(surface));
        return ToXna(fields.Enabled);
    }

    private void DrawPrimaryButton(SpriteBatch b, Rectangle rect, string label, bool enabled, bool bag)
    {
        Color color = enabled ? Color.White : Disabled;
        IClickableMenu.drawTextureBox(b, rect.X, rect.Y, rect.Width, rect.Height, color);
        int iconSize = 24;
        int iconY = rect.Center.Y - iconSize / 2;
        if (bag)
            WorldCommerceIcons.DrawBag(b, new Rectangle(rect.X + 10, iconY, iconSize, iconSize));
        if (!enabled)
            WorldCommerceIcons.DrawLock(b, new Rectangle(rect.Right - 30, iconY, 20, 20));
        WorldCommerceRect labelBounds = WorldCommercePageLayout.ButtonLabel(FromXna(rect), hasIcon: bag);
        this.DrawFitText(
            b,
            label,
            ToXna(labelBounds),
            enabled ? Ink : MutedInk,
            0.84f);
    }

    private void DrawSmallButton(SpriteBatch b, Rectangle rect, string label, bool enabled, bool book)
    {
        b.Draw(Game1.staminaRect, rect, enabled ? Panel : Disabled);
        int iconSize = 22;
        int iconY = rect.Center.Y - iconSize / 2;
        if (book)
            WorldCommerceIcons.DrawBook(b, new Rectangle(rect.X + 6, iconY, iconSize, iconSize));
        if (!enabled)
            WorldCommerceIcons.DrawLock(b, new Rectangle(rect.Right - 26, iconY, 18, 18));
        int labelHeight = 20;
        this.DrawFitText(
            b,
            label,
            new Rectangle(
                rect.X + (book ? 34 : 7),
                rect.Y + Math.Max(0, (rect.Height - labelHeight) / 2),
                Math.Max(20, rect.Width - (book ? 62 : 14)),
                labelHeight),
            enabled ? Ink : MutedInk,
            0.76f);
    }

    private void DrawToggle(SpriteBatch b, Rectangle rect, string label, bool selected)
    {
        b.Draw(Game1.staminaRect, rect, selected ? Highlight : Panel);
        int boxSize = 20;
        var box = new Rectangle(rect.X + 5, rect.Center.Y - boxSize / 2, boxSize, boxSize);
        if (selected)
        {
            WorldCommerceIcons.DrawCheck(b, box);
        }
        else
        {
            b.Draw(Game1.staminaRect, box, Ink);
            b.Draw(Game1.staminaRect, new Rectangle(box.X + 2, box.Y + 2, Math.Max(1, box.Width - 4), Math.Max(1, box.Height - 4)), Panel);
        }

        this.DrawFitText(
            b,
            label,
            new Rectangle(rect.X + 28, rect.Y + 4, Math.Max(20, rect.Width - 34), 20),
            Ink,
            0.65f);
    }

    private string KnowledgePreview(ProductOffer product)
    {
        if (!this.module.IsKnowledgeAvailable)
            return this.translation.Get("world-commerce.knowledge.unavailable").ToString();
        WorldKnowledgeBridgeEntry? entry = this.module.GetProductKnowledge(product);
        return entry is null
            ? this.translation.Get("world-commerce.knowledge.empty").ToString()
            : entry.Content;
    }

    private string ResultText(PurchaseResult? result)
    {
        if (result is null)
            return this.translation.Get("world-commerce.result.invalid").ToString();

        if (result.Status == PurchaseStatus.Success)
        {
            string date = result.Order?.DeliveryDateText ?? "";
            return this.Format("world-commerce.result.success", "date", date);
        }

        string key = result.Status switch
        {
            PurchaseStatus.InvalidRequest => "world-commerce.result.invalid",
            PurchaseStatus.DuplicateOrder => "world-commerce.result.duplicate",
            PurchaseStatus.ProductUnavailable => "world-commerce.result.product-unavailable",
            PurchaseStatus.NpcUnavailable => "world-commerce.result.npc-unavailable",
            PurchaseStatus.TargetedMemoryUnavailable => "world-commerce.result.memory-unavailable",
            PurchaseStatus.MatureContentBlocked => "world-commerce.result.mature-blocked",
            PurchaseStatus.InsufficientFunds => "world-commerce.result.insufficient-funds",
            PurchaseStatus.PersistenceFailed => "world-commerce.result.save-failed",
            _ => "world-commerce.result.invalid"
        };
        return this.translation.Get(key).ToString();
    }

    private string GateText(PurchaseStatus status)
    {
        return status switch
        {
            PurchaseStatus.Success => "",
            PurchaseStatus.InvalidRequest => this.translation.Get("world-commerce.gate.select-recipient").ToString(),
            PurchaseStatus.NpcUnavailable => this.translation.Get("world-commerce.result.npc-unavailable").ToString(),
            PurchaseStatus.TargetedMemoryUnavailable => this.translation.Get("world-commerce.result.memory-unavailable").ToString(),
            PurchaseStatus.MatureContentBlocked => this.translation.Get("world-commerce.result.mature-blocked").ToString(),
            PurchaseStatus.InsufficientFunds => this.translation.Get("world-commerce.result.insufficient-funds").ToString(),
            _ => this.translation.Get("world-commerce.gate.locked").ToString()
        };
    }

    private string StatusText(WorldCommerceOrderStatus status)
    {
        string key = status switch
        {
            WorldCommerceOrderStatus.Delivered => "world-commerce.status.delivered",
            WorldCommerceOrderStatus.Refunded => "world-commerce.status.refunded",
            _ => "world-commerce.status.pending"
        };
        return this.translation.Get(key).ToString();
    }

    private string Format(string key, string token, string value)
    {
        return this.translation.Get(key).ToString().Replace("{{" + token + "}}", value ?? "", StringComparison.Ordinal);
    }

    private int DrawWrappedText(SpriteBatch b, string text, Rectangle bounds, Color color, float scale)
    {
        int lineHeight = Math.Max(14, (int)Math.Ceiling(Game1.smallFont.MeasureString("Ag").Y * scale));
        int maxLines = Math.Max(1, bounds.Height / lineHeight);
        string[] lines = WrapText(text, Math.Max(20, bounds.Width), scale);
        int y = bounds.Y;
        for (int i = 0; i < lines.Length && i < maxLines; i++)
        {
            this.DrawText(b, lines[i], new Vector2(bounds.X, y), color, scale);
            y += lineHeight;
        }

        return y;
    }

    private static string[] WrapText(string? text, int maxWidth, float scale)
    {
        string source = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (source.Length == 0)
            return Array.Empty<string>();

        var lines = new List<string>();
        foreach (string paragraph in source.Split('\n'))
        {
            var current = new StringBuilder();
            foreach (string word in paragraph.Split(' '))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (Game1.smallFont.MeasureString(candidate).X * scale <= maxWidth)
                {
                    current.Clear();
                    current.Append(candidate);
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                }

                if (Game1.smallFont.MeasureString(word).X * scale <= maxWidth)
                {
                    current.Append(word);
                    continue;
                }

                foreach (char ch in word)
                {
                    string charCandidate = current.ToString() + ch;
                    if (current.Length > 0 && Game1.smallFont.MeasureString(charCandidate).X * scale > maxWidth)
                    {
                        lines.Add(current.ToString());
                        current.Clear();
                    }
                    current.Append(ch);
                }
            }

            if (current.Length > 0)
                lines.Add(current.ToString());
        }

        return lines.ToArray();
    }

    private void DrawFitText(SpriteBatch b, string? text, Rectangle bounds, Color color, float scale)
    {
        string value = text ?? "";
        if (Game1.smallFont.MeasureString(value).X * scale <= bounds.Width)
        {
            this.DrawText(b, value, new Vector2(bounds.X, bounds.Y), color, scale);
            return;
        }

        string suffix = "...";
        for (int length = value.Length - 1; length > 0; length--)
        {
            string candidate = value[..length].TrimEnd() + suffix;
            if (Game1.smallFont.MeasureString(candidate).X * scale <= bounds.Width)
            {
                this.DrawText(b, candidate, new Vector2(bounds.X, bounds.Y), color, scale);
                return;
            }
        }

        this.DrawText(b, suffix, new Vector2(bounds.X, bounds.Y), color, scale);
    }

    private void DrawText(SpriteBatch b, string text, Vector2 position, Color color, float scale)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 2f), Color.Black * 0.18f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private static WorldCommerceRect FromXna(Rectangle rect)
    {
        return new WorldCommerceRect(rect.X, rect.Y, rect.Width, rect.Height);
    }

    private static Rectangle ToXna(WorldCommerceRect rect)
    {
        return new Rectangle(rect.X, rect.Y, Math.Max(0, rect.Width), Math.Max(0, rect.Height));
    }

    private static Rectangle Inset(Rectangle rect, int horizontal, int vertical)
    {
        return new Rectangle(
            rect.X + horizontal,
            rect.Y + vertical,
            Math.Max(1, rect.Width - horizontal * 2),
            Math.Max(1, rect.Height - vertical * 2));
    }
}
