using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConnectingWorlds.AliveNpcs.Core.Config;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.World;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Locations;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

internal sealed class WorldTravelModule
{
    private const string AliveNpcsId = "Lucas.AliveNpcs";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly IMonitor monitor;
    private readonly ModConfig config;
    private readonly IWorldKnowledgeEntryCatalog knowledge;
    private readonly List<TravelCompanionOption> availableNpcs = new();

    private GlobalDestinationStore? destinationStore;
    private WorldTravelSaveData saveData = new();
    private IAliveNpcsApi? hostApi;
    private IDisposable? computerApp;
    private GameTravelWorldService worldService = null!;
    private GameTravelCompanionService companionService = null!;
    private WorldTravelHud hud = null!;
    private AliveNpcsDialogueContextHost? dialogueHost;
    private ITargetedMemorySink? memorySink;
    private TravelDialogueInjection? dialogueInjection;
    private volatile TravelDialogueStateSnapshot dialogueSnapshot = TravelDialogueStateSnapshot.Empty;
    private bool initialized;
    private bool saveLoaded;
    private bool catalogLoaded;
    private bool catalogLoadFailed;
    private bool returnKeyWasDown;
    private ButtonState lastMouseLeft;
    private SButton recordTravelDestinationKey = SButton.D4;
    private SButton returnTravelDestinationKey = SButton.D5;
    private int loadedDay = -1;
    private bool skipDayStartedForLoadedDay;
    private string loadError = "";

