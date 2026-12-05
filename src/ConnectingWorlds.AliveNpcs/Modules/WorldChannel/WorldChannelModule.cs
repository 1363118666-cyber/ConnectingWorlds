using System;
using System.Collections.Concurrent;
using ConnectingWorlds.AliveNpcs.Core.Config;
using ConnectingWorlds.AliveNpcs.Core.Localization;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Integrations.Game;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Owns world-channel composition, lifecycle wiring, and host registrations.</summary>
internal sealed class WorldChannelModule
{
    private const string AliveNpcsId = "Lucas.AliveNpcs";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly IMonitor monitor;
    private readonly ModConfig config;
    private readonly ConcurrentQueue<Action> mainThreadActions = new();

    private IAliveNpcsApi? aliveNpcs;
    private GameLanguageService languages = null!;
    private WorldChannelContentCatalog content = null!;
    private PromptTemplateLoader prompts = null!;
    private WorldChannelText text = null!;
    private WorldFactService facts = null!;
    private PriceEffectService priceEffects = null!;
    private EconomyEffectConfig economy = null!;
    private WorldContextProvider worldContext = null!;
    private TargetedNewsProfileCatalog targetedProfiles = null!;
    private TargetedNewsAudienceCircleCatalog targetedCircles = null!;
    private TargetedNewsAngleInterestCatalog targetedAngleInterests = null!;
    private TvService tv = null!;
    private WorldChannelHud hud = null!;
    private Harmony? harmony;
    private IDisposable? worldTvApp;
    private IDisposable? worldContextBlock;
    private bool initialized;

