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

/// <summary>World TV menu drawing: panel, hero art, reading surface, settings, buttons, and scrollbar.</summary>
internal sealed partial class WorldTvMenu
{
    private void DrawTodayPage(SpriteBatch b)
    {
        bool showHero = HasHeroArt();
        if (!showHero)
        {
            DrawSmallText(b, GetBroadcastName(), new Vector2(Panel.X + 48, Panel.Y + 88), new Color(46, 83, 92), 1.05f);
        }
        DrawHeroArt(b);
        DrawReadingSurface(b);
        int textX = Content.X + BodyPadding;
        int baseTextY = Content.Y + BodyPadding;
        Color bodyTextColor = new Color(48, 66, 74);
        EconomicTextOffset = 0;
        if (!Tv.Program.Enabled)
        {
            DrawSmallText(b, Translation.Get("world-tv.program-disabled").ToString(), new Vector2(textX, baseTextY), bodyTextColor);
            DrawButton(b, SettingsButton, Translation.Get("world-tv.settings").ToString());
            return;
        }
        TvEpisode? todayEpisode = Tv.GetTodayEpisode();
        if (Tv.TodayPlan.AirsToday && todayEpisode == null)
        {
            DrawSmallText(b, Translation.Get("world-tv.loading").ToString(), new Vector2(textX, baseTextY), bodyTextColor);
            DrawButton(b, SettingsButton, Translation.Get("world-tv.settings").ToString());
            return;
        }
        TvEpisode? episode = GetDisplayedEpisode();
        if (episode == null)
        {
            EnsureEpisodePresentation(null);
            RefreshLines(null);
            DrawSmallText(b, Translation.Get("world-tv.no-episode").ToString(), new Vector2(textX, baseTextY), bodyTextColor);
            DrawButton(b, SettingsButton, Translation.Get("world-tv.settings").ToString());
            return;
        }
        EnsureEpisodePresentation(episode);
        AdvanceTypewriter(episode);
        RefreshLines(episode);
        string? effectText = BuildEconomicImpactText(episode);
        if (effectText != null)
        {
            DrawSmallText(b, effectText, new Vector2(textX, baseTextY), new Color(184, 83, 55), 0.95f);
            EconomicTextOffset = 26;
        }
        int textY = baseTextY + EconomicTextOffset;
        string date = BuildDateLine(episode.Year, episode.Season, episode.Day);
        string meta = Translation.Get("world-tv.episode-meta", new
        {
            location = episode.LocationName,
            date = date
        }).ToString();
        if (episode.Source == "Fallback")
        {
            meta = meta + " · " + Translation.Get("world-tv.fallback-note").ToString();
        }
        int metaY = (showHero ? (HeroArt.Bottom + 10) : (Panel.Y + 136));
        DrawSmallText(b, meta, new Vector2(Panel.X + Math.Max(48, GetFrameBorder() + 12), metaY), new Color(80, 98, 100));
        IReadOnlyList<TvEpisode> episodes = Tv.GetEpisodesNewestFirst();
        TvEpisode? older = TvEpisodeNavigation.FindOlder(episodes, episode.Id);
        TvEpisode? newer = TvEpisodeNavigation.FindNewer(episodes, episode.Id);
        if (older != null)
        {
            DrawButton(b, PreviousEpisodeButton, Translation.Get("world-tv.previous").ToString());
        }
        if (newer != null)
        {
            DrawButton(b, NextEpisodeButton, Translation.Get("world-tv.next").ToString());
        }
        int lineHeight = GetBodyLineHeight();
        int visibleLines = GetVisibleLineCount();
        int maxScroll = Math.Max(0, Lines.Count - visibleLines);
        ScrollOffset = Math.Clamp(ScrollOffset, 0, maxScroll);
        int y = textY;
        for (int i = ScrollOffset; i < Lines.Count && i < ScrollOffset + visibleLines; i++)
        {
            DrawSmallText(b, Lines[i], new Vector2(textX, y), bodyTextColor);
            y += lineHeight;
        }
        if (maxScroll > 0 && CanShowScrollControls())
        {
            DrawScrollBar(b, visibleLines, maxScroll);
            DrawButton(b, ScrollUpButton, Translation.Get("world-tv.scroll-up").ToString());
            DrawButton(b, ScrollDownButton, Translation.Get("world-tv.scroll-down").ToString());
        }
        DrawButton(b, SettingsButton, Translation.Get("world-tv.settings").ToString());
    }

