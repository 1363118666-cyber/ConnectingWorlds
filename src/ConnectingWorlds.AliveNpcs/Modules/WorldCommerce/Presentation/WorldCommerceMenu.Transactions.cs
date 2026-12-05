using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal sealed partial class WorldCommerceMenu
{
    private void DrawRecipients(SpriteBatch b)
    {
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        this.DrawText(
            b,
            this.translation.Get("world-commerce.choose-recipient").ToString(),
            new Vector2(surface.X + 16, surface.Y + 12),
            Ink,
            0.95f);
        this.recipientSearchInput?.Draw(b);

        Rectangle listArea = ToXna(WorldCommercePageLayout.RecipientListArea(FromXna(surface)));
        IReadOnlyList<CommerceRecipient> recipients = this.GetFilteredRecipients();
        if (recipients.Count == 0)
        {
            WorldCommerceIcons.DrawPerson(b, new Rectangle(listArea.Center.X - 22, listArea.Y + 20, 44, 44));
            string message = this.recipientSearch.Length > 0
                ? this.translation.Get("world-commerce.search.no-recipients").ToString()
                : this.translation.Get("world-commerce.choose-recipient.empty").ToString();
            this.DrawWrappedText(
                b,
                message,
                new Rectangle(listArea.X + 16, listArea.Y + 76, Math.Max(20, listArea.Width - 32), 60),
                MutedInk,
                0.9f);
            return;
        }

        int rowHeight = 50;
        int gap = 6;
        int rows = Math.Max(1, (listArea.Height + gap) / (rowHeight + gap));
        this.recipientScroll = Math.Clamp(
            this.recipientScroll,
            0,
            Math.Max(0, recipients.Count - rows));
        int y = listArea.Y;
        for (int index = this.recipientScroll;
             index < recipients.Count && y + rowHeight <= listArea.Bottom;
             index++)
        {
            CommerceRecipient recipient = recipients[index];
            var row = new Rectangle(listArea.X, y, Math.Max(1, listArea.Width), rowHeight);
            b.Draw(Game1.staminaRect, row, new Color(244, 226, 190));
            WorldCommerceIcons.DrawPerson(b, new Rectangle(row.X + 8, row.Y + 9, 32, 32));
            this.DrawFitText(
                b,
                recipient.DisplayName,
                new Rectangle(row.X + 50, row.Y + 13, Math.Max(20, row.Width - 60), 26),
                Ink,
                0.92f);
            y += rowHeight + gap;
        }
    }
    private void DrawConfirm(SpriteBatch b)
    {
        ProductOffer? product = this.state.SelectedProduct;
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        if (product is null)
            return;

        this.DrawText(
            b,
            this.translation.Get("world-commerce.confirm.title").ToString(),
            new Vector2(surface.X + 16, surface.Y + 12),
            Ink,
            0.86f);
        WorldCommerceIcons.DrawPerson(b, new Rectangle(surface.X + 18, surface.Y + 48, 30, 30));
        this.DrawFitText(
            b,
            this.state.RecipientDisplayName,
            new Rectangle(surface.X + 56, surface.Y + 50, Math.Max(20, surface.Width - 80), 24),
            Ink,
            0.9f);
        this.textures.DrawProductIcon(b, product.Definition, new Rectangle(surface.X + 18, surface.Y + 84, 30, 30));
        this.DrawFitText(
            b,
            this.module.GetProductDisplayName(product),
            new Rectangle(surface.X + 56, surface.Y + 86, Math.Max(20, surface.Width - 80), 24),
            Ink,
            0.9f);
        WorldCommerceIcons.DrawCoin(b, new Rectangle(surface.X + 18, surface.Y + 120, 18, 18));
        this.DrawText(b, product.Definition.Price.ToString(), new Vector2(surface.X + 42, surface.Y + 116), Ink, 0.78f);

        this.noteInput?.Draw(b);

        PurchaseStatus gate = this.confirmGate;
        bool enabled = WorldCommercePurchaseEligibility.CanPurchase(gate);
        this.DrawPrimaryButton(
            b,
            this.PrimaryButtonRect(surface),
            this.translation.Get("world-commerce.confirm.buy").ToString(),
            enabled,
            bag: true);
        if (!enabled)
        {
            WorldCommerceIcons.DrawLock(b, new Rectangle(surface.Right - 190, surface.Bottom - 84, 20, 20));
            this.DrawFitText(
                b,
                this.GateText(gate),
                new Rectangle(surface.X + 16, surface.Bottom - 88, Math.Max(20, surface.Width - 220), 24),
                MutedInk,
                0.68f);
        }
        else if (this.actionMessage.Length > 0)
        {
            this.DrawFitText(
                b,
                this.actionMessage,
                new Rectangle(surface.X + 16, surface.Bottom - 88, Math.Max(20, surface.Width - 220), 24),
                MutedInk,
                0.68f);
        }
    }

    private void DrawResult(SpriteBatch b)
    {
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        PurchaseResult? result = this.state.LastPurchase;
        bool success = result?.Status == PurchaseStatus.Success;
        if (success)
            WorldCommerceIcons.DrawCheck(b, new Rectangle(surface.Center.X - 24, surface.Y + 24, 48, 48));
        else
            WorldCommerceIcons.DrawWarning(b, new Rectangle(surface.Center.X - 24, surface.Y + 24, 48, 48));

        this.DrawWrappedText(
            b,
            this.ResultText(result),
            new Rectangle(surface.X + 20, surface.Y + 84, Math.Max(20, surface.Width - 40), Math.Max(40, surface.Height - 150)),
            success ? Ink : MutedInk,
            0.82f);
        this.DrawPrimaryButton(
            b,
            this.PrimaryButtonRect(surface),
            this.translation.Get("world-commerce.result.done").ToString(),
            enabled: true,
            bag: false);
    }

    private void DrawOrders(SpriteBatch b)
    {
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        WorldCommerceIcons.DrawReceipt(b, new Rectangle(surface.X + 14, surface.Y + 12, 28, 28));
        this.DrawText(
            b,
            this.translation.Get("world-commerce.orders").ToString(),
            new Vector2(surface.X + 50, surface.Y + 15),
            Ink,
            0.86f);

        IReadOnlyList<VirtualGiftOrder> orders = this.module.GetOrders();
        if (orders.Count == 0)
        {
            this.DrawWrappedText(
                b,
                this.translation.Get("world-commerce.orders.empty").ToString(),
                new Rectangle(surface.X + 16, surface.Y + 58, Math.Max(20, surface.Width - 32), 60),
                MutedInk,
                0.78f);
            return;
        }

        int rowHeight = 62;
        int gap = 6;
        int top = surface.Y + 50;
        int rows = Math.Max(1, (surface.Height - 58) / (rowHeight + gap));
        this.orderScroll = Math.Clamp(this.orderScroll, 0, Math.Max(0, orders.Count - rows));
        int y = top;
        for (int index = this.orderScroll; index < orders.Count && y + rowHeight <= surface.Bottom - 8; index++)
        {
            VirtualGiftOrder order = orders[index];
            var row = new Rectangle(surface.X + 10, y, Math.Max(1, surface.Width - 20), rowHeight);
            b.Draw(Game1.staminaRect, row, new Color(244, 226, 190));
            WorldCommerceIcons.DrawReceipt(b, new Rectangle(row.X + 8, row.Y + 8, 32, 32));
            string recipient = string.IsNullOrWhiteSpace(order.RecipientDisplayNameSnapshot)
                ? order.RecipientNpcName
                : order.RecipientDisplayNameSnapshot;
            this.DrawFitText(
                b,
                order.ProductNameSnapshot + " -> " + recipient,
                new Rectangle(row.X + 50, row.Y + 7, Math.Max(30, row.Width - 170), 24),
                Ink,
                0.8f);
            WorldCommerceIcons.DrawCoin(b, new Rectangle(row.X + 50, row.Y + 36, 12, 12));
            this.DrawText(b, order.PricePaid.ToString(), new Vector2(row.X + 66, row.Y + 32), Ink, 0.66f);
            this.DrawFitText(
                b,
                this.StatusText(order.Status),
                new Rectangle(row.Right - 108, row.Y + 8, 98, 22),
                Ink,
                0.67f);
            this.DrawText(
                b,
                this.Format("world-commerce.orders.attempts", "count", order.AttemptCount.ToString()),
                new Vector2(row.Right - 108, row.Y + 34),
                MutedInk,
                0.7f);
            y += rowHeight + gap;
        }
    }

    private void DrawKnowledge(SpriteBatch b)
    {
        Rectangle surface = this.BodySurface();
        b.Draw(Game1.staminaRect, surface, Paper);
        this.DrawText(
            b,
            this.translation.Get("world-commerce.knowledge.title").ToString(),
            new Vector2(surface.X + 16, surface.Y + 10),
            Ink,
            0.84f);
        this.DrawProductNameButton(b, surface);

        if (!this.module.IsKnowledgeAvailable)
        {
            WorldCommerceIcons.DrawLock(b, new Rectangle(surface.Center.X - 20, surface.Y + 42, 40, 40));
            this.DrawWrappedText(
                b,
                this.translation.Get("world-commerce.knowledge.unavailable").ToString(),
                new Rectangle(surface.X + 20, surface.Y + 90, Math.Max(20, surface.Width - 40), 80),
                MutedInk,
                0.9f);
            if (this.productNameStatus.Length > 0)
            {
                this.DrawFitText(
                    b,
                    this.productNameStatus,
                    this.KnowledgeStatusRect(surface),
                    MutedInk,
                    0.68f);
            }
            return;
        }

        this.knowledgeContentInput?.Draw(b);
        this.knowledgeKeywordsInput?.Draw(b);

        this.DrawToggle(
            b,
            this.KnowledgeAnyRect(surface),
            this.translation.Get("world-commerce.knowledge.any").ToString(),
            this.knowledgeMatchMode == WorldKnowledgeBridgeMatchMode.Any);
        this.DrawToggle(
            b,
            this.KnowledgeAllRect(surface),
            this.translation.Get("world-commerce.knowledge.all").ToString(),
            this.knowledgeMatchMode == WorldKnowledgeBridgeMatchMode.All);
        this.DrawToggle(
            b,
            this.KnowledgeEnabledRect(surface),
            this.translation.Get("world-commerce.knowledge.enabled").ToString(),
            this.knowledgeEnabled);

        this.DrawPrimaryButton(
            b,
            this.PrimaryButtonRect(surface),
            this.translation.Get("world-commerce.knowledge.save").ToString(),
            enabled: true,
            bag: false);
        string status = this.productNameStatus.Length > 0
            ? this.productNameStatus
            : this.knowledgeStatus;
        if (status.Length > 0)
        {
            this.DrawFitText(
                b,
                status,
                this.KnowledgeStatusRect(surface),
                MutedInk,
                0.68f);
        }
    }
    private void HandleBrowseClick(int x, int y)
    {
        foreach ((string category, Rectangle rect) in this.PrepareCategorySlots(ToXna(this.layout.CategoryRail)))
        {
            if (!rect.Contains(x, y))
                continue;
            this.state.SelectCategory(category);
            this.productScroll = 0;
            Game1.playSound("smallSelect");
            return;
        }

        Rectangle gridArea = ToXna(WorldCommercePageLayout.ProductGridArea(this.layout.Content));
        IReadOnlyList<ProductOffer> products = this.GetFilteredProducts();
        WorldCommerceProductGridMetrics grid = WorldCommerceProductGridLayout.Calculate(
            FromXna(gridArea),
            products.Count);
        if (gridArea.Contains(x, y))
        {
            int column = Math.Max(0, (x - gridArea.X) / (grid.CardWidth + grid.Gap));
            int row = Math.Max(0, (y - gridArea.Y) / (grid.CardHeight + grid.Gap));
            if (column < grid.Columns && row < grid.VisibleRows)
            {
                int visibleIndex = row * grid.Columns + column;
                WorldCommerceRect card = WorldCommerceProductGridLayout.CardRect(
                    FromXna(gridArea),
                    grid,
                    visibleIndex);
                int index = this.productScroll + visibleIndex;
                if (ToXna(card).Contains(x, y) && index >= 0 && index < products.Count)
                {
                    ProductOffer product = products[index];
                    bool selected = this.layout.Detail.Width > 0
                        ? this.state.PreviewProduct(product.Definition.ProductId)
                        : this.state.SelectProduct(product.Definition.ProductId);
                    if (selected)
                        Game1.playSound("smallSelect");
                    this.InvalidateInputs();
                    return;
                }
            }
        }

        if (this.layout.Detail.Width > 0
            && this.state.SelectedProduct is not null
            && this.DetailBuyButton(ToXna(this.layout.Detail)).Contains(x, y))
        {
            this.state.SelectProduct(this.state.SelectedProduct.Definition.ProductId);
            this.InvalidateInputs();
            Game1.playSound("bigSelect");
        }
    }

    private void HandleDetailClick(int x, int y)
    {
        Rectangle surface = this.BodySurface();
        if (this.PrimaryButtonRect(surface).Contains(x, y)
            && this.state.SelectedProduct is not null)
        {
            this.cachedRecipients = this.module.GetRecipients();
            this.recipientSearch = "";
            this.recipientScroll = 0;
            this.state.OpenRecipientPicker();
            this.InvalidateInputs();
            Game1.playSound("bigSelect");
            return;
        }

        if (this.SecondaryButtonRect(surface).Contains(x, y))
        {
            this.OpenKnowledgeDraft();
            this.state.OpenKnowledge();
            this.InvalidateInputs();
            Game1.playSound("bigSelect");
        }
    }

    private void HandleRecipientClick(int x, int y)
    {
        Rectangle surface = this.BodySurface();
        Rectangle listArea = ToXna(WorldCommercePageLayout.RecipientListArea(FromXna(surface)));
        IReadOnlyList<CommerceRecipient> recipients = this.GetFilteredRecipients();
        if (!listArea.Contains(x, y))
            return;

        int rowHeight = 50;
        int gap = 6;
        int visibleRows = Math.Max(1, (listArea.Height + gap) / (rowHeight + gap));
        int row = (y - listArea.Y) / (rowHeight + gap);
        int rowTop = listArea.Y + row * (rowHeight + gap);
        if (y >= rowTop + rowHeight)
            return;

        int index = row + this.recipientScroll;
        if (index < 0 || index >= recipients.Count
            || index >= this.recipientScroll + visibleRows)
        {
            return;
        }

        CommerceRecipient recipient = recipients[index];
        if (this.state.SelectRecipient(recipient.NpcName, recipient.DisplayName))
        {
            this.confirmGate = this.module.EvaluatePurchase(
                this.state.SelectedProduct,
                this.state.RecipientNpcName);
            this.InvalidateInputs();
            Game1.playSound("bigSelect");
        }
    }

    private void HandleConfirmClick(int x, int y)
    {
        Rectangle surface = this.BodySurface();
        if (!this.PrimaryButtonRect(surface).Contains(x, y)
            || this.state.SelectedProduct is null)
        {
            return;
        }

        this.BlurInputs();
        this.confirmGate = this.module.EvaluatePurchase(
            this.state.SelectedProduct,
            this.state.RecipientNpcName);
        PurchaseStatus gate = this.confirmGate;
        if (!WorldCommercePurchaseEligibility.CanPurchase(gate))
        {
            this.actionMessage = this.GateText(gate);
            Game1.playSound("cancel");
            return;
        }

        PurchaseResult result = this.module.PurchaseOffer(
            this.state.SelectedProduct,
            this.state.RecipientNpcName,
            this.state.RecipientDisplayName,
            this.state.PlayerNote);
        this.state.ShowPurchaseResult(result);
        this.InvalidateInputs();
        Game1.playSound(result.Status == PurchaseStatus.Success ? "purchase" : "cancel");
    }

    private void HandleResultClick(int x, int y)
    {
        if (this.PrimaryButtonRect(this.BodySurface()).Contains(x, y))
        {
            this.state.Back();
            this.InvalidateInputs();
            Game1.playSound("bigDeSelect");
        }
    }

    private void HandleKnowledgeClick(int x, int y)
    {
        Rectangle surface = this.BodySurface();
        if (this.ProductNameButtonRect(surface).Contains(x, y))
        {
            this.OpenProductNameEditor();
            return;
        }
        if (!this.module.IsKnowledgeAvailable)
            return;

        if (this.PrimaryButtonRect(surface).Contains(x, y))
        {
            this.SaveKnowledge();
            return;
        }

        Rectangle anyRect = this.KnowledgeAnyRect(surface);
        Rectangle allRect = this.KnowledgeAllRect(surface);
        if (anyRect.Contains(x, y))
        {
            this.knowledgeMatchMode = WorldKnowledgeBridgeMatchMode.Any;
            Game1.playSound("smallSelect");
            return;
        }
        if (allRect.Contains(x, y))
        {
            this.knowledgeMatchMode = WorldKnowledgeBridgeMatchMode.All;
            Game1.playSound("smallSelect");
            return;
        }
        if (this.KnowledgeEnabledRect(surface).Contains(x, y))
        {
            this.knowledgeEnabled = !this.knowledgeEnabled;
            Game1.playSound("smallSelect");
        }
    }

    private void SaveKnowledge()
    {
        ProductOffer? product = this.state.SelectedProduct;
        if (product is null)
            return;

        this.BlurInputs();
        WorldKnowledgeBridgeEntry entry = this.module.GetProductKnowledge(product)
            ?? this.module.CreateDefaultProductKnowledge(product);
        entry.Content = this.knowledgeContent;
        entry.Keywords = WorldCommerceKeywordParser.Merge(
            WorldCommerceKeywordParser.Parse(this.knowledgeKeywords),
            this.module.GetProductDisplayName(product));
        entry.MatchMode = this.knowledgeMatchMode;
        entry.Enabled = this.knowledgeEnabled;
        WorldKnowledgeBridgeSaveResult result = this.module.SaveProductKnowledge(entry);
        this.knowledgeStatus = result.Status == WorldKnowledgeBridgeSaveStatus.Saved
            ? this.translation.Get("world-commerce.knowledge.saved").ToString()
            : this.translation.Get("world-commerce.knowledge.failed").ToString();
        Game1.playSound(result.Status == WorldKnowledgeBridgeSaveStatus.Saved ? "purchase" : "cancel");
    }

    private void OpenKnowledgeDraft()
    {
        this.knowledgeDraftLoaded = false;
        this.knowledgeStatus = "";
        this.productNameStatus = "";
        this.LoadKnowledgeDraft();
    }

    private void LoadKnowledgeDraft()
    {
        ProductOffer? product = this.state.SelectedProduct;
        if (product is null || this.knowledgeDraftLoaded || !this.module.IsKnowledgeAvailable)
            return;

        WorldKnowledgeBridgeEntry entry = this.module.GetProductKnowledge(product)
            ?? this.module.CreateDefaultProductKnowledge(product);
        this.knowledgeContent = entry.Content ?? "";
        this.knowledgeKeywords = string.Join(", ", entry.Keywords ?? new List<string>());
        this.knowledgeMatchMode = entry.MatchMode;
        this.knowledgeEnabled = entry.Enabled;
        this.knowledgeDraftLoaded = true;
    }

}
