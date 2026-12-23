using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Icon-first store shell with browse, purchase, result, order and knowledge pages.</summary>
internal sealed partial class WorldCommerceMenu : IClickableMenu
{
    private static readonly Color Ink = new(61, 42, 25);
    private static readonly Color MutedInk = new(91, 67, 42);
    private static readonly Color Paper = new(255, 249, 235);
    private static readonly Color Panel = new(248, 233, 201);
    private static readonly Color Highlight = new(241, 211, 144);
    private static readonly Color Disabled = new(205, 194, 172);

    private readonly ITranslationHelper translation;
    private readonly WorldCommerceModule module;
    private readonly WorldCommercePageState state;
    private readonly WorldCommerceTextureCache textures;
    private WorldCommerceLayout layout;
    private IReadOnlyList<CommerceRecipient>? cachedRecipients;

    private WorldCommerceTextInput? noteInput;
    private WorldCommerceTextInput? productSearchInput;
    private WorldCommerceTextInput? recipientSearchInput;
    private WorldCommerceMultilineTextInput? knowledgeContentInput;
    private WorldCommerceMultilineTextInput? knowledgeKeywordsInput;
    private WorldCommerceTextInput? productNameInput;
    private string inputKey = "";
    private string productSearch = "";
    private string recipientSearch = "";
    private string knowledgeContent = "";
    private string knowledgeKeywords = "";
    private string productNameDraft = "";
    private string productNameStatus = "";
    private bool productNameEditorOpen;
    private WorldKnowledgeBridgeMatchMode knowledgeMatchMode = WorldKnowledgeBridgeMatchMode.Any;
    private bool knowledgeEnabled = true;
    private bool knowledgeDraftLoaded;
    private string knowledgeStatus = "";
    private string actionMessage = "";
    private PurchaseStatus confirmGate = PurchaseStatus.InvalidRequest;

    private int productScroll;
    private int recipientScroll;
    private int orderScroll;