    private bool HasHeroArt()
    {
        if (StudioArt != null)
        {
            return !HeroArt.IsEmpty;
        }
        return false;
    }

    private void DrawHeroArt(SpriteBatch b)
    {
        if (HasHeroArt())
        {
            Rectangle source = GetStudioSourceRect();
            b.Draw(Game1.staminaRect, HeroArt, new Color(255, 249, 230));
            b.Draw(StudioArt, HeroArt, source, Color.White);
            if (HeaderArt != null && !HeroHeader.IsEmpty)
            {
                b.Draw(HeaderArt, HeroHeader, Color.White);
                TvNewsRect title = TvNewsArtLayout.GetTitleBounds(new TvNewsRect(HeroHeader.X, HeroHeader.Y, HeroHeader.Width, HeroHeader.Height));
                Rectangle titleBounds = new Rectangle(title.X, title.Y, title.Width, title.Height);
                string heading = GetBroadcastName();
                float scale = FitTextScale(heading, titleBounds.Width, titleBounds.Height, 1f);
                DrawCenteredSmallText(b, heading, titleBounds, new Color(72, 55, 38), scale);
            }
            else
            {
                Rectangle fallback = new Rectangle(HeroArt.X + 16, HeroArt.Y + 12, Math.Max(1, HeroArt.Width - 32), 44);
                b.Draw(Game1.staminaRect, fallback, new Color(255, 249, 230) * 0.9f);
                string heading2 = GetBroadcastName();
                DrawCenteredSmallText(b, heading2, fallback, new Color(55, 80, 86), FitTextScale(heading2, fallback.Width - 16, fallback.Height - 10, 1f));
            }
            Color aqua = new Color(109, 190, 207);
            Color gold = new Color(225, 169, 77);
            b.Draw(Game1.staminaRect, new Rectangle(HeroArt.X, HeroArt.Y, HeroArt.Width, 3), aqua);
            b.Draw(Game1.staminaRect, new Rectangle(HeroArt.X, HeroArt.Bottom - 3, HeroArt.Width, 3), aqua);
            b.Draw(Game1.staminaRect, new Rectangle(HeroArt.X, HeroArt.Y, 3, HeroArt.Height), aqua);
            b.Draw(Game1.staminaRect, new Rectangle(HeroArt.Right - 3, HeroArt.Y, 3, HeroArt.Height), aqua);
            b.Draw(Game1.staminaRect, new Rectangle(HeroArt.X + 3, HeroArt.Y + 3, HeroArt.Width - 6, 1), gold);
        }
    }

    private Rectangle GetStudioSourceRect()
    {
        if (StudioArt == null)
        {
            return Rectangle.Empty;
        }
        return new Rectangle(0, 0, StudioArt.Width, StudioArt.Height);
    }

    private void DrawReadingSurface(SpriteBatch b)
    {
        b.Draw(destinationRectangle: new Rectangle(Content.X + 3, Content.Y + 4, Content.Width, Content.Height), texture: Game1.staminaRect, color: new Color(74, 131, 144) * 0.22f);
        b.Draw(Game1.staminaRect, Content, new Color(255, 252, 241) * 0.95f);
        Color aqua = new Color(112, 193, 208);
        Color gold = new Color(224, 169, 80) * 0.75f;
        b.Draw(Game1.staminaRect, new Rectangle(Content.X, Content.Y, Content.Width, 3), aqua);
        b.Draw(Game1.staminaRect, new Rectangle(Content.X, Content.Bottom - 3, Content.Width, 3), aqua);
        b.Draw(Game1.staminaRect, new Rectangle(Content.X, Content.Y, 3, Content.Height), aqua);
        b.Draw(Game1.staminaRect, new Rectangle(Content.Right - 3, Content.Y, 3, Content.Height), aqua);
        b.Draw(Game1.staminaRect, new Rectangle(Content.X + 3, Content.Y + 3, Content.Width - 6, 1), gold);
        b.Draw(Game1.staminaRect, new Rectangle(Content.X + 3, Content.Bottom - 4, Content.Width - 6, 1), gold);
    }

