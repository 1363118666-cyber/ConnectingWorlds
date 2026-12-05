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

/// <summary>World TV app shell. Layout, drawing, input, and page state live in partial files.</summary>
internal sealed partial class WorldTvMenu : IClickableMenu
{
    private enum Page
    {
        Today,
        Settings
    }

    private static readonly string[] Cadences = { "daily", "weekly", "every_n_days" };
    private static readonly string[] Weekdays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
    private const float BodyTextScale = 1f;

    private readonly ITranslationHelper Translation;
    private readonly WorldChannelText Text;
    private readonly TvService Tv;
    private readonly IAliveNpcsApi? AliveNpcs;
    private readonly Texture2D? StudioArt;
    private readonly Texture2D? FrameArt;
    private readonly Texture2D? BackgroundArt;
    private readonly Texture2D? HeaderArt;
    private readonly List<TvTextInput> Inputs = new();
    private readonly List<string> Lines = new();
    private string? RenderedEpisodeId;
    private int RenderedContentWidth = -1;
    private int RenderedBodyLength = -1;
    private string RenderedAudienceNotice = "";
    private string? DisplayedEpisodeId;
    private string? PresentedEpisodeId;
    private TvTypewriter Typewriter = new(40);
    private int BodyTextWidth = 1;
    private int BodyPadding = 4;
    private int EconomicTextOffset;
    private Rectangle HeroArt;
    private Rectangle HeroHeader;

    private Page CurrentPage = Page.Today;
    private Rectangle Panel;
    private Rectangle Content;
    private Rectangle CloseButton;
    private Rectangle SettingsButton;
    private Rectangle PreviousEpisodeButton;
    private Rectangle NextEpisodeButton;
    private Rectangle ScrollUpButton;
    private Rectangle ScrollDownButton;
    private Rectangle ScrollTrack;
    private Rectangle BackButton;
    private Rectangle SaveButton;
    private Rectangle NameField;
    private Rectangle TopicsField;
    private Rectangle ToneField;
    private Rectangle DailyChanceField;
    private Rectangle LowWeightField;
    private Rectangle MediumWeightField;
    private Rectangle HighWeightField;
    private Rectangle CadenceRow;
    private Rectangle DayRow;
    private Rectangle IntervalRow;
    private Rectangle EnabledRow;
    private Rectangle CadencePrev;
    private Rectangle CadenceNext;
    private Rectangle DayPrev;
    private Rectangle DayNext;
    private Rectangle IntervalMinus;
    private Rectangle IntervalPlus;
    private Rectangle EnabledToggle;
    private int ScrollOffset;

    public WorldTvMenu(ITranslationHelper translation, WorldChannelText text, TvService tv, IAliveNpcsApi? aliveNpcs, Texture2D? studioArt, Texture2D? frameArt, Texture2D? backgroundArt, Texture2D? headerArt)
        : base(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height)
    {
        Translation = translation;
        Text = text;
        Tv = tv;
        AliveNpcs = aliveNpcs;
        StudioArt = studioArt;
        FrameArt = frameArt;
        BackgroundArt = backgroundArt;
        HeaderArt = headerArt;
        RebuildLayout();
        RebuildInputs();
        TvEpisode? initialEpisode = Tv.GetDisplayEpisode();
        DisplayedEpisodeId = initialEpisode?.Id;
        PrepareEpisodePresentation(initialEpisode);
        RefreshLines(initialEpisode);
        Tv.EnsureTodayEpisode(AliveNpcs);
    }

    public override void draw(SpriteBatch b)
    {
        int viewW = Game1.uiViewport.Width;
        int viewH = Game1.uiViewport.Height;
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, viewW, viewH), Color.Black * 0.6f);
        DrawPanelFrame(b);
        if (CurrentPage != 0 || !HasHeroArt())
        {
            int left = Panel.X + 48;
            int right = Panel.Right - 48;
            DrawSmallText(b, Translation.Get("world-tv.title").ToString(), new Vector2(left, Panel.Y + 28), new Color(46, 83, 92), 1.15f);
            b.Draw(Game1.staminaRect, new Rectangle(left, Panel.Y + 76, Math.Max(1, right - left), 2), new Color(224, 169, 80) * 0.75f);
        }
        if (CurrentPage == Page.Today)
        {
            DrawTodayPage(b);
        }
        else
        {
            DrawSettingsPage(b);
        }
        DrawButton(b, CloseButton, Translation.Get("world-tv.close").ToString());
        base.draw(b);
        drawMouse(b);
    }

}
