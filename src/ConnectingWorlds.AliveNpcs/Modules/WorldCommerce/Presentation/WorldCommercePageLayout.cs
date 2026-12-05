using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public readonly record struct WorldCommerceKnowledgeLayout(
    WorldCommerceRect Content,
    WorldCommerceRect Keywords,
    WorldCommerceRect Toggles,
    WorldCommerceRect MatchAny,
    WorldCommerceRect MatchAll,
    WorldCommerceRect Enabled);

public readonly record struct WorldCommerceProductNameLayout(
    WorldCommerceRect Panel,
    WorldCommerceRect Input,
    WorldCommerceRect Save,
    WorldCommerceRect Cancel,
    WorldCommerceRect Reset);

/// <summary>Pure geometry shared by the menu and small-window regression tests.</summary>
public static class WorldCommercePageLayout
{
    public const int MultilineLabelHeight = 20;

    public static WorldCommerceRect BodySurface(WorldCommerceLayout layout)
    {
        int right = layout.Detail.Width > 0 ? layout.Detail.Right : layout.Content.Right;
        int bottom = layout.OrdersButton.Top - 6;
        return new WorldCommerceRect(
            layout.Content.X,
            layout.Content.Y,
            Math.Max(1, right - layout.Content.X),
            Math.Max(1, bottom - layout.Content.Y));
    }

    public static WorldCommerceRect PrimaryButton(WorldCommerceRect surface)
    {
        int width = Math.Clamp(surface.Width / 4, 108, 190);
        int height = Math.Clamp(surface.Height / 5, 34, 44);
        return new WorldCommerceRect(
            surface.Right - width - 14,
            surface.Bottom - height - 14,
            width,
            height);
    }

    public static WorldCommerceRect SecondaryButton(WorldCommerceRect surface)
    {
        WorldCommerceRect primary = PrimaryButton(surface);
        int width = Math.Clamp(primary.Width, 100, 180);
        return new WorldCommerceRect(
            primary.X,
            primary.Y - primary.Height - 8,
            width,
            primary.Height);
    }

    public static WorldCommerceRect ProductSearchInput(WorldCommerceRect content)
    {
        return new WorldCommerceRect(
            content.X + 8,
            content.Y + 8,
            Math.Max(1, content.Width - 16),
            52);
    }

    public static WorldCommerceRect ProductGridArea(WorldCommerceRect content)
    {
        WorldCommerceRect search = ProductSearchInput(content);
        int top = search.Bottom + 6;
        return new WorldCommerceRect(
            content.X + 8,
            top,
            Math.Max(1, content.Width - 16),
            Math.Max(1, content.Bottom - top - 8));
    }

    public static WorldCommerceRect RecipientSearchInput(WorldCommerceRect surface)
    {
        return new WorldCommerceRect(
            surface.X + 12,
            surface.Y + 48,
            Math.Max(1, surface.Width - 24),
            52);
    }

    public static WorldCommerceRect RecipientListArea(WorldCommerceRect surface)
    {
        WorldCommerceRect search = RecipientSearchInput(surface);
        int top = search.Bottom + 6;
        return new WorldCommerceRect(
            surface.X + 12,
            top,
            Math.Max(1, surface.Width - 24),
            Math.Max(1, surface.Bottom - top - 8));
    }

    public static WorldCommerceRect ButtonLabel(WorldCommerceRect button, bool hasIcon)
    {
        int height = 22;
        int left = button.X + (hasIcon ? 42 : 10);
        return new WorldCommerceRect(
            left,
            button.Y + Math.Max(0, (button.Height - height) / 2),
            Math.Max(1, button.Right - left - 10),
            height);
    }

    /// <summary>
    /// Returns the actual bordered text box inside a multiline editor allocation.
    /// Keep this in the pure layout layer so tests catch callers allocating less
    /// height than the editor really draws.
    /// </summary>
    public static WorldCommerceRect MultilineInputBox(WorldCommerceRect bounds)
    {
        int height = Math.Max(24, bounds.Height - MultilineLabelHeight);
        return new WorldCommerceRect(
            bounds.X,
            bounds.Y + MultilineLabelHeight,
            Math.Max(1, bounds.Width),
            height);
    }

