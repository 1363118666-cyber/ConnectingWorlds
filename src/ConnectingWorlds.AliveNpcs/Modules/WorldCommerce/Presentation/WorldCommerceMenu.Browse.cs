using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed partial class WorldCommerceMenu
{
    private void DrawBrowse(SpriteBatch b)
    {
        string? hoveredCategory = this.DrawCategoryRail(b);
        Rectangle content = ToXna(this.layout.Content);
        b.Draw(Game1.staminaRect, content, Paper);
        this.productSearchInput?.Draw(b);
        Rectangle gridArea = ToXna(WorldCommercePageLayout.ProductGridArea(this.layout.Content));
        this.DrawProductList(b, gridArea);
        this.DrawBrowseDetail(b);
        if (hoveredCategory is not null)
            IClickableMenu.drawHoverText(b, this.GetCategoryLabel(hoveredCategory), Game1.smallFont);
    }
    private string? DrawCategoryRail(SpriteBatch b)
    {
        Rectangle rail = ToXna(this.layout.CategoryRail);
        b.Draw(Game1.staminaRect, rail, Panel);
        string? hoveredCategory = null;
        foreach ((string category, Rectangle rect) in PrepareCategorySlots(rail))
        {
            bool selected = string.Equals(this.state.SelectedCategoryId, category, StringComparison.OrdinalIgnoreCase);
            if (selected)
                b.Draw(Game1.staminaRect, rect, Highlight);
            if (rect.Contains(Game1.getMouseX(), Game1.getMouseY()))
                hoveredCategory = category;
            this.DrawCategoryIcon(b, category, Inset(rect, Math.Max(3, rect.Width / 10), Math.Max(3, rect.Height / 10)));
        }

        this.DrawFitText(
            b,
            this.GetCategoryLabel(this.state.SelectedCategoryId),
            new Rectangle(rail.X + 2, rail.Bottom - 22, Math.Max(20, rail.Width - 4), 18),
            MutedInk,
            0.55f);
        return hoveredCategory;
    }

    private string GetCategoryLabel(string category)
    {
        string key = category.Length == 0
            ? "world-commerce.category.all"
            : "world-commerce.category." + category;
        return this.translation.Get(key).ToString();
    }

    private static readonly IReadOnlyDictionary<string, string> CategoryPreviewProductIds =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["photography"] = "camera.morrow-vale-m2",
            ["adventure"] = "dagger.violet-vein-a2",
            ["pastimes"] = "flute.nightingale-f1"
        };

    private void DrawCategoryIcon(SpriteBatch b, string category, Rectangle rect)
    {
        if (category.Length > 0
            && CategoryPreviewProductIds.TryGetValue(category, out string? productId))
        {
            foreach (ProductOffer product in this.module.Catalog.Products)
            {
                if (string.Equals(product.Definition.ProductId, productId, StringComparison.OrdinalIgnoreCase))
                {
                    this.textures.DrawProductIcon(b, product.Definition, rect);
                    return;
                }
            }
        }

        WorldCommerceIcons.DrawBag(b, rect);
    }

    private IEnumerable<(string Category, Rectangle Rect)> PrepareCategorySlots(Rectangle rail)
    {
        int size = Math.Clamp(rail.Width - 16, 28, 44);
        int x = rail.Center.X - size / 2;
        int y = rail.Y + 10;
        yield return ("", new Rectangle(x, y, size, size));

        y += size + 8;
        foreach (string category in this.module.Catalog.Categories)
        {
            if (y + size > rail.Bottom - 28)
                break;
            yield return (category, new Rectangle(x, y, size, size));
            y += size + 8;
        }
    }

    private void DrawProductList(SpriteBatch b, Rectangle gridArea)
    {
        IReadOnlyList<ProductOffer> products = this.GetFilteredProducts();
        if (products.Count == 0)
        {
            int iconSize = Math.Clamp(Math.Min(gridArea.Width, gridArea.Height) / 4, 44, 88);
            WorldCommerceIcons.DrawBag(
                b,
                new Rectangle(
                    gridArea.Center.X - iconSize / 2,
                    gridArea.Center.Y - iconSize / 2,
                    iconSize,
                    iconSize));
            string text = this.productSearch.Length > 0
                ? this.translation.Get("world-commerce.search.no-products").ToString()
                : this.translation.Get("world-commerce.empty").ToString();
            this.DrawWrappedText(
                b,
                text,
                new Rectangle(gridArea.X + 20, gridArea.Center.Y + iconSize / 2 + 12, Math.Max(20, gridArea.Width - 40), 60),
                MutedInk,
                0.9f);
            return;
        }

        WorldCommerceProductGridMetrics grid = WorldCommerceProductGridLayout.Calculate(
            FromXna(gridArea),
            products.Count);
        int visibleCount = WorldCommerceProductGridLayout.VisibleItemCount(grid, products.Count);
        this.productScroll = Math.Clamp(
            this.productScroll,
            0,
            Math.Max(0, products.Count - visibleCount));
        for (int visibleIndex = 0; visibleIndex < visibleCount; visibleIndex++)
        {
            int index = this.productScroll + visibleIndex;
            if (index >= products.Count)
                break;

            ProductOffer product = products[index];
            WorldCommerceRect card = WorldCommerceProductGridLayout.CardRect(
                FromXna(gridArea),
                grid,
                visibleIndex);
            bool selected = this.state.SelectedProduct?.Definition.ProductId == product.Definition.ProductId;
            this.DrawProductCard(b, product, ToXna(card), selected);
        }
    }

    private void DrawProductCard(SpriteBatch b, ProductOffer product, Rectangle card, bool selected)
    {
        b.Draw(Game1.staminaRect, card, selected ? Highlight : new Color(244, 226, 190));
        int iconSize = Math.Clamp(Math.Min(card.Width - 20, card.Height - 40), 36, 64);
        this.textures.DrawProductIcon(
            b,
            product.Definition,
            new Rectangle(
                card.Center.X - iconSize / 2,
                card.Y + Math.Max(6, (card.Height - iconSize - 22) / 2),
                iconSize,
                iconSize));

        string price = product.Definition.Price.ToString();
        float scale = 0.92f;
        int priceWidth = (int)Math.Ceiling(Game1.smallFont.MeasureString(price).X * scale);
        int groupWidth = 16 + 5 + priceWidth;
        int x = card.Center.X - groupWidth / 2;
        int y = card.Bottom - 25;
        WorldCommerceIcons.DrawCoin(b, new Rectangle(x, y + 2, 16, 16));
        this.DrawText(b, price, new Vector2(x + 21, y), Ink, scale);
    }
    private void DrawBrowseDetail(SpriteBatch b)
    {
        if (this.layout.Detail.Width <= 0)
            return;

        Rectangle detail = ToXna(this.layout.Detail);
        b.Draw(Game1.staminaRect, detail, Panel);
        ProductOffer? product = this.state.SelectedProduct;
        if (product is null)
        {
            WorldCommerceIcons.DrawBook(b, new Rectangle(detail.X + 12, detail.Y + 14, 30, 30));
            return;
        }

        int y = detail.Y + 12;
        this.DrawFitText(
            b,
            this.module.GetProductDisplayName(product),
            new Rectangle(detail.X + 12, y, Math.Max(20, detail.Width - 24), 26),
            Ink,
            0.85f);
        y += 34;
        y = this.DrawWrappedText(
            b,
            product.Content.Description,
            new Rectangle(detail.X + 12, y, Math.Max(20, detail.Width - 24), 100),
            MutedInk,
            0.8f) + 6;
        this.DrawPriceDelivery(b, product, new Rectangle(detail.X + 12, y, Math.Max(20, detail.Width - 24), 42));
        WorldCommerceIcons.DrawBook(b, new Rectangle(detail.X + 12, detail.Bottom - 72, 24, 24));
        this.DrawFitText(
            b,
            this.translation.Get("world-commerce.detail.knowledge-managed").ToString(),
            new Rectangle(detail.X + 42, detail.Bottom - 74, Math.Max(20, detail.Width - 54), 22),
            MutedInk,
            0.67f);
        this.DrawPrimaryButton(
            b,
            this.DetailBuyButton(detail),
            this.translation.Get("world-commerce.detail.buy").ToString(),
            enabled: true,
            bag: true);
    }

    private void DrawDetail(SpriteBatch b)
    {
        ProductOffer? product = this.state.SelectedProduct;
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        if (product is null)
        {
            WorldCommerceIcons.DrawWarning(b, new Rectangle(surface.Center.X - 22, surface.Center.Y - 22, 44, 44));
            return;
        }

        int y = surface.Y + 16;
        this.textures.DrawProductIcon(b, product.Definition, new Rectangle(surface.X + 18, y, 72, 72));
        int textX = surface.X + 104;
        int textWidth = Math.Max(40, surface.Width - 122);
        this.DrawFitText(b, this.module.GetProductDisplayName(product), new Rectangle(textX, y + 2, textWidth, 32), Ink, 1.02f);
        this.DrawFitText(b, product.Content.StyleName, new Rectangle(textX, y + 36, textWidth, 26), MutedInk, 0.86f);
        this.DrawPriceDelivery(b, product, new Rectangle(textX, y + 60, textWidth, 32));
        y += 88;
        Rectangle knowledgeButton = this.SecondaryButtonRect(surface);
        int leftWidth = Math.Max(20, surface.Width - 200);
        int contentBottom = knowledgeButton.Y - 8;
        bool showKnowledge = surface.Height >= 270 && contentBottom - y >= 56;
        int descriptionHeight = Math.Max(24, contentBottom - y - (showKnowledge ? 52 : 4));
        y = this.DrawWrappedText(
            b,
            product.Content.Description,
            new Rectangle(surface.X + 18, y, leftWidth, descriptionHeight),
            MutedInk,
            0.75f);

        if (showKnowledge)
        {
            int knowledgeHeight = Math.Max(40, contentBottom - y);
            Rectangle knowledgeArea = new Rectangle(surface.X + 18, y, leftWidth, knowledgeHeight);
            b.Draw(Game1.staminaRect, knowledgeArea, Panel);
            WorldCommerceIcons.DrawBook(b, new Rectangle(knowledgeArea.X + 10, knowledgeArea.Y + 8, 24, 24));
            this.DrawWrappedText(
                b,
                this.KnowledgePreview(product),
                new Rectangle(knowledgeArea.X + 42, knowledgeArea.Y + 8, Math.Max(20, knowledgeArea.Width - 54), Math.Max(22, knowledgeArea.Height - 14)),
                MutedInk,
                0.68f);
        }

        this.DrawPrimaryButton(
            b,
            this.PrimaryButtonRect(surface),
            this.translation.Get("world-commerce.detail.buy").ToString(),
            enabled: true,
            bag: true);
        this.DrawSmallButton(
            b,
            this.SecondaryButtonRect(surface),
            this.translation.Get("world-commerce.detail.knowledge").ToString(),
            enabled: true,
            book: true);
    }

    private void DrawPriceDelivery(SpriteBatch b, ProductOffer product, Rectangle bounds)
    {
        WorldCommerceIcons.DrawCoin(b, new Rectangle(bounds.X, bounds.Y + 4, 18, 18));
        this.DrawText(b, product.Definition.Price.ToString(), new Vector2(bounds.X + 24, bounds.Y + 1), Ink, 0.76f);
        int calendarX = bounds.X + Math.Max(92, bounds.Width / 3);
        WorldCommerceIcons.DrawCalendar(b, new Rectangle(calendarX, bounds.Y + 3, 20, 20));
        this.DrawText(b, product.Definition.DeliveryDays.ToString(), new Vector2(calendarX + 26, bounds.Y + 1), Ink, 0.76f);
    }

}