    private void DrawSettingsPage(SpriteBatch b)
    {
        int left = Panel.X + Math.Max(48, GetFrameBorder() + 12);
        DrawSmallText(b, Translation.Get("world-tv.settings.title").ToString(), new Vector2(left, Panel.Y + 88), new Color(46, 83, 92), 1.1f);
        DrawReadingSurface(b);
        if (Content.Height < 300)
        {
            DrawSmallText(b, Translation.Get("world-tv.settings.too-small").ToString(), new Vector2(Content.X, Content.Y), new Color(46, 83, 92));
            DrawButton(b, BackButton, Translation.Get("world-tv.settings.back").ToString());
            return;
        }
        foreach (TvTextInput input in Inputs)
        {
            input.Draw(b);
        }
        DrawEnabledRow(b);
        DrawButton(b, BackButton, Translation.Get("world-tv.settings.back").ToString());
        DrawButton(b, SaveButton, Translation.Get("world-tv.settings.save").ToString());
    }

    private void DrawChoiceRow(SpriteBatch b, Rectangle row, string label, string value, Rectangle prev, Rectangle next)
    {
        DrawSmallText(b, label, new Vector2(row.X, row.Y + 12), new Color(48, 66, 74));
        DrawButton(b, prev, "<");
        DrawButton(b, next, ">");
        int center = prev.Right + Math.Max(1, next.Left - prev.Right) / 2;
        if (next.Left > prev.Right)
        {
            DrawCenteredSmallText(b, value, new Rectangle(prev.Right + 1, row.Y, Math.Max(1, next.Left - prev.Right - 2), row.Height), new Color(48, 66, 74), 1f);
        }
    }

    private void DrawEnabledRow(SpriteBatch b)
    {
        DrawSmallText(b, Translation.Get("world-tv.settings.enabled").ToString(), new Vector2(EnabledRow.X, EnabledRow.Y + 12), new Color(48, 66, 74));
        string value = (Tv.Program.Enabled ? Translation.Get("world-tv.on").ToString() : Translation.Get("world-tv.off").ToString());
        DrawButton(b, EnabledToggle, value);
    }