    public static WorldCommerceRect NoteInput(WorldCommerceRect surface)
    {
        WorldCommerceRect primary = PrimaryButton(surface);
        int width = Math.Max(80, primary.X - surface.X - 36);
        int height = 54;
        return new WorldCommerceRect(
            surface.X + 18,
            Math.Max(surface.Y + 120, surface.Bottom - height - 14),
            width,
            height);
    }

    public static WorldCommerceRect ProductNameButton(WorldCommerceRect surface)
    {
        int width = Math.Clamp(surface.Width / 4, 100, 180);
        return new WorldCommerceRect(
            surface.Right - width - 16,
            surface.Y + 4,
            width,
            24);
    }

    public static WorldCommerceProductNameLayout ProductNameEditor(WorldCommerceRect surface)
    {
        int width = Math.Clamp(surface.Width - 24, 240, 520);
        int height = Math.Clamp(surface.Height - 24, 168, 190);
        int x = surface.X + Math.Max(0, (surface.Width - width) / 2);
        int y = surface.Y + Math.Max(0, (surface.Height - height) / 2);
        var panel = new WorldCommerceRect(x, y, Math.Max(1, width), Math.Max(1, height));
        var input = new WorldCommerceRect(panel.X + 16, panel.Y + 44, Math.Max(1, panel.Width - 32), 52);
        int gap = 8;
        int buttonY = panel.Bottom - 44;
        int buttonWidth = Math.Max(52, (panel.Width - 32 - gap * 2) / 3);
        int buttonHeight = 32;
        var save = new WorldCommerceRect(panel.X + 16, buttonY, buttonWidth, buttonHeight);
        var cancel = new WorldCommerceRect(save.Right + gap, buttonY, buttonWidth, buttonHeight);
        var reset = new WorldCommerceRect(cancel.Right + gap, buttonY, buttonWidth, buttonHeight);
        return new WorldCommerceProductNameLayout(panel, input, save, cancel, reset);
    }

    public static WorldCommerceKnowledgeLayout KnowledgeFields(WorldCommerceRect surface)
    {
        int left = surface.X + 16;
        int width = Math.Max(60, surface.Width - 32);
        int top = surface.Y + 30;
        WorldCommerceRect primary = PrimaryButton(surface);
        int available = Math.Max(96, primary.Y - 4 - top);
        const int fieldGap = 4;
        const int togglesHeight = 26;
        int keywordsHeight = Math.Clamp(available / 4, 44, 96);
        int contentHeight = Math.Clamp(
            available - keywordsHeight - togglesHeight - fieldGap * 2,
            56,
            240);
        if (contentHeight + keywordsHeight + togglesHeight + fieldGap * 2 > available)
        {
            keywordsHeight = Math.Max(
                36,
                available - contentHeight - togglesHeight - fieldGap * 2);
        }

        var content = new WorldCommerceRect(left, top, width, contentHeight);
        var keywords = new WorldCommerceRect(left, content.Bottom + fieldGap, width, keywordsHeight);
        var toggles = new WorldCommerceRect(left, keywords.Bottom + fieldGap, width, togglesHeight);
        int third = Math.Max(1, toggles.Width / 3);
        var matchAny = new WorldCommerceRect(toggles.X, toggles.Y, Math.Max(1, third - 4), toggles.Height);
        var matchAll = new WorldCommerceRect(toggles.X + third + 2, toggles.Y, Math.Max(1, third - 4), toggles.Height);
        int enabledX = toggles.X + third * 2 + 4;
        var enabled = new WorldCommerceRect(
            enabledX,
            toggles.Y,
            Math.Max(1, toggles.Right - enabledX),
            toggles.Height);
        return new WorldCommerceKnowledgeLayout(content, keywords, toggles, matchAny, matchAll, enabled);
    }
}