    public WorldChannelModule(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        ModConfig config)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.monitor = monitor;
        this.config = config;
    }

    public void Initialize()
    {
        if (this.initialized)
            return;

        this.languages = new GameLanguageService(() => this.helper.Translation.Locale);
        this.content = WorldChannelContentLoader.Load(this.helper, this.monitor, this.languages);
        this.prompts = new PromptTemplateLoader(this.helper, this.monitor);
        this.text = WorldChannelTextFactory.Create(this.helper.Translation);
        this.facts = new WorldFactService(this.helper, this.monitor, this.text);
        this.priceEffects = new PriceEffectService(this.helper, this.monitor);
        this.economy = EconomyEffectConfigLoader.Load(this.helper, this.monitor, this.content);
        this.worldContext = new WorldContextProvider(this.facts, this.prompts, this.languages);

        var worldEffects = new WorldEffectRegistry();
        worldEffects.Register(new PriceEffectHandler(this.text));
        worldEffects.Register(new LotteryEffectHandler(this.text));
        WorldEffectBranchCatalog effectBranches = WorldEffectBranchCatalog.Load(this.helper, this.monitor, this.content);
        NpcInterestProfileCatalog npcProfiles = NpcInterestProfileCatalog.Load(this.helper, this.monitor);
        this.targetedProfiles = TargetedNewsDataLoader.LoadProfiles(this.helper, this.monitor);
        this.targetedCircles = TargetedNewsDataLoader.LoadCircles(this.helper, this.monitor);
        this.targetedAngleInterests = TargetedNewsDataLoader.LoadAngleInterests(this.helper, this.monitor);

        var planner = new TvEpisodePlanner(
            this.monitor,
            this.facts,
            this.priceEffects,
            this.economy,
            worldEffects,
            effectBranches,
            npcProfiles,
            this.targetedProfiles,
            this.targetedCircles,
            this.targetedAngleInterests);
        var promptComposer = new NewsPromptComposer(this.prompts, this.languages);
        this.tv = new TvService(
            this.helper,
            this.monitor,
            this.RunOnMainThread,
            this.text,
            this.facts,
            this.priceEffects,
            planner,
            promptComposer,
            this.content);
        this.hud = new WorldChannelHud(this.helper, this.monitor, this.text, this.priceEffects);
        this.tv.EpisodeReady += this.hud.OnEpisodeReady;

        this.RegisterPricePatches();
        if (this.config.EnableDebugCommands)
        {
            new WorldChannelDebugCommands(
                this.helper,
                this.monitor,
                this.facts,
                this.worldContext,
                this.priceEffects,
                this.tv).Register();
        }

        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        this.helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        this.helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        this.helper.Events.Display.RenderedHud += this.OnRenderedHud;
        this.languages.Changed += this.OnLanguageChanged;

        this.initialized = true;
    }
    private void OnLanguageChanged(GameLanguageSnapshot language)
    {
        this.monitor.Log($"World Channel prompt language changed to {language.PromptLanguage} ({language.PromptLocale}).", LogLevel.Info);
        this.worldContext.Refresh();
    }
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.languages.Refresh();
        IModInfo? aliveNpcsInfo = this.helper.ModRegistry.Get(AliveNpcsId);
        if (aliveNpcsInfo is null)
        {
            this.monitor.Log("AliveNpcs was not found. This addon needs it to run.", LogLevel.Error);
            return;
        }

        this.monitor.Log($"AliveNpcs {aliveNpcsInfo.Manifest.Version} detected.", LogLevel.Info);

        this.aliveNpcs = this.helper.ModRegistry.GetApi<IAliveNpcsApi>(AliveNpcsId);
        this.tv.TargetedMemorySink = AliveNpcsTargetedMemoryBridge.Create(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.manifest.UniqueID);
        if (this.aliveNpcs is null)
            this.monitor.Log("AliveNpcs core API is unavailable; World TV will use fallback text.", LogLevel.Warn);

        this.worldContextBlock = WorldContextBridge.Register(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.manifest.UniqueID,
            this.worldContext.GetBlock);

        IAliveNpcsComputerApi? computer = this.helper.ModRegistry.GetApi<IAliveNpcsComputerApi>(AliveNpcsId);
        if (computer is null)
        {
            this.monitor.Log("AliveNpcs computer API is unavailable; World TV is disabled.", LogLevel.Error);
            return;
        }

        this.worldTvApp = WorldTvAppRegistrar.Register(
            this.helper,
            this.manifest,
            this.monitor,
            this.text,
            this.tv,
            this.aliveNpcs,
            computer);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.languages.Refresh();
        this.facts.Load();
        this.priceEffects.Load();
        this.tv.Load();
        this.tv.SyncFactsFromEpisodes();
        this.priceEffects.SyncFromFacts(this.facts.GetRecent(500));
        this.priceEffects.PruneExpired((int)Game1.stats.DaysPlayed);
        this.worldContext.Refresh();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.languages.Refresh();
        this.tv.Reset();
        this.priceEffects.Reset();
        this.facts.Reset();
        this.hud.Reset();
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.tv.RefreshDailyPlan();
        this.priceEffects.PruneExpired((int)Game1.stats.DaysPlayed);
        this.worldContext.Refresh();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        while (this.mainThreadActions.TryDequeue(out Action? action))
            action();

        if (Context.IsWorldReady)
            this.tv.TickDailyGeneration(this.aliveNpcs);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        this.hud.Render(e);
    }

    private void RunOnMainThread(Action action)
    {
        this.mainThreadActions.Enqueue(action);
    }

    private void RegisterPricePatches()
    {
        try
        {
            this.harmony = new Harmony(this.manifest.UniqueID);
            (bool sellReady, bool shopReady) = PricePatcher.Apply(this.harmony, this.priceEffects, this.monitor);
            this.monitor.Log(
                $"World price patches: sell={sellReady}, shop={shopReady}.",
                sellReady && shopReady ? LogLevel.Info : LogLevel.Warn);
        }
        catch (Exception ex)
        {
            this.priceEffects.SetPatchAvailability(false, false);
            this.monitor.Log($"Could not initialize price patches: {ex.Message}", LogLevel.Error);
        }
    }
}