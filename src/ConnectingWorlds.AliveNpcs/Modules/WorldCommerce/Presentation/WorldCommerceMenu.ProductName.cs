using System;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed partial class WorldCommerceMenu
{
    private Rectangle ProductNameButtonRect(Rectangle surface)
    {
        return ToXna(WorldCommercePageLayout.ProductNameButton(FromXna(surface)));
    }

    private Rectangle KnowledgeStatusRect(Rectangle surface)
    {
        Rectangle nameButton = this.ProductNameButtonRect(surface);
        int left = surface.X + 160;
        return new Rectangle(
            left,
            surface.Y + 6,
            Math.Max(20, nameButton.X - left - 8),
            22);
    }

    private void DrawProductNameButton(SpriteBatch b, Rectangle surface)
    {
        this.DrawSmallButton(
            b,
            this.ProductNameButtonRect(surface),
            this.translation.Get("world-commerce.name.custom").ToString(),
            enabled: true,
            book: false);
    }

    private void DrawProductNameEditor(SpriteBatch b)
    {
        ProductOffer? product = this.state.SelectedProduct;
        if (!this.productNameEditorOpen || product is null)
            return;

        Rectangle surface = this.BodySurface();
        WorldCommerceProductNameLayout geometry = WorldCommercePageLayout.ProductNameEditor(FromXna(surface));
        Rectangle panel = ToXna(geometry.Panel);
        Rectangle save = ToXna(geometry.Save);
        Rectangle cancel = ToXna(geometry.Cancel);
        Rectangle reset = ToXna(geometry.Reset);

        b.Draw(
            Game1.staminaRect,
            new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
            Color.Black * 0.5f);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);
        this.DrawText(
            b,
            this.translation.Get("world-commerce.name.title").ToString(),
            new Vector2(panel.X + 16, panel.Y + 10),
            Ink,
            0.84f);
        this.productNameInput?.Draw(b);
        if (this.productNameStatus.Length > 0)
        {
            this.DrawFitText(
                b,
                this.productNameStatus,
                new Rectangle(panel.X + 16, ToXna(geometry.Input).Bottom + 4, Math.Max(20, panel.Width - 32), 22),
                MutedInk,
                0.68f);
        }

        this.DrawSmallButton(
            b,
            save,
            this.translation.Get("world-commerce.name.save").ToString(),
            enabled: true,
            book: false);
        this.DrawSmallButton(
            b,
            cancel,
            this.translation.Get("world-commerce.name.cancel").ToString(),
            enabled: true,
            book: false);
        this.DrawSmallButton(
            b,
            reset,
            this.translation.Get("world-commerce.name.reset").ToString(),
            enabled: this.module.HasProductNameOverride(product),
            book: false);
    }

    private void HandleProductNameEditorClick(int x, int y)
    {
        ProductOffer? product = this.state.SelectedProduct;
        if (product is null)
        {
            this.CloseProductNameEditor();
            return;
        }

        if (this.productNameInput?.Contains(x, y) == true)
        {
            this.productNameInput.Focus();
            return;
        }

        WorldCommerceProductNameLayout geometry = WorldCommercePageLayout.ProductNameEditor(FromXna(this.BodySurface()));
        if (ToXna(geometry.Save).Contains(x, y))
        {
            this.SaveProductName(product, resetToOfficial: false);
            return;
        }
        if (ToXna(geometry.Cancel).Contains(x, y))
        {
            this.CloseProductNameEditor();
            return;
        }
        if (ToXna(geometry.Reset).Contains(x, y)
            && this.module.HasProductNameOverride(product))
        {
            this.SaveProductName(product, resetToOfficial: true);
            return;
        }
        if (!ToXna(geometry.Panel).Contains(x, y))
            this.CloseProductNameEditor();
    }

    private void OpenProductNameEditor()
    {
        ProductOffer? product = this.state.SelectedProduct;
        if (product is null)
            return;

        this.BlurInputs();
        this.productNameDraft = this.module.GetProductDisplayName(product);
        this.productNameStatus = "";
        this.productNameEditorOpen = true;
        this.InvalidateInputs();
        Game1.playSound("smallSelect");
    }

    private void SaveProductName(ProductOffer product, bool resetToOfficial)
    {
        this.BlurInputs();
        string value = resetToOfficial ? product.Content.Name : this.productNameDraft;
        ProductDisplayNameUpdateResult result = this.module.SaveProductDisplayName(product, value);
        if (result.NameStatus is not ProductNameOverrideStatus.Saved
            and not ProductNameOverrideStatus.Cleared)
        {
            this.productNameStatus = this.translation.Get("world-commerce.name.failed").ToString();
            Game1.playSound("cancel");
            return;
        }

        this.productNameStatus = result.KnowledgeStatus switch
        {
            ProductNameKnowledgeSyncStatus.Failed => this.translation.Get("world-commerce.name.saved-knowledge-failed").ToString(),
            ProductNameKnowledgeSyncStatus.Unavailable => this.translation.Get("world-commerce.name.saved-knowledge-unavailable").ToString(),
            _ when result.NameStatus == ProductNameOverrideStatus.Cleared => this.translation.Get("world-commerce.name.cleared").ToString(),
            _ => this.translation.Get("world-commerce.name.saved").ToString()
        };
        this.productNameEditorOpen = false;
        this.productNameInput = null;
        this.knowledgeDraftLoaded = false;
        if (this.state.Page == WorldCommercePage.Knowledge && this.module.IsKnowledgeAvailable)
            this.LoadKnowledgeDraft();
        this.InvalidateInputs();
        Game1.playSound("purchase");
    }

    private void CloseProductNameEditor()
    {
        this.BlurInputs();
        this.productNameEditorOpen = false;
        this.productNameInput = null;
        this.productNameStatus = "";
        this.InvalidateInputs();
        Game1.playSound("bigDeSelect");
    }
}