    public WorldCommerceMenu(
        ITranslationHelper translation,
        WorldCommerceModule module,
        WorldCommerceTextureCache textures)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height, showUpperRightCloseButton: false)
    {
        this.translation = translation;
        this.module = module;
        this.textures = textures;
        this.state = new WorldCommercePageState(module.Catalog, module.Locale);
        this.layout = this.CalculateLayout();
    }

    public override void draw(SpriteBatch b)
    {
        this.layout = this.CalculateLayout();
        this.EnsureInputs();
        this.productSearchInput?.Update();
        this.recipientSearchInput?.Update();
        b.Draw(
            Game1.staminaRect,
            new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
            Color.Black * 0.55f);

        Rectangle frame = ToXna(this.layout.Frame);
        IClickableMenu.drawTextureBox(b, frame.X, frame.Y, frame.Width, frame.Height, Color.White);
        this.DrawHeader(b);

        switch (this.state.Page)
        {
            case WorldCommercePage.Browse:
                this.DrawBrowse(b);
                break;
            case WorldCommercePage.Detail:
                this.DrawDetail(b);
                break;
            case WorldCommercePage.ChooseRecipient:
                this.DrawRecipients(b);
                break;
            case WorldCommercePage.Confirm:
                this.DrawConfirm(b);
                break;
            case WorldCommercePage.Result:
                this.DrawResult(b);
                break;
            case WorldCommercePage.Orders:
                this.DrawOrders(b);
                break;
            case WorldCommercePage.Knowledge:
                this.DrawKnowledge(b);
                break;
        }

        this.DrawOrdersButton(b);
        if (this.productNameEditorOpen)
            this.DrawProductNameEditor(b);
        base.draw(b);
        this.drawMouse(b);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        this.layout = this.CalculateLayout();
        if (this.productNameEditorOpen)
        {
            this.HandleProductNameEditorClick(x, y);
            return;
        }

        if (this.state.Page != WorldCommercePage.Browse
            && this.BackButtonRect().Contains(x, y))
        {
            this.NavigateBack();
            return;
        }

        if (ToXna(this.layout.Close).Contains(x, y))
        {
            this.Close();
            return;
        }

        if (ToXna(this.layout.OrdersButton).Contains(x, y))
        {
            this.BlurInputs();
            if (this.state.Page == WorldCommercePage.Orders)
                this.state.Back();
            else
                this.state.OpenOrders();
            this.InvalidateInputs();
            Game1.playSound(this.state.Page == WorldCommercePage.Orders ? "bigSelect" : "bigDeSelect");
            return;
        }

        if (this.TryFocusInput(x, y))
            return;

        this.BlurInputs();
        switch (this.state.Page)
        {
            case WorldCommercePage.Browse:
                this.HandleBrowseClick(x, y);
                break;
            case WorldCommercePage.Detail:
                this.HandleDetailClick(x, y);
                break;
            case WorldCommercePage.ChooseRecipient:
                this.HandleRecipientClick(x, y);
                break;
            case WorldCommercePage.Confirm:
                this.HandleConfirmClick(x, y);
                break;
            case WorldCommercePage.Result:
                this.HandleResultClick(x, y);
                break;
            case WorldCommercePage.Knowledge:
                this.HandleKnowledgeClick(x, y);
                break;
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        int delta = -Math.Sign(direction);
        switch (this.state.Page)
        {
            case WorldCommercePage.Browse:
            {
                WorldCommerceRect content = this.layout.Content;
                WorldCommerceRect gridArea = WorldCommercePageLayout.ProductGridArea(content);
                IReadOnlyList<ProductOffer> products = this.GetFilteredProducts();
                WorldCommerceProductGridMetrics grid = WorldCommerceProductGridLayout.Calculate(gridArea, products.Count);
                int visible = WorldCommerceProductGridLayout.VisibleItemCount(grid, products.Count);
                this.productScroll = Math.Clamp(
                    this.productScroll + delta * Math.Max(1, grid.Columns),
                    0,
                    Math.Max(0, products.Count - visible));
                break;
            }
            case WorldCommercePage.ChooseRecipient:
            {
                IReadOnlyList<CommerceRecipient> recipients = this.GetFilteredRecipients();
                this.recipientScroll = Math.Clamp(
                    this.recipientScroll + delta,
                    0,
                    Math.Max(0, recipients.Count - 1));
                break;
            }
            case WorldCommercePage.Orders:
                this.orderScroll = Math.Max(0, this.orderScroll + delta);
                break;
            case WorldCommercePage.Knowledge:
                if (this.knowledgeContentInput?.IsFocused == true)
                    this.knowledgeContentInput.Scroll(direction);
                else if (this.knowledgeKeywordsInput?.IsFocused == true)
                    this.knowledgeKeywordsInput.Scroll(direction);
                else
                    base.receiveScrollWheelAction(direction);
                break;
            default:
                base.receiveScrollWheelAction(direction);
                break;
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            if (this.HasFocusedInput)
            {
                this.BlurInputs();
                return;
            }

            if (this.productNameEditorOpen)
            {
                this.CloseProductNameEditor();
                return;
            }

            if (this.state.Page != WorldCommercePage.Browse)
            {
                this.NavigateBack();
                return;
            }

            this.Close();
            return;
        }

        if (this.TryCycleBrowseCategory(
            key is Keys.Up or Keys.Left ? -1 :
            key is Keys.Down or Keys.Right ? 1 : 0))
        {
            return;
        }

        base.receiveKeyPress(key);
    }

    public override void receiveGamePadButton(Buttons button)
    {
        if (this.TryCycleBrowseCategory(
            button is Buttons.DPadUp or Buttons.DPadLeft ? -1 :
            button is Buttons.DPadDown or Buttons.DPadRight ? 1 : 0))
        {
            return;
        }

        base.receiveGamePadButton(button);
    }

    private bool TryCycleBrowseCategory(int direction)
    {
        if (direction == 0
            || this.state.Page != WorldCommercePage.Browse
            || this.HasFocusedInput)
        {
            return false;
        }

        this.state.CycleCategory(direction);
        this.productScroll = 0;
        this.InvalidateInputs();
        Game1.playSound("smallSelect");
        return true;
    }

    public override void emergencyShutDown()
    {
        this.BlurInputs();
        base.emergencyShutDown();
    }

    private bool HasFocusedInput => this.noteInput?.IsFocused == true
        || this.productSearchInput?.IsFocused == true
        || this.recipientSearchInput?.IsFocused == true
        || this.knowledgeContentInput?.IsFocused == true
        || this.knowledgeKeywordsInput?.IsFocused == true
        || this.productNameInput?.IsFocused == true;

    private void NavigateBack()
    {
        this.BlurInputs();
        this.state.Back();
        this.actionMessage = "";
        this.InvalidateInputs();
        Game1.playSound("bigDeSelect");
    }

    private WorldCommerceLayout CalculateLayout()
    {
        var viewport = new WorldCommerceRect(
            Game1.uiViewport.X,
            Game1.uiViewport.Y,
            Game1.uiViewport.Width,
            Game1.uiViewport.Height);
        return WorldCommerceLayout.Calculate(viewport);
    }

    private void DrawHeader(SpriteBatch b)
    {
        Rectangle header = ToXna(this.layout.Header);
        b.Draw(Game1.staminaRect, header, new Color(238, 218, 170));

        Rectangle back = this.BackButtonRect();
        if (this.state.Page != WorldCommercePage.Browse)
        {
            b.Draw(Game1.staminaRect, back, new Color(232, 201, 141));
            WorldCommerceIcons.DrawBack(b, Inset(back, 7, 7));
        }

        string title = this.translation.Get("world-commerce.app.name").ToString();
        int titleX = this.state.Page == WorldCommercePage.Browse ? header.X + 10 : back.Right + 8;
        this.DrawText(b, title, new Vector2(titleX, header.Y + 9), Ink, 0.96f);

        Rectangle wallet = ToXna(this.layout.Wallet);
        int iconSize = Math.Max(18, Math.Min(wallet.Height, wallet.Width / 3));
        var walletIcon = new Rectangle(wallet.X, wallet.Y, iconSize, iconSize);
        WorldCommerceIcons.DrawWallet(b, Inset(walletIcon, 3, 3));
        this.DrawText(
            b,
            (Game1.player?.Money ?? 0).ToString(),
            new Vector2(walletIcon.Right + 6, wallet.Y + Math.Max(1, (wallet.Height - 20) / 2)),
            Ink,
            0.8f);

        Rectangle close = ToXna(this.layout.Close);
        b.Draw(Game1.staminaRect, close, new Color(141, 81, 50));
        this.DrawText(b, "X", new Vector2(close.Center.X - 6, close.Center.Y - 13), Color.White, 0.95f);
    }

    private void DrawOrdersButton(SpriteBatch b)
    {
        Rectangle button = ToXna(this.layout.OrdersButton);
        b.Draw(Game1.staminaRect, button, this.state.Page == WorldCommercePage.Orders ? Highlight : Panel);
        int iconSize = Math.Max(16, Math.Min(button.Height - 8, button.Width - 8));
        WorldCommerceIcons.DrawReceipt(
            b,
            new Rectangle(button.Center.X - iconSize / 2, button.Center.Y - iconSize / 2, iconSize, iconSize));
    }

    private void EnsureInputs()
    {
        Rectangle surface = this.BodySurface();
        string key = this.state.Page + "|" + surface.Width + "x" + surface.Height
            + "|name-editor:" + this.productNameEditorOpen;
        if (string.Equals(this.inputKey, key, StringComparison.Ordinal))
            return;

        this.BlurInputs();
        this.noteInput = null;
        this.productSearchInput = null;
        this.recipientSearchInput = null;
        this.knowledgeContentInput = null;
        this.knowledgeKeywordsInput = null;
        this.productNameInput = null;

        if (this.productNameEditorOpen && this.state.SelectedProduct is not null)
        {
            WorldCommerceProductNameLayout editor = WorldCommercePageLayout.ProductNameEditor(FromXna(surface));
            this.productNameInput = new WorldCommerceTextInput(
                this.translation.Get("world-commerce.name.input").ToString(),
                ToXna(editor.Input),
                this.productNameDraft,
                value => this.productNameDraft = value,
                maxLength: Math.Max(
                    ProductNameRules.MaxLength,
                    this.module.GetProductDisplayName(this.state.SelectedProduct).Length));
            if (!this.productNameInput.IsFocused)
                this.BlurInputs();
            this.productNameInput.Focus();
        }
        else if (this.state.Page == WorldCommercePage.Browse)
        {
            Rectangle search = ToXna(WorldCommercePageLayout.ProductSearchInput(this.layout.Content));
            this.productSearchInput = new WorldCommerceTextInput(
                this.translation.Get("world-commerce.search.products").ToString(),
                search,
                this.productSearch,
                value => this.productSearch = value,
                maxLength: 100,
                onChanged: value =>
                {
                    this.productSearch = value;
                    this.productScroll = 0;
                    this.state.EnsureProductSelectionVisible(this.GetFilteredProducts());
                });
        }
        else if (this.state.Page == WorldCommercePage.Confirm)
        {
            Rectangle note = this.NoteInputRect(surface);
            this.noteInput = new WorldCommerceTextInput(
                this.translation.Get("world-commerce.confirm.note").ToString(),
                note,
                this.state.PlayerNote,
                value => this.state.SetPlayerNote(value),
                maxLength: 240);
        }
        else if (this.state.Page == WorldCommercePage.ChooseRecipient)
        {
            Rectangle search = ToXna(WorldCommercePageLayout.RecipientSearchInput(FromXna(surface)));
            this.recipientSearchInput = new WorldCommerceTextInput(
                this.translation.Get("world-commerce.search.recipients").ToString(),
                search,
                this.recipientSearch,
                value => this.recipientSearch = value,
                maxLength: 100,
                onChanged: value =>
                {
                    this.recipientSearch = value;
                    this.recipientScroll = 0;
                });
        }
        else if (this.state.Page == WorldCommercePage.Knowledge && this.module.IsKnowledgeAvailable)
        {
            this.LoadKnowledgeDraft();
            (Rectangle content, Rectangle keywords, _) = this.KnowledgeFieldRects(surface);
            this.knowledgeContentInput = new WorldCommerceMultilineTextInput(
                this.translation.Get("world-commerce.knowledge.content").ToString(),
                content,
                this.knowledgeContent,
                value => this.knowledgeContent = value,
                maxLength: Math.Max(WorldKnowledgeBridgeEntry.DefaultMaxChars, this.knowledgeContent.Length));
            this.knowledgeKeywordsInput = new WorldCommerceMultilineTextInput(
                this.translation.Get("world-commerce.knowledge.keywords").ToString(),
                keywords,
                this.knowledgeKeywords,
                value => this.knowledgeKeywords = value,
                maxLength: WorldKnowledgeBridgeEntry.DefaultMaxChars * 2);
        }

        this.inputKey = key;
    }

    private bool TryFocusInput(int x, int y)
    {
        if (this.noteInput?.Contains(x, y) == true)
        {
            if (!this.noteInput.IsFocused)
                this.BlurInputs();
            this.noteInput.Focus();
            return true;
        }
        if (this.productSearchInput?.Contains(x, y) == true)
        {
            if (!this.productSearchInput.IsFocused)
                this.BlurInputs();
            this.productSearchInput.Focus();
            return true;
        }
        if (this.recipientSearchInput?.Contains(x, y) == true)
        {
            if (!this.recipientSearchInput.IsFocused)
                this.BlurInputs();
            this.recipientSearchInput.Focus();
            return true;
        }
        if (this.knowledgeContentInput?.Contains(x, y) == true)
        {
            if (!this.knowledgeContentInput.IsFocused)
                this.BlurInputs();
            this.knowledgeContentInput.Focus(x, y);
            return true;
        }
        if (this.knowledgeKeywordsInput?.Contains(x, y) == true)
        {
            if (!this.knowledgeKeywordsInput.IsFocused)
                this.BlurInputs();
            this.knowledgeKeywordsInput.Focus(x, y);
            return true;
        }
        if (this.productNameInput?.Contains(x, y) == true)
        {
            if (!this.productNameInput.IsFocused)
                this.BlurInputs();
            this.productNameInput.Focus();
            return true;
        }

        return false;
    }

    private void BlurInputs()
    {
        this.noteInput?.Blur();
        this.productSearchInput?.Blur();
        this.recipientSearchInput?.Blur();
        this.knowledgeContentInput?.Blur();
        this.knowledgeKeywordsInput?.Blur();
        this.productNameInput?.Blur();
    }

    private void InvalidateInputs()
    {
        this.inputKey = "";
    }

    private void Close()
    {
        this.BlurInputs();
        Game1.playSound("bigDeSelect");
        this.exitThisMenu();
    }

}