    public WorldTravelModule(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        ModConfig config,
        IWorldKnowledgeEntryCatalog knowledge)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.monitor = monitor;
        this.config = config;
        this.knowledge = knowledge;
    }

    public WorldTravelDestinationCatalog Catalog =>
        this.destinationStore?.Catalog ?? new WorldTravelDestinationCatalog();

    public WorldTravelSaveData SaveData => this.saveData;
    public IReadOnlyList<TravelCompanionOption> AvailableNpcs => this.availableNpcs;
    public string LoadError => this.loadError;
    public bool IsSaveLoaded => this.saveLoaded;
    public bool CanModifyTravel => Game1.IsMasterGame;
    public string RecordDestinationKeyName => this.recordTravelDestinationKey.ToString();
    public string ReturnDestinationKeyName => this.returnTravelDestinationKey.ToString();
    public bool IsDestinationAvailable(TravelDestination? destination) =>
        destination is not null && this.worldService.CanWarpTo(destination, out _);
    public bool IsTravelMemoryAvailable => TravelHostCapabilities.CanStartTravel(
        this.dialogueHost?.IsAvailable == true,
        this.memorySink?.IsAvailable == true);
    public bool IsKnowledgeAvailable => this.knowledge.IsAvailable;
    public TravelSession? ActiveSession => this.saveData.ActiveSession;
    public TravelOrder? WaitingOrder => this.saveData.Orders?.FirstOrDefault(order =>
        order.Status == TravelOrderStatus.WaitingForDeparture);

    public void Initialize()
    {
        if (this.initialized)
            return;

        this.ApplyConfiguredShortcuts();
        this.worldService = new GameTravelWorldService(this.monitor);
        this.companionService = new GameTravelCompanionService(
            this.monitor,
            name => this.hostApi is null || !this.hostApi.IsNpcDisabled(name));
        this.hud = new WorldTravelHud(this.helper.Translation, this);
        this.LoadCatalog();
        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        this.helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        this.helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
        this.helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        this.helper.Events.Player.Warped += this.OnPlayerWarped;
        this.helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        this.helper.Events.Display.RenderedHud += this.OnRenderedHud;
        if (this.config.EnableDebugCommands)
            WorldTravelDebugCommands.Register(this.helper, this.monitor, this);
        this.monitor.Log("World Travel module initialized.", LogLevel.Trace);
        this.initialized = true;
    }

    public void ApplyConfiguredShortcuts()
    {
        this.recordTravelDestinationKey = ParseConfiguredKey(
            this.config.RecordTravelDestinationKey,
            ModConfig.DefaultRecordTravelDestinationKey);
        this.returnTravelDestinationKey = ParseConfiguredKey(
            this.config.ReturnTravelDestinationKey,
            ModConfig.DefaultReturnTravelDestinationKey);
    }

    private static SButton ParseConfiguredKey(string? value, string fallback)
    {
        if (Enum.TryParse(value, ignoreCase: true, out SButton configured))
            return configured;
        return Enum.TryParse(fallback, ignoreCase: true, out SButton defaultKey)
            ? defaultKey
            : SButton.None;
    }

    public void EnsureMenuReady()
    {
        if (!this.catalogLoaded)
            this.LoadCatalog();
    }

    public bool TryRecordCurrentAnchor(out TravelDestination? destination, out string error)
    {
        destination = null;
        error = "";
        if (!this.saveLoaded || Game1.player is null || Game1.currentLocation is null)
        {
            error = this.T("world-travel.status.not-loaded");
            return false;
        }
        if (!this.CanModifyTravel)
        {
            error = this.T("world-travel.status.multiplayer-unavailable");
            return false;
        }

        GameLocation location = Game1.currentLocation;
        Point tile = Game1.player.TilePoint;
        var tileVector = new Vector2(tile.X, tile.Y);
        if (location is MineShaft or VolcanoDungeon
            || !location.isTileOnMap(tileVector)
            || !location.isTilePassable(tileVector)
            || location.isWaterTile(tile.X, tile.Y))
        {
            error = this.T("world-travel.status.record-failed");
            return false;
        }

        string locationName = location.NameOrUniqueName;
        string defaultKnowledge = this.helper.Translation
            .Get("world-travel.default-knowledge", new { location = locationName })
            .ToString();
        WorldKnowledgeBridgeEntry? matchedKnowledge = TravelKnowledgeMatcher.FindBest(
            this.GetKnowledgeOptions(),
            locationName,
            location.DisplayName);
        var created = new TravelDestination
        {
            DestinationId = "destination-" + Guid.NewGuid().ToString("N"),
            DisplayName = locationName,
            LocationUniqueName = locationName,
            TileX = tile.X,
            TileY = tile.Y,
            FacingDirection = Game1.player.FacingDirection,
            TicketPrice = 1000,
            IsConfirmed = true,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow
        };
        TravelKnowledgeSnapshot.Apply(created, matchedKnowledge, locationName, defaultKnowledge, locationName);
        created.Normalize();

        this.Catalog.Destinations.Add(created);
        if (!this.SaveCatalog(out string saveError))
        {
            this.Catalog.Destinations.Remove(created);
            this.monitor.Log($"Could not save the recorded World Travel destination: {saveError}", LogLevel.Warn);
            error = this.T("world-travel.status.record-failed");
            return false;
        }

        destination = created;
        return true;
    }

    public IReadOnlyList<WorldKnowledgeBridgeEntry> GetKnowledgeOptions()
    {
        if (!this.knowledge.IsAvailable)
            return Array.Empty<WorldKnowledgeBridgeEntry>();

        return this.knowledge.GetEntries()
            .Where(entry => entry is not null
                && entry.Enabled
                && !string.IsNullOrWhiteSpace(entry.Id)
                && !string.IsNullOrWhiteSpace(entry.Content))
            .OrderByDescending(entry => TravelKnowledgeMatcher.IsLocationCandidate(entry))
            .ThenBy(entry =>
                string.Equals(entry.SourcePresetId, WorldKnowledgeBridgeSources.LocationChannel, StringComparison.OrdinalIgnoreCase)
                || string.Equals(entry.SourcePresetId, WorldKnowledgeBridgeSources.WorldMap, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(entry => entry.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    public TravelKnowledgeSelectionResult SelectDestinationKnowledge(string destinationId, string knowledgeId)
    {
        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, destinationId, StringComparison.Ordinal));
        if (destination is null)
            return new TravelKnowledgeSelectionResult { Status = TravelKnowledgeSelectionStatus.DestinationMissing };

        WorldKnowledgeBridgeEntry? entry = this.GetKnowledgeOptions()
            .FirstOrDefault(candidate => string.Equals(candidate.Id, knowledgeId, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
            return new TravelKnowledgeSelectionResult { Status = TravelKnowledgeSelectionStatus.NoKnowledge };

        TravelKnowledgeSelectionResult result = TravelKnowledgeSelectionService.TrySelect(
            destination,
            entry,
            () => this.SaveCatalog(out _));
        if (result.Status == TravelKnowledgeSelectionStatus.SaveFailed)
            this.monitor.Log($"Could not save the selected travel knowledge for destination {destinationId}.", LogLevel.Warn);
        return result;
    }

    public TravelDestinationRenameResult RenameDestination(string destinationId, string displayName)
    {
        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, destinationId, StringComparison.Ordinal));
        TravelDestinationRenameResult result = TravelDestinationRenameService.TryRename(
            destination,
            displayName,
            () => this.SaveCatalog(out _));
        if (result.Status == TravelDestinationRenameStatus.SaveFailed)
            this.monitor.Log($"Could not save the renamed travel destination {destinationId}.", LogLevel.Warn);
        return result;
    }

    public string GetNpcDisplayName(string npcName)
    {
        string internalName = (npcName ?? "").Trim();
        TravelCompanionOption? option = this.availableNpcs.FirstOrDefault(candidate =>
            string.Equals(candidate.NpcName, internalName, StringComparison.OrdinalIgnoreCase));
        return option?.DisplayName ?? NpcDisplayNameResolver.Resolve(internalName);
    }

    public TravelPurchaseResult TryPurchase(string destinationId, IReadOnlyList<string> companionNpcNames)
    {
        if (!this.saveLoaded || Game1.player is null)
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.InvalidRequest };
        if (!this.CanModifyTravel)
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.MultiplayerUnavailable };
        if (!this.IsTravelMemoryAvailable)
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.HostUnavailable };

        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, destinationId, StringComparison.Ordinal));
        if (destination is null)
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.DestinationUnavailable };

        IReadOnlyList<string> normalizedCompanions = TravelRules.NormalizeCompanions(companionNpcNames);
        if (!this.companionService.AreAvailable(normalizedCompanions, out _))
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.InvalidRequest };

        var request = new TravelPurchaseRequest
        {
            OrderId = "travel-" + Guid.NewGuid().ToString("N"),
            DestinationId = destination.DestinationId,
            DepartureDay = Game1.Date.TotalDays + 1,
            DepartureTime = 1000,
            CompanionNpcNames = normalizedCompanions.ToList()
        };
        return TicketService.TryPurchase(
            request,
            destination,
            new GameTravelWallet(),
            this.saveData,
            _ => this.WriteSaveData(),
            candidate => this.worldService.CanWarpTo(candidate, out _));
    }

    public TravelCancelResult TryCancel(string orderId)
    {
        if (!this.saveLoaded)
            return new TravelCancelResult { Status = TravelCancelStatus.NotFound };
        return TicketService.TryCancel(
            orderId,
            new GameTravelWallet(),
            this.saveData,
            _ => this.WriteSaveData(),
            this.companionService);
    }

    public bool TryDepartAtBusStop()
    {
        if (!this.saveLoaded || Game1.player is null || Game1.currentLocation is null)
            return false;
        if (!string.Equals(Game1.currentLocation.NameOrUniqueName, "BusStop", StringComparison.OrdinalIgnoreCase))
            return false;

        TravelOrder? order = this.WaitingOrder;
        if (order is null)
            return false;

        if (!this.IsTravelMemoryAvailable)
        {
            Game1.showRedMessage(this.T("world-travel.status.host-unavailable"));
            return true;
        }

        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, order.DestinationId, StringComparison.Ordinal));
        string name = destination?.DisplayName ?? order.DestinationNameSnapshot;
        string question = this.T("world-travel.dialogue.depart").ToString()
            .Replace("{destination}", name, StringComparison.Ordinal);
        Game1.currentLocation.createQuestionDialogue(
            question,
            new[]
            {
                new Response("depart", this.T("world-travel.dialogue.depart-yes").ToString()),
                new Response("not-now", this.T("world-travel.dialogue.depart-no").ToString())
            },
            (_, answer) =>
            {
                if (string.Equals(answer, "depart", StringComparison.Ordinal))
                    this.TryDepartWaitingTicket();
            });
        return true;
    }

    public bool TryDepartWaitingTicket()
    {
        if (!this.saveLoaded || Game1.player is null)
            return false;
        if (!this.CanModifyTravel)
        {
            Game1.showRedMessage(this.T("world-travel.status.multiplayer-unavailable"));
            return false;
        }

        TravelOrder? order = this.WaitingOrder;
        if (order is null)
            return false;
        if (!this.IsTravelMemoryAvailable)
        {
            Game1.showRedMessage(this.T("world-travel.status.host-unavailable"));
            return false;
        }
        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, order.DestinationId, StringComparison.Ordinal));
        if (destination is null)
        {
            this.InvalidateOrder(order);
            return false;
        }

        bool departed = TravelTransitionService.TryDepart(
            this.saveData,
            order,
            destination,
            Game1.Date.TotalDays,
            Game1.timeOfDay,
            this.worldService,
            this.companionService,
            _ => this.WriteSaveData(),
            out string error);
        if (departed)
        {
            this.RefreshDialogueSnapshot();
            Game1.showGlobalMessage(this.T("world-travel.status.departed"));
        }
        else
        {
            if (error.Length > 0)
                this.monitor.Log($"World Travel departure failed: {error}", LogLevel.Warn);
            Game1.showRedMessage(this.T("world-travel.status.depart-failed"));
        }
        return departed;
    }

    public bool TryReturnHome()
    {
        if (this.saveData.ActiveSession is null)
            return false;
        if (!this.CanModifyTravel)
        {
            Game1.showRedMessage(this.T("world-travel.status.multiplayer-unavailable"));
            return false;
        }

        bool returned = TravelTransitionService.TryReturn(
            this.saveData,
            this.worldService,
            this.companionService,
            _ => this.WriteSaveData(),
            out string error,
            out TravelReturnOutcome outcome,
            order => this.InjectReturnedTripMemories(order),
            completedDay: Game1.Date.TotalDays);
        if (returned)
        {
            this.RefreshDialogueSnapshot();
            Game1.showGlobalMessage(this.T("world-travel.status.returned"));
        }
        else
        {
            if (error.Length > 0)
                this.monitor.Log($"World Travel return failed: {error}", LogLevel.Warn);
            string messageKey = outcome == TravelReturnOutcome.FinalPersistenceFailed
                ? "world-travel.status.return-pending"
                : "world-travel.status.return-failed";
            string message = this.T(messageKey).ToString()
                .Replace("{key}", this.ReturnDestinationKeyName, StringComparison.Ordinal);
            Game1.showRedMessage(message);
        }
        return returned;
    }

    public bool DebugActivateNextTicket()
    {
        if (!this.saveLoaded || Game1.player is null)
            return false;
        TravelOrder? order = this.saveData.Orders?
            .FirstOrDefault(candidate => candidate.Status == TravelOrderStatus.Scheduled);
        if (order is null)
            return false;
        order.DepartureDay = Game1.Date.TotalDays;
        order.DepartureTime = Game1.timeOfDay;
        this.TryActivateScheduledTicket();
        return true;
    }

    public string DebugStatus()
    {
        TravelOrder? waiting = this.WaitingOrder;
        TravelSession? active = this.ActiveSession;
        return $"saveLoaded={this.saveLoaded} destinations={this.Catalog.Destinations.Count} orders={this.saveData.Orders.Count} waiting={waiting?.OrderId ?? "none"} active={active?.OrderId ?? "none"} time={Game1.timeOfDay} location={Game1.currentLocation?.NameOrUniqueName ?? "none"}";
    }

    public bool SaveTravelData() => this.WriteSaveData();

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.hostApi = this.helper.ModRegistry.GetApi<IAliveNpcsApi>(AliveNpcsId);
        this.dialogueHost = AliveNpcsDialogueContextHost.Create(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.manifest.UniqueID);
        this.memorySink = AliveNpcsTargetedMemoryBridge.Create(
            this.helper,
            this.monitor,
            AliveNpcsId,
            this.manifest.UniqueID);
        if (!this.IsTravelMemoryAvailable)
        {
            this.monitor.Log(
                "AliveNpcs dialogue-context or targeted-memory APIs are unavailable; World Travel purchase and departure are disabled.",
                LogLevel.Warn);
        }
        this.RefreshAvailableNpcs();
        IAliveNpcsComputerApi? computer =
            this.helper.ModRegistry.GetApi<IAliveNpcsComputerApi>(AliveNpcsId);
        if (computer is null)
        {
            this.monitor.Log("AliveNpcs computer API is unavailable; World Travel cannot be opened.", LogLevel.Error);
            return;
        }

        this.computerApp = WorldTravelAppRegistrar.Register(
            this.helper,
            this.monitor,
            this.manifest.UniqueID,
            computer,
            this);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.EnsureMenuReady();
        this.LoadSaveData();
        this.RefreshAvailableNpcs();
        this.saveLoaded = true;
        this.loadedDay = Game1.Date.TotalDays;
        this.skipDayStartedForLoadedDay = true;
        if (!this.IsTravelMemoryAvailable)
        {
            this.dialogueInjection?.Deactivate();
            this.CancelUnsupportedTickets();
            this.RestoreActiveSession();
            this.monitor.Log(
                "World Travel is disabled because the required AliveNpcs memory APIs are unavailable.",
                LogLevel.Warn);
            return;
        }

        if (this.ActiveSession is { ReturnPending: false } session
            && session.StartedDay < Game1.Date.TotalDays)
        {
            this.TryReturnHome();
        }
        else
        {
            this.RestoreActiveSession();
        }

        if (this.ExpireMissedTickets(Game1.Date.TotalDays))
            this.WriteSaveData();
        this.RestoreWaitingTicket();
        this.TryActivateScheduledTicket();
        this.ActivateDialogueInjection();
        this.RefreshDialogueSnapshot();
        this.EnsureLoadedNoShowMemories();
        this.EnsureLoadedReturnedTripMemories();
        this.monitor.Log(
            $"World Travel loaded: destinations={this.Catalog.Destinations.Count}, tickets={this.saveData.Orders.Count}, canPersist={!this.catalogLoadFailed}.",
            LogLevel.Trace);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.dialogueInjection?.Deactivate();
        this.dialogueSnapshot = TravelDialogueStateSnapshot.Empty;
        this.companionService.Clear();
        this.saveLoaded = false;
        this.saveData = new WorldTravelSaveData();
        this.availableNpcs.Clear();
        this.loadedDay = -1;
        this.skipDayStartedForLoadedDay = false;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        int today = Game1.Date.TotalDays;
        if (this.skipDayStartedForLoadedDay && today == this.loadedDay)
        {
            this.skipDayStartedForLoadedDay = false;
            return;
        }
        this.skipDayStartedForLoadedDay = false;

        if (this.ExpireMissedTickets(today))
            this.WriteSaveData();

        if (this.ActiveSession is { ReturnPending: false } session
            && session.StartedDay < today)
        {
            this.TryReturnHome();
        }

        this.EnsureLoadedReturnedTripMemories();
    }

    private bool ExpireMissedTickets(int today)
    {
        bool changed = false;
        foreach (TravelOrder order in this.saveData.Orders ?? new List<TravelOrder>())
        {
            if (TravelActivationRules.IsExpiredScheduled(order, today))
            {
                order.Status = TravelOrderStatus.NoShow;
                this.EnsureNoShowMemories(order);
                changed = true;
            }
        }

        if (this.WaitingOrder is { } waiting && TravelActivationRules.IsExpiredWaiting(waiting, today))
        {
            waiting.Status = TravelOrderStatus.NoShow;
            this.companionService.DetachAndRestore(waiting.CompanionNpcNames);
            this.EnsureNoShowMemories(waiting);
            changed = true;
        }

        return changed;
    }

    private void OnTimeChanged(object? sender, TimeChangedEventArgs e)
    {
        if (Game1.timeOfDay >= 2400)
        {
            if (this.saveData.ActiveSession is not null)
            {
                this.TryReturnHome();
                return;
            }

            if (this.ExpireMissedTickets(Game1.Date.TotalDays + 1))
                this.WriteSaveData();
            return;
        }

        this.TryActivateScheduledTicket();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this.TryActivateScheduledTicket();
        this.companionService.Tick();

        bool canUseReturnInput = Context.IsPlayerFree
            && Game1.activeClickableMenu is null
            && !Game1.eventUp;

        if (this.saveData.ActiveSession is not null && canUseReturnInput)
        {
            bool returnDown = this.helper.Input.IsDown(this.returnTravelDestinationKey);
            if (returnDown && !this.returnKeyWasDown)
                this.TryReturnHome();
            this.returnKeyWasDown = returnDown;
        }
        else
        {
            this.returnKeyWasDown = false;
        }

        if (this.saveData.ActiveSession is not null && canUseReturnInput)
        {
            MouseState mouse = Game1.input.GetMouseState();
            if (mouse.LeftButton == ButtonState.Pressed && this.lastMouseLeft == ButtonState.Released)
            {
                if (this.hud.TryHandleClick(Game1.getMouseX(), Game1.getMouseY()))
                    this.helper.Input.Suppress(SButton.MouseLeft);
            }
            this.lastMouseLeft = mouse.LeftButton;
        }
        else
        {
            this.lastMouseLeft = ButtonState.Released;
        }
    }

    private void OnPlayerWarped(object? sender, WarpedEventArgs e)
    {
        this.companionService.OnPlayerWarped();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree
            || Game1.player is null || Game1.currentLocation is null)
        {
            return;
        }
        if (Game1.activeClickableMenu is not null || Game1.eventUp)
            return;

        if (e.Button == this.recordTravelDestinationKey)
        {
            if (this.TryRecordCurrentAnchor(out _, out string recordError))
                Game1.showGlobalMessage(this.T("world-travel.status.recorded"));
            else
                Game1.showRedMessage(recordError.Length > 0
                    ? recordError
                    : this.T("world-travel.status.record-failed"));
            this.helper.Input.Suppress(e.Button);
            return;
        }

        if (e.Button.IsActionButton()
            && string.Equals(Game1.currentLocation.NameOrUniqueName, "BusStop", StringComparison.OrdinalIgnoreCase)
            && this.TryDepartAtBusStop())
        {
            this.helper.Input.Suppress(e.Button);
        }
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        this.hud.Draw(e.SpriteBatch);
    }

    private void TryActivateScheduledTicket()
    {
        if (!this.saveLoaded || !Context.IsPlayerFree || Game1.player is null)
            return;
        if (Game1.timeOfDay >= 2400 || !this.IsTravelMemoryAvailable)
            return;
        TravelOrder? order = TravelActivationRules.FindDueScheduledOrder(
            this.saveData,
            Game1.Date.TotalDays,
            Game1.timeOfDay);
        if (order is null)
            return;

        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, order.DestinationId, StringComparison.Ordinal));
        if (destination is null)
        {
            this.InvalidateOrder(order);
            return;
        }

        if (!this.companionService.AreAvailable(order.CompanionNpcNames, out string error))
        {
            TravelActivationRules.RescheduleToNextDay(order, Game1.Date.TotalDays);
            this.WriteSaveData();
            Game1.showRedMessage(this.T("world-travel.status.rescheduled"));
            this.monitor.Log($"World Travel ticket rescheduled: {error}", LogLevel.Warn);
            return;
        }

        order.Status = TravelOrderStatus.WaitingForDeparture;
        if (!this.companionService.Attach(order.CompanionNpcNames, out error))
        {
            order.Status = TravelOrderStatus.Scheduled;
            TravelActivationRules.RescheduleToNextDay(order, Game1.Date.TotalDays);
            this.WriteSaveData();
            Game1.showRedMessage(this.T("world-travel.status.rescheduled"));
            this.monitor.Log($"World Travel waiting state failed: {error}", LogLevel.Warn);
            return;
        }

        this.WriteSaveData();
        Game1.showGlobalMessage(this.T("world-travel.status.waiting"));
    }

    private void CancelUnsupportedTickets()
    {
        bool changed = false;
        bool activeTripRetained = false;
        foreach (TravelOrder order in this.saveData.Orders ?? new List<TravelOrder>())
        {
            if (order.Status is not (TravelOrderStatus.Scheduled
                or TravelOrderStatus.WaitingForDeparture
                or TravelOrderStatus.Active))
            {
                continue;
            }

            if (order.Status == TravelOrderStatus.Active
                && !this.worldService.WarpPlayerHome(out string warpError))
            {
                this.monitor.Log(
                    $"Could not return the player while disabling unsupported World Travel: {warpError}",
                    LogLevel.Warn);
                activeTripRetained = true;
                continue;
            }

            this.companionService.DetachAndRestore(order.CompanionNpcNames);
            order.Status = TravelOrderStatus.CancelledRefunded;
            new GameTravelWallet().Refund(order.PricePaid);
            changed = true;
        }

        if (!activeTripRetained && this.saveData.ActiveSession is { ReturnPending: false })
            this.saveData.ActiveSession = null;
        if (changed)
        {
            this.WriteSaveData();
            Game1.showRedMessage(this.T("world-travel.status.host-unavailable"));
        }
    }

    private void RestoreWaitingTicket()
    {
        if (this.ActiveSession is not null || this.WaitingOrder is not { } order)
            return;
        if (this.companionService.Attach(order.CompanionNpcNames, out string error))
            return;
        order.Status = TravelOrderStatus.Scheduled;
        TravelActivationRules.RescheduleToNextDay(order, Game1.Date.TotalDays);
        this.WriteSaveData();
        this.monitor.Log($"Could not restore waiting companions: {error}", LogLevel.Warn);
    }

    private void RestoreActiveSession()
    {
        if (this.saveData.ActiveSession is not { IsActive: true })
            return;

        TravelSession session = this.saveData.ActiveSession;
        TravelDestination? destination = this.Catalog.Destinations.FirstOrDefault(candidate =>
            string.Equals(candidate.DestinationId, session.DestinationId, StringComparison.Ordinal));
        TravelRestoreOutcome outcome = TravelRestoreService.TryRestore(
            this.saveData,
            destination,
            this.worldService,
            this.companionService,
            _ => this.WriteSaveData(),
            out string error,
            currentDay: Game1.Date.TotalDays);

        if (outcome == TravelRestoreOutcome.InvalidCancelled)
        {
            Game1.showRedMessage(this.T("world-travel.status.trip-invalid"));
        }
        else if (outcome == TravelRestoreOutcome.ReturnCompleted)
            Game1.showGlobalMessage(this.T("world-travel.status.returned"));
        else if (outcome == TravelRestoreOutcome.Failed)
            this.monitor.Log($"Could not restore the active World Travel trip: {error}", LogLevel.Warn);
    }

    private void InvalidateOrder(TravelOrder order)
    {
        order.Status = TravelOrderStatus.InvalidCancelled;
        this.saveData.ActiveSession = null;
        this.companionService.DetachAndRestore(order.CompanionNpcNames);
        this.WriteSaveData();
        Game1.showRedMessage(this.T("world-travel.status.trip-invalid"));
    }

    private void LoadCatalog()
    {
        this.catalogLoaded = true;
        string path = Path.Combine(this.helper.DirectoryPath, "data", "world-travel", "destinations.json");
        var store = new GlobalDestinationStore(path);
        bool loaded = store.Load(out string error);
        this.destinationStore = store;
        this.catalogLoadFailed = !loaded;
        this.loadError = loaded ? "" : error;
        if (!loaded)
            this.monitor.Log($"Could not load World Travel destinations: {error}", LogLevel.Error);
    }

    private bool SaveCatalog(out string error)
    {
        if (this.destinationStore is null || this.catalogLoadFailed)
        {
            error = this.loadError.Length > 0
                ? this.loadError
                : this.T("world-travel.status.load-failed");
            return false;
        }

        bool saved = this.destinationStore.Save(this.destinationStore.Catalog, out error);
        if (!saved)
            this.monitor.Log($"Could not save World Travel destinations: {error}", LogLevel.Error);
        return saved;
    }

    private void LoadSaveData()
    {
        try
        {
            this.saveData = this.helper.Data.ReadSaveData<WorldTravelSaveData>(WorldTravelSaveKeys.SaveData)
                ?? new WorldTravelSaveData();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not load World Travel save data: {ex.Message}", LogLevel.Warn);
            this.saveData = new WorldTravelSaveData();
        }
        this.saveData.Normalize();
    }

    private bool WriteSaveData()
    {
        if (!this.saveLoaded)
            return false;
        try
        {
            this.saveData.Normalize();
            this.helper.Data.WriteSaveData(WorldTravelSaveKeys.SaveData, this.saveData);
            this.RefreshDialogueSnapshot();
            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save World Travel data: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    private void ActivateDialogueInjection()
    {
        if (this.dialogueHost is null)
            return;

        this.dialogueInjection ??= new TravelDialogueInjection(
            this.dialogueHost,
            () => this.dialogueSnapshot,
            "world-travel");
        this.dialogueInjection.Activate();
    }

    private void RefreshDialogueSnapshot()
    {
        this.dialogueSnapshot = this.saveLoaded
            ? TravelDialogueSnapshotBuilder.Build(this.saveData, this.T)
            : TravelDialogueStateSnapshot.Empty;
    }

    private void InjectReturnedTripMemories(TravelOrder? order)
    {
        int injected = this.InjectReturnedTripMemoriesCore(order, Game1.Date.TotalDays);
        if (injected > 0)
            this.WriteSaveData();
    }

    private int InjectReturnedTripMemoriesCore(TravelOrder? order, int currentDay)
    {
        if (order is null || !this.IsTravelMemoryAvailable)
            return 0;
        if (order.Status != TravelOrderStatus.Completed
            || order.CompletedTotalDay <= 0
            || currentDay <= 0)
        {
            return 0;
        }

        int remainingDays = order.CompletedTotalDay + TravelMemoryService.TripRetentionDays - currentDay;
        if (remainingDays <= 0)
            return 0;

        int expected = (order.Companions ?? new List<TravelCompanionState>())
            .Count(companion => companion is not null
                && !companion.ReturnedTripMemoryInjected
                && !string.IsNullOrWhiteSpace(companion.NpcName)
                && !string.IsNullOrWhiteSpace(companion.MemoryId));
        if (expected == 0)
            return 0;

        int injected = TravelMemoryService.InjectReturnedTripMemories(
            order,
            this.memorySink,
            this.T,
            currentDay);
        if (injected < expected)
        {
            this.monitor.Log(
                $"World Travel injected {injected}/{expected} returned-trip memories for order {order.OrderId}.",
                LogLevel.Warn);
        }

        return injected;
    }

    private void EnsureLoadedReturnedTripMemories()
    {
        if (!this.saveLoaded || !this.IsTravelMemoryAvailable)
            return;

        bool changed = false;
        foreach (TravelOrder order in this.saveData.Orders ?? new List<TravelOrder>())
        {
            if (order.Status == TravelOrderStatus.Completed)
                changed |= this.InjectReturnedTripMemoriesCore(order, Game1.Date.TotalDays) > 0;
        }

        if (changed)
            this.WriteSaveData();
    }

    private void EnsureLoadedNoShowMemories()
    {
        if (!this.saveLoaded || !this.IsTravelMemoryAvailable)
            return;

        bool changed = false;
        foreach (TravelOrder order in this.saveData.Orders ?? new List<TravelOrder>())
        {
            if (order.Status == TravelOrderStatus.NoShow)
                changed |= this.EnsureNoShowMemories(order);
        }

        if (changed)
            this.WriteSaveData();
    }

    private bool EnsureNoShowMemories(TravelOrder? order)
    {
        if (order is null || !this.IsTravelMemoryAvailable)
            return false;

        int expected = (order.Companions ?? new List<TravelCompanionState>())
            .Count(companion => companion is not null
                && !companion.NoShowMemoryInjected
                && !string.IsNullOrWhiteSpace(companion.NpcName)
                && !string.IsNullOrWhiteSpace(companion.NoShowMemoryId));
        int injected = TravelMemoryService.InjectNoShowMemories(order, this.memorySink, this.T);
        if (injected < expected)
        {
            this.monitor.Log(
                $"World Travel injected {injected}/{expected} no-show memories for order {order.OrderId}.",
                LogLevel.Warn);
        }

        return injected > 0;
    }

    private TravelOrder? FindOrder(string? orderId)
    {
        string id = (orderId ?? "").Trim();
        return id.Length == 0
            ? null
            : this.saveData.Orders?.FirstOrDefault(order =>
                string.Equals(order.OrderId, id, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshAvailableNpcs()
    {
        this.availableNpcs.Clear();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (this.hostApi is not null)
        {
            foreach (string name in this.hostApi.GetAvailableNpcNames())
            {
                if (!string.IsNullOrWhiteSpace(name) && !this.hostApi.IsNpcDisabled(name))
                    names.Add(name.Trim());
            }
        }

        if (names.Count == 0 && Context.IsWorldReady)
        {
            Utility.ForEachVillager(npc =>
            {
                if (!string.IsNullOrWhiteSpace(npc.Name))
                    names.Add(npc.Name);
                return true;
            });
        }

        this.availableNpcs.AddRange(names
            .Select(name => new TravelCompanionOption(name, NpcDisplayNameResolver.Resolve(name)))
            .OrderBy(option => option.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(option => option.NpcName, StringComparer.OrdinalIgnoreCase));
    }

    private string T(string key) => this.helper.Translation.Get(key).ToString();
}