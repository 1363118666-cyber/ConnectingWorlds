using System;
using System.Collections.Generic;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;


namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>World TV menu layout calculations.</summary>
internal sealed partial class WorldTvMenu
{
    private int GetFrameBorder()
    {
        int shortestSide = Math.Min(Panel.Width, Panel.Height);
        return Math.Clamp(shortestSide / 14, 18, 44);
    }


    private void RebuildLayout()
    {
        int viewW = Game1.uiViewport.Width;
        int viewH = Game1.uiViewport.Height;
        xPositionOnScreen = 0;
        yPositionOnScreen = 0;
        width = viewW;
        height = viewH;
        int panelW = Math.Max(320, Math.Min(viewW - 48, 1120));
        int panelH = Math.Max(260, Math.Min(viewH - 40, 700));
        Panel = new Rectangle((viewW - panelW) / 2, (viewH - panelH) / 2, panelW, panelH);
        int frameBorder = GetFrameBorder();
        int safeInset = frameBorder + 12;
        int footerTop = Panel.Bottom - Math.Max(64, frameBorder + 52);
        bool showHero = CurrentPage == Page.Today && StudioArt != null && Panel.Height >= 620;
        int navigationY = Panel.Y + 122;
        if (showHero)
        {
            int contentWidth = Math.Max(1, Panel.Width - safeInset * 2);
            int stageTop = Panel.Y + safeInset;
            HeroHeader = Rectangle.Empty;
            if (HeaderArt != null)
            {
                TvNewsRect fittedHeader = TvNewsArtLayout.FitHeader(Panel.X + safeInset, stageTop, contentWidth, HeaderArt.Width, HeaderArt.Height);
                HeroHeader = new Rectangle(fittedHeader.X, fittedHeader.Y, fittedHeader.Width, fittedHeader.Height);
                stageTop = TvNewsArtLayout.GetHeroTopAfterHeader(fittedHeader, 8);
            }
            int preferredHeroHeight = Math.Clamp(contentWidth * 23 / 100, 150, 230);
            int availableHeroHeight = footerTop - 12 - 50 - stageTop;
            int maxHeroHeight = Math.Max(120, Math.Min(preferredHeroHeight, availableHeroHeight));
            TvHeroRect fitted = TvHeroLayout.Fit(Panel.X + safeInset, stageTop, contentWidth, StudioArt?.Width ?? 2, StudioArt?.Height ?? 1, maxHeroHeight);
            HeroArt = new Rectangle(fitted.X, fitted.Y, fitted.Width, fitted.Height);
            int contentY = HeroArt.Bottom + 50;
            Content = new Rectangle(Panel.X + safeInset, contentY, contentWidth, Math.Max(1, footerTop - 12 - contentY));
            BodyPadding = 18;
            navigationY = HeroArt.Bottom + 6;
        }
        else
        {
            int contentInset = Math.Max(48, safeInset);
            HeroArt = Rectangle.Empty;
            HeroHeader = Rectangle.Empty;
            Content = new Rectangle(Panel.X + contentInset, Panel.Y + 196, Math.Max(1, Panel.Width - contentInset * 2), Math.Max(1, footerTop - 12 - (Panel.Y + 196)));
            BodyPadding = 4;
        }
        BodyTextWidth = Math.Max(80, Content.Width - BodyPadding * 2 - 40);
        CloseButton = new Rectangle(Panel.Right - safeInset - 120, footerTop, 120, 44);
        SettingsButton = new Rectangle(Panel.X + safeInset, footerTop, 140, 44);
        PreviousEpisodeButton = new Rectangle(Panel.Right - safeInset - 268, navigationY, 128, 36);
        NextEpisodeButton = new Rectangle(Panel.Right - safeInset - 128, navigationY, 128, 36);
        int scrollX = Content.Right - 40;
        ScrollUpButton = new Rectangle(scrollX, Content.Y, 40, 32);
        ScrollDownButton = new Rectangle(scrollX, Content.Bottom - 32, 40, 32);
        ScrollTrack = new Rectangle(scrollX + 12, ScrollUpButton.Bottom + 6, 16, Math.Max(1, ScrollDownButton.Top - ScrollUpButton.Bottom - 12));
        BackButton = new Rectangle(Panel.X + safeInset, footerTop, 120, 44);
        SaveButton = new Rectangle(Panel.X + safeInset + 132, footerTop, 120, 44);
        int labelWidth = Math.Min(240, Math.Max(120, Content.Width / 3));
        int rowHeight = 48;
        int gap = 8;
        int y = Content.Y;
        NameField = new Rectangle(Content.X, y, Content.Width, rowHeight);
        y += rowHeight + gap;
        TopicsField = new Rectangle(Content.X, y, Content.Width, rowHeight);
        y += rowHeight + gap;
        ToneField = new Rectangle(Content.X, y, Content.Width, rowHeight);
        y += rowHeight + gap;
        int halfWidth = Math.Max(120, (Content.Width - gap) / 2);
        DailyChanceField = new Rectangle(Content.X, y, halfWidth, rowHeight);
        EnabledRow = new Rectangle(Content.X + halfWidth + gap, y, halfWidth, rowHeight);
        EnabledToggle = new Rectangle(EnabledRow.X + Math.Max(120, labelWidth), EnabledRow.Y, 120, rowHeight);
        y += rowHeight + gap;
        int thirdWidth = Math.Max(100, (Content.Width - gap * 2) / 3);
        LowWeightField = new Rectangle(Content.X, y, thirdWidth, rowHeight);
        MediumWeightField = new Rectangle(Content.X + thirdWidth + gap, y, thirdWidth, rowHeight);
        HighWeightField = new Rectangle(Content.X + (thirdWidth + gap) * 2, y, thirdWidth, rowHeight);
        y += rowHeight + gap;
        CadenceRow = Rectangle.Empty;
        DayRow = Rectangle.Empty;
        IntervalRow = Rectangle.Empty;
        CadencePrev = Rectangle.Empty;
        CadenceNext = Rectangle.Empty;
        DayPrev = Rectangle.Empty;
        DayNext = Rectangle.Empty;
        IntervalMinus = Rectangle.Empty;
        IntervalPlus = Rectangle.Empty;
    }

}
