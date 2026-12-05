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

/// <summary>World TV menu input, navigation, and page actions.</summary>
internal sealed partial class WorldTvMenu
{
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (CloseButton.Contains(x, y))
        {
            Close();
        }
        else
        {
            if (CurrentPage == Page.Today && Typewriter.IsActive && Content.Contains(x, y) && TryRevealTypewriter())
            {
                return;
            }
            if (CurrentPage == Page.Today)
            {
                if (PreviousEpisodeButton.Contains(x, y))
                {
                    NavigateOlder();
                }
                else if (NextEpisodeButton.Contains(x, y))
                {
                    NavigateNewer();
                }
                else if (CanShowScrollControls() && ScrollUpButton.Contains(x, y))
                {
                    ScrollBy(-3);
                }
                else if (CanShowScrollControls() && ScrollDownButton.Contains(x, y))
                {
                    ScrollBy(3);
                }
                else if (SettingsButton.Contains(x, y))
                {
                    CommitInputs();
                    CurrentPage = Page.Settings;
                    RebuildLayout();
                    RebuildInputs();
                    ClickSound();
                }
                else
                {
                    base.receiveLeftClick(x, y, playSound);
                }
                return;
            }
            if (BackButton.Contains(x, y))
            {
                BackToToday();
                return;
            }
            if (SaveButton.Contains(x, y))
            {
                CommitInputs();
                Tv.Save();
                ClickSound();
                return;
            }
            if (EnabledToggle.Contains(x, y))
            {
                CommitInputs();
                Tv.Program.Enabled = !Tv.Program.Enabled;
                Tv.Save();
                ClickSound();
                return;
            }
            foreach (TvTextInput input in Inputs)
            {
                if (input.Contains(x, y))
                {
                    FocusInput(input);
                    return;
                }
            }
            CommitInputs();
            base.receiveLeftClick(x, y, playSound);
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape)
        {
            if (Inputs.Any((TvTextInput input) => input.IsFocused))
            {
                CommitInputs();
            }
            else if (CurrentPage == Page.Settings)
            {
                BackToToday();
            }
            else
            {
                Close();
            }
        }
        else
        {
            if (CurrentPage == Page.Today && (key == Keys.Space || key == Keys.Enter) && TryRevealTypewriter())
            {
                return;
            }
            if (CurrentPage == Page.Today)
            {
                switch (key)
                {
                case Keys.Left:
                    NavigateOlder();
                    break;
                case Keys.Right:
                    NavigateNewer();
                    break;
                case Keys.Up:
                    ScrollBy(-1);
                    break;
                case Keys.Down:
                    ScrollBy(1);
                    break;
                case Keys.PageUp:
                    ScrollBy(-5);
                    break;
                case Keys.PageDown:
                    ScrollBy(5);
                    break;
                }
            }
            base.receiveKeyPress(key);
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        if (CurrentPage == Page.Today)
        {
            ScrollBy(TvScrollMath.GetWheelLineDelta(direction));
        }
        base.receiveScrollWheelAction(direction);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        CommitInputs();
        RebuildLayout();
        RebuildInputs();
        RefreshLines(GetDisplayedEpisode());
    }


    private void FocusInput(TvTextInput target)
    {
        foreach (TvTextInput input in Inputs)
        {
            if (input != target)
            {
                input.Blur();
            }
        }
        target.Focus();
    }

    private void CommitInputs()
    {
        foreach (TvTextInput input in Inputs)
        {
            input.Blur();
        }
    }

    private void Close()
    {
        CommitInputs();
        Tv.Save();
        ClickSound();
        exitThisMenu();
    }

    private void BackToToday()
    {
        CommitInputs();
        Tv.Save();
        CurrentPage = Page.Today;
        RebuildLayout();
        RebuildInputs();
        TvEpisode? episode = Tv.GetDisplayEpisode();
        DisplayedEpisodeId = episode?.Id;
        PrepareEpisodePresentation(episode);
        RefreshLines(episode);
        Tv.EnsureTodayEpisode(AliveNpcs);
        ClickSound();
    }


    private void NavigateOlder()
    {
        TvEpisode? episode = GetDisplayedEpisode();
        if (episode != null)
        {
            TvEpisode? older = TvEpisodeNavigation.FindOlder(Tv.GetEpisodesNewestFirst(), episode.Id);
            if (older != null)
            {
                SelectEpisode(older);
            }
        }
    }

    private void NavigateNewer()
    {
        TvEpisode? episode = GetDisplayedEpisode();
        if (episode != null)
        {
            TvEpisode? newer = TvEpisodeNavigation.FindNewer(Tv.GetEpisodesNewestFirst(), episode.Id);
            if (newer != null)
            {
                SelectEpisode(newer);
            }
        }
    }

    private void SelectEpisode(TvEpisode episode)
    {
        DisplayedEpisodeId = episode.Id;
        ScrollOffset = 0;
        RenderedEpisodeId = null;
        PrepareEpisodePresentation(episode);
        RefreshLines(episode);
        ClickSound();
    }

    private bool CanShowScrollControls()
    {
        return Content.Height >= 112;
    }


    private void ScrollBy(int lines)
    {
        int visibleLines = GetVisibleLineCount();
        int maxScroll = Math.Max(0, Lines.Count - visibleLines);
        ScrollOffset = Math.Clamp(ScrollOffset + lines, 0, maxScroll);
    }


    private void CycleCadence(int direction)
    {
        CommitInputs();
        int index = Array.IndexOf(Cadences, Tv.Program.Cadence);
        index = (index + direction + Cadences.Length) % Cadences.Length;
        Tv.Program.Cadence = Cadences[index];
        Tv.Save();
        RebuildLayout();
        RebuildInputs();
        ClickSound();
    }

    private void CycleDay(int direction)
    {
        CommitInputs();
        int index = Array.IndexOf(Weekdays, Tv.Program.DayOfWeek);
        index = (index + direction + Weekdays.Length) % Weekdays.Length;
        Tv.Program.DayOfWeek = Weekdays[index];
        Tv.Save();
        ClickSound();
    }

    private void AdjustInterval(int delta)
    {
        CommitInputs();
        Tv.Program.IntervalDays = Math.Clamp(Tv.Program.IntervalDays + delta, 1, 60);
        Tv.Save();
        ClickSound();
    }

    private void ClickSound()
    {
        Game1.playSound("smallSelect");
    }

}
