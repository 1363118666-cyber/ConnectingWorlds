using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

internal sealed partial class WorldMapMenu
{
    private void DrawDialogs(SpriteBatch b)
    {
        if (this.mode == WorldMapMode.Map) return;
        b.Draw(Game1.staminaRect,
            new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height),
            Color.Black * 0.34f);

        if (this.mode == WorldMapMode.NameDialog)
            this.DrawNameDialog(b);
        else if (this.mode == WorldMapMode.RecolorDialog)
            this.DrawRecolorDialog(b);
        else if (this.mode == WorldMapMode.ConfirmDelete)
            this.DrawDeleteDialog(b);
        else if (this.mode == WorldMapMode.KnowledgeDialog)
            this.DrawKnowledgeDialog(b);
    }

    private void DrawNameDialog(SpriteBatch b)
    {
        WorldMapRect panel = this.NameDialogPanel();
        Rectangle rect = ToXna(panel);
        IClickableMenu.drawTextureBox(b, rect.X, rect.Y, rect.Width, rect.Height, Color.White);
        this.DrawText(b,
            this.T(this.nameDialogCreates ? "world-map.place.create-heading" : "world-map.place.rename-heading"),
            new Vector2(rect.X + 24, rect.Y + 14), Ink, 0.95f);

        if (this.nameDialogCreates)
        {
            this.DrawText(b, this.T("world-map.palette.heading"),
                new Vector2(rect.X + 24, rect.Y + 110), MutedInk, 0.68f);
            this.DrawDialogPalette(b, this.NameDialogPaletteRect(), this.colorDraft);
        }
        else
        {
            this.DrawWrappedText(b, this.T("world-map.place.name"),
                new Rectangle(rect.X + 24, rect.Y + 122, rect.Width - 48, 100), MutedInk, 0.76f, 3);
        }

        this.DrawButton(b, this.DialogPrimaryButton(panel),
            this.T(this.nameDialogCreates ? "world-map.place.create" : "world-map.place.save"), true);
        this.DrawButton(b, this.DialogCancelButton(panel), this.T("world-map.place.cancel"), true);
    }

    private void DrawRecolorDialog(SpriteBatch b)
    {
        WorldMapRect panel = this.RecolorDialogPanel();
        Rectangle rect = ToXna(panel);
        IClickableMenu.drawTextureBox(b, rect.X, rect.Y, rect.Width, rect.Height, Color.White);
        this.DrawText(b, this.T("world-map.place.recolor-heading"),
            new Vector2(rect.X + 24, rect.Y + 14), Ink, 0.95f);
        this.DrawDialogPalette(b, this.RecolorPaletteRect(), this.colorDraft);
        this.DrawButton(b, this.DialogPrimaryButton(panel), this.T("world-map.place.save"), true);
        this.DrawButton(b, this.DialogCancelButton(panel), this.T("world-map.place.cancel"), true);
    }

    private void DrawDeleteDialog(SpriteBatch b)
    {
        WorldMapRect panel = this.ConfirmDialogPanel();
        Rectangle rect = ToXna(panel);
        IClickableMenu.drawTextureBox(b, rect.X, rect.Y, rect.Width, rect.Height, Color.White);
        this.DrawText(b, this.SelectedPlace?.DisplayName ?? "", new Vector2(rect.X + 24, rect.Y + 16), Ink, 0.95f);
        this.DrawWrappedText(b, this.T("world-map.place.delete-confirm"),
            new Rectangle(rect.X + 24, rect.Y + 60, rect.Width - 48, 86),
            MutedInk, 0.78f, 4);
        this.DrawButton(b, this.DialogPrimaryButton(panel), this.T("world-map.place.delete"), true);
        this.DrawButton(b, this.DialogCancelButton(panel), this.T("world-map.place.cancel"), true);
    }

    private void DrawKnowledgeDialog(SpriteBatch b)
    {
        WorldMapRect panel = this.KnowledgeDialogPanel();
        Rectangle rect = ToXna(panel);
        IClickableMenu.drawTextureBox(b, rect.X, rect.Y, rect.Width, rect.Height, Color.White);
        string heading = this.knowledgeIsNew
            ? this.T("world-map.knowledge.create")
            : this.T("world-map.knowledge.edit");
        this.DrawText(b, heading, new Vector2(rect.X + 20, rect.Y + 14), Ink, 0.95f);
        if (this.knowledgeIsNew && !string.IsNullOrWhiteSpace(this.SelectedPlace?.KnowledgeId))
        {
            this.DrawFitText(b, this.T("world-map.knowledge.missing"),
                new Rectangle(rect.X + 20, rect.Y + 34, rect.Width - 40, 16),
                new Color(148, 68, 47), 0.62f);
        }

        this.DrawToggle(b, this.KnowledgeAnyRect(), this.T("world-map.knowledge.match-any"),
            this.knowledgeMatchMode == Shared.WorldKnowledge.WorldKnowledgeBridgeMatchMode.Any);
        this.DrawToggle(b, this.KnowledgeAllRect(), this.T("world-map.knowledge.match-all"),
            this.knowledgeMatchMode == Shared.WorldKnowledge.WorldKnowledgeBridgeMatchMode.All);
        this.DrawToggle(b, this.KnowledgeEnabledRect(), this.T("world-map.knowledge.enabled"),
            this.knowledgeEnabled);

        if (this.HasKnowledgeLink)
            this.DrawButton(b, this.KnowledgeUnlinkButton(), this.T("world-map.knowledge.unlink"), true);
        this.DrawButton(b, this.DialogPrimaryButton(panel), this.T("world-map.knowledge.save"), true);
        this.DrawButton(b, this.DialogCancelButton(panel), this.T("world-map.knowledge.cancel"), true);
    }

    private void DrawDialogPalette(SpriteBatch b, WorldMapRect area, string selectedColor)
    {
        var swatches = this.PaletteSwatches(area);
        for (int index = 0; index < swatches.Count; index++)
        {
            WorldMapPaletteColor color = WorldMapPalette.All[index];
            bool available = this.IsColorAvailable(color.Id);
            b.Draw(Game1.staminaRect, swatches[index], new Color(color.Red, color.Green, color.Blue));
            if (!available)
                b.Draw(Game1.staminaRect, swatches[index], new Color(255, 250, 235, 180));
            if (string.Equals(color.Id, selectedColor, StringComparison.Ordinal))
                this.DrawOutline(b, swatches[index], new Color(36, 26, 18), 3);
            else
                this.DrawOutline(b, swatches[index], new Color(102, 78, 51), 1);
        }
    }

    private bool IsColorAvailable(string colorId)
    {
        WorldMapPlace? selected = this.SelectedPlace;
        return !this.module.Map.Places.Any(place =>
            !ReferenceEquals(place, selected)
            && string.Equals(place.ColorId, colorId, StringComparison.Ordinal));
    }
}