    private void DrawButton(SpriteBatch b, Rectangle bounds, string text)
    {
        bool hovered = bounds.Contains(Game1.getMouseX(), Game1.getMouseY());
        Color outer = new Color(61, 133, 148);
        Color fill = (hovered ? new Color(229, 247, 249) : new Color(255, 249, 228));
        Color gold = new Color(226, 169, 77);
        Color highlight = new Color(177, 126, 55);
        b.Draw(Game1.staminaRect, bounds, outer);
        Rectangle inner = new Rectangle(bounds.X + 2, bounds.Y + 2, Math.Max(1, bounds.Width - 4), Math.Max(1, bounds.Height - 4));
        b.Draw(Game1.staminaRect, inner, fill);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, inner.Width, 2), gold);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Bottom - 2, inner.Width, 2), highlight);
        b.Draw(Game1.staminaRect, new Rectangle(inner.X, inner.Y, 2, inner.Height), gold);
        b.Draw(Game1.staminaRect, new Rectangle(inner.Right - 2, inner.Y, 2, inner.Height), highlight);
        float scale = FitTextScale(text, bounds.Width - 16, bounds.Height - 10, 0.95f);
        DrawCenteredSmallText(b, text, bounds, new Color(36, 83, 93), scale);
    }

    private void DrawSmallText(SpriteBatch b, string text, Vector2 position, Color color, float scale = 1f)
    {
        b.DrawString(Game1.smallFont, text, position + new Vector2(1f, 2f), Color.Black * 0.22f, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
        b.DrawString(Game1.smallFont, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }

    private void DrawCenteredSmallText(SpriteBatch b, string text, Rectangle bounds, Color color, float scale)
    {
        Vector2 size = Game1.smallFont.MeasureString(text) * scale;
        Vector2 position = new Vector2((float)bounds.Center.X - size.X / 2f, (float)bounds.Center.Y - size.Y / 2f - 1f);
        DrawSmallText(b, text, position, color, scale);
    }

    private static float FitTextScale(string text, int maxWidth, int maxHeight, float preferredScale)
    {
        Vector2 size = Game1.smallFont.MeasureString(text);
        float horizontal = ((size.X <= 0f) ? preferredScale : ((float)maxWidth / size.X));
        float vertical = ((size.Y <= 0f) ? preferredScale : ((float)maxHeight / size.Y));
        return Math.Max(0.55f, Math.Min(preferredScale, Math.Min(horizontal, vertical)));
    }


    private void DrawPanelFrame(SpriteBatch b)
    {
        if (FrameArt == null)
        {
            IClickableMenu.drawTextureBox(b, Panel.X, Panel.Y, Panel.Width, Panel.Height, Color.White);
            return;
        }
        int border = GetFrameBorder();
        TvNewsRect fittedBackground = TvNewsArtLayout.GetFrameBackgroundBounds(new TvNewsRect(Panel.X, Panel.Y, Panel.Width, Panel.Height));
        Rectangle background = new Rectangle(fittedBackground.X, fittedBackground.Y, fittedBackground.Width, fittedBackground.Height);
        if (BackgroundArt != null)
        {
            DrawTiledBackground(b, BackgroundArt, background);
        }
        else
        {
            b.Draw(Game1.staminaRect, background, new Color(255, 248, 227));
        }
        b.Draw(Game1.staminaRect, background, new Color(255, 253, 244) * 0.08f);
        DrawNineSlice(b, FrameArt, Panel, 128, border);
    }

    private static void DrawTiledBackground(SpriteBatch b, Texture2D texture, Rectangle destination)
    {
        int shortestSide = Math.Min(destination.Width, destination.Height);
        int tileSize = Math.Clamp(shortestSide * 3 / 4, 240, 520);
        tileSize = Math.Min(tileSize, shortestSide);
        if (tileSize <= 0)
        {
            return;
        }
        for (int y = destination.Y; y < destination.Bottom; y += tileSize)
        {
            int height = Math.Min(tileSize, destination.Bottom - y);
            for (int x = destination.X; x < destination.Right; x += tileSize)
            {
                int width = Math.Min(tileSize, destination.Right - x);
                b.Draw(sourceRectangle: new Rectangle(0, 0, Math.Max(1, texture.Width * width / tileSize), Math.Max(1, texture.Height * height / tileSize)), texture: texture, destinationRectangle: new Rectangle(x, y, width, height), color: Color.White);
            }
        }
    }

    private static void DrawNineSlice(SpriteBatch b, Texture2D texture, Rectangle destination, int sourceBorder, int destinationBorder)
    {
        int sourceWidth = texture.Width;
        int sourceHeight = texture.Height;
        int border = Math.Min(sourceBorder, Math.Min(sourceWidth, sourceHeight) / 3);
        int destBorder = Math.Min(destinationBorder, Math.Min(destination.Width, destination.Height) / 2);
        if (border <= 0 || destBorder <= 0)
        {
            return;
        }
        int[] sourceXs = new int[3]
        {
            0,
            border,
            sourceWidth - border
        };
        int[] sourceWidths = new int[3]
        {
            border,
            sourceWidth - border * 2,
            border
        };
        int[] destinationXs = new int[3]
        {
            destination.X,
            destination.X + destBorder,
            destination.Right - destBorder
        };
        int[] destinationWidths = new int[3]
        {
            destBorder,
            destination.Width - destBorder * 2,
            destBorder
        };
        for (int row = 0; row < 3; row++)
        {
            int sourceY = row switch
            {
                1 => border, 
                0 => 0, 
                _ => sourceHeight - border, 
            };
            int sourceHeightPart = ((row == 1) ? (sourceHeight - border * 2) : border);
            int destinationY = row switch
            {
                1 => destination.Y + destBorder, 
                0 => destination.Y, 
                _ => destination.Bottom - destBorder, 
            };
            int destinationHeight = ((row == 1) ? (destination.Height - destBorder * 2) : destBorder);
            for (int column = 0; column < 3; column++)
            {
                Rectangle source = new Rectangle(sourceXs[column], sourceY, sourceWidths[column], sourceHeightPart);
                Rectangle target = new Rectangle(destinationXs[column], destinationY, destinationWidths[column], destinationHeight);
                b.Draw(texture, target, source, Color.White);
            }
        }
    }


    private void DrawScrollBar(SpriteBatch b, int visibleLines, int maxScroll)
    {
        b.Draw(Game1.staminaRect, ScrollTrack, new Color(112, 193, 208) * 0.24f);
        int totalLines = Math.Max(1, Lines.Count);
        int thumbHeight = Math.Max(24, ScrollTrack.Height * visibleLines / totalLines);
        int travel = Math.Max(0, ScrollTrack.Height - thumbHeight);
        int thumbY = ScrollTrack.Y + ((maxScroll != 0) ? (travel * ScrollOffset / maxScroll) : 0);
        b.Draw(destinationRectangle: new Rectangle(ScrollTrack.X, thumbY, ScrollTrack.Width, Math.Min(thumbHeight, ScrollTrack.Height)), texture: Game1.staminaRect, color: new Color(226, 169, 77) * 0.9f);
    }

}
