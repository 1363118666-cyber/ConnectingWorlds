using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ConnectingWorlds.AliveNpcs.Core.Config;
using ConnectingWorlds.AliveNpcs.Integrations.AliveNpcs;
using ConnectingWorlds.AliveNpcs.Shared.WorldKnowledge;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Owns World Commerce lifecycle, catalog, orders, app registration and delivery.</summary>
internal sealed class WorldCommerceModule
{
    private const string AliveNpcsId = "Lucas.AliveNpcs";
    private const string CatalogPath = "assets/world-commerce/data/catalog.json";
    private const string ContentRoot = "assets/world-commerce/content";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly IMonitor monitor;
    private readonly ModConfig config;
    private readonly IWorldKnowledgeEntryBridge knowledge;
    private readonly GameCommerceWallet wallet = new();

    private ProductCatalog catalog = ProductCatalog.Create(null, null, null);
    private WorldCommerceSaveData state = new();
    private ITargetedMemorySink memorySink = new AliveNpcsTargetedMemorySink(null, "");
    private IAliveNpcsApi? aliveNpcs;
    private IDisposable? computerApp;
    private bool initialized;
    private bool saveLoaded;
    private bool productKnowledgeSyncCompleted;

    public WorldCommerceModule(
        IModHelper helper,
        IManifest manifest,
        IMonitor monitor,
        ModConfig config,
        IWorldKnowledgeEntryBridge knowledge)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.monitor = monitor;
        this.config = config;
        this.knowledge = knowledge;
    }

    public bool IsSaveLoaded => this.saveLoaded;
    public bool IsKnowledgeAvailable => this.knowledge.IsAvailable;
    public bool IsTargetedMemoryAvailable => this.memorySink.IsAvailable;
    public int WalletMoney => Context.IsWorldReady ? Game1.player?.Money ?? 0 : 0;
    public string Locale => this.helper.Translation.Locale ?? "en";
    public ProductCatalog Catalog => this.catalog;

    public void Initialize()
    {
        if (this.initialized)
            return;

        this.LoadCatalog();
        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        this.helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        this.helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        this.helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        if (this.config.EnableDebugCommands)
            WorldCommerceDebugCommands.Register(this.helper, this.monitor, this);

        this.monitor.Log(
            $"World Commerce module initialized: products={this.catalog.Products.Count}, errors={this.catalog.Errors.Count}.",
            LogLevel.Trace);
        this.initialized = true;
    }

    public string GetProductDisplayName(ProductOffer? offer)
    {
        return offer is null
            ? ""
            : ProductNameOverrideService.Resolve(this.state, offer.Definition.ProductId, offer.Content.Name);
    }

    public bool HasProductNameOverride(ProductOffer? offer)
    {
        return offer is not null && ProductNameOverrideService.HasOverride(this.state, offer.Definition.ProductId);
    }

    public ProductNameOverrideResult SetProductDisplayName(ProductOffer? offer, string? customName)
    {
        return offer is null
            ? new ProductNameOverrideResult(ProductNameOverrideStatus.Invalid)
            : ProductNameOverrideService.Set(
                this.state,
                offer.Definition.ProductId,
                offer.Content.Name,
                customName,
                this.SaveState);
    }

    public ProductDisplayNameUpdateResult SaveProductDisplayName(ProductOffer? offer, string? customName)
    {
        return ProductNameKnowledgeService.Save(
            this.state,
            offer,
            customName,
            this.knowledge,
            this.SaveState);
    }

    public IReadOnlyList<VirtualGiftOrder> GetOrders()
    {
        return this.state.Orders.ToArray();
    }

    public IReadOnlyList<CommerceRecipient> GetRecipients()
    {
        if (!this.saveLoaded || this.aliveNpcs is null)
            return Array.Empty<CommerceRecipient>();

        try
        {
            return this.aliveNpcs.GetAvailableNpcNames()
                .Where(name => !string.IsNullOrWhiteSpace(name) && !this.aliveNpcs.IsNpcDisabled(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => new CommerceRecipient(name, this.ResolveNpcDisplayName(name)))
                .OrderBy(recipient => recipient.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World Commerce could not read the host NPC list: {ex.Message}", LogLevel.Warn);
            return Array.Empty<CommerceRecipient>();
        }
    }

    public PurchaseStatus EvaluatePurchase(ProductOffer? offer, string? recipientNpcName)
    {
        string npcName = (recipientNpcName ?? "").Trim();
        return WorldCommercePurchaseEligibility.Evaluate(
            offer,
            npcName,
            this.IsNpcAvailable(npcName),
            this.memorySink.IsAvailable,
            this.WalletMoney,
            adultTargetAllowed: false);
    }

    public PurchaseResult PurchaseOffer(
        ProductOffer offer,
        string recipientNpcName,
        string recipientDisplayName,
        string playerNote)
    {
        if (offer is null)
            return new PurchaseResult { Status = PurchaseStatus.ProductUnavailable };

        string orderId = "wc-"
            + (this.saveLoaded ? Game1.Date.TotalDays.ToString(CultureInfo.InvariantCulture) : "0")
            + "-"
            + Guid.NewGuid().ToString("N")[..12];
        return this.Purchase(new PurchaseRequest
        {
            OrderId = orderId,
            ProductId = offer.Definition.ProductId,
            RecipientNpcName = recipientNpcName,
            RecipientDisplayName = recipientDisplayName,
            PlayerNote = playerNote,
            Locale = this.Locale
        });
    }

    public void EnsureProductKnowledge()
    {
        if (this.productKnowledgeSyncCompleted || this.catalog.Products.Count == 0)
            return;

        ProductKnowledgeSyncResult result = ProductKnowledgeSyncService.Sync(
            this.catalog,
            this.Locale,
            this.knowledge);
        if (result.Status == ProductKnowledgeSyncStatus.Completed)
        {
            this.productKnowledgeSyncCompleted = result.Failed == 0;
            if (result.Added > 0 || result.Failed > 0)
            {
                this.monitor.Log(
                    $"World Commerce knowledge sync: added={result.Added}, updated={result.Updated}, skipped={result.Skipped}, failed={result.Failed}.",
                    result.Failed > 0 ? LogLevel.Warn : LogLevel.Info);
            }
        }
    }

    public WorldKnowledgeBridgeEntry? GetProductKnowledge(ProductOffer? offer)
    {
        if (offer is null)
            return null;
        return this.knowledge.GetEntry(offer.Definition.KnowledgeId);
    }

    public WorldKnowledgeBridgeEntry CreateDefaultProductKnowledge(ProductOffer offer)
    {
        return ProductKnowledgeMapper.FromOffer(offer, this.Locale);
    }

    public WorldKnowledgeBridgeSaveResult SaveProductKnowledge(WorldKnowledgeBridgeEntry entry)
    {
        entry.SourcePresetId = ProductKnowledgeMapper.SourcePresetId;
        return this.knowledge.SaveEntry(entry);
    }

    public PurchaseResult Purchase(PurchaseRequest request)
    {
        if (!this.saveLoaded)
            return new PurchaseResult { Status = PurchaseStatus.InvalidRequest };

        var environment = new PurchaseEnvironment
        {
            Catalog = this.catalog,
            ProductNameOverrides = this.state.ProductNameOverrides,
            Wallet = this.wallet,
            IsNpcAvailable = this.IsNpcAvailable,
            TargetedMemoryAvailable = this.memorySink.IsAvailable,
            IsAdultTargetAllowed = _ => false,
            TotalDay = Game1.Date.TotalDays,
            PlayerName = Game1.player?.Name ?? "",
            FormatDate = FormatDate
        };
        PurchaseResult result = WorldCommercePurchaseTransaction.TryPurchase(
            request,
            environment,
            this.state,
            this.SaveState);
        if (result.Status == PurchaseStatus.Success)
        {
            this.monitor.Log($"World Commerce order created: {result.Order?.OrderId}.", LogLevel.Info);
        }
        else if (result.Status == PurchaseStatus.PersistenceFailed)
        {
            this.monitor.Log("World Commerce purchase was rolled back because its order could not be saved.", LogLevel.Error);
        }

        return result;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        try
        {
            this.aliveNpcs = this.helper.ModRegistry.GetApi<IAliveNpcsApi>(AliveNpcsId);
            this.memorySink = AliveNpcsTargetedMemoryBridge.Create(
                this.helper,
                this.monitor,
                AliveNpcsId,
                this.manifest.UniqueID);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"World Commerce could not initialize AliveNpcs APIs: {ex.Message}", LogLevel.Warn);
        }

        IAliveNpcsComputerApi? computer = this.helper.ModRegistry.GetApi<IAliveNpcsComputerApi>(AliveNpcsId);
        if (computer is null)
        {
            this.monitor.Log("AliveNpcs computer API is unavailable; World Commerce cannot be opened.", LogLevel.Error);
            return;
        }

        this.computerApp = WorldCommerceAppRegistrar.Register(
            this.helper,
            this.monitor,
            this.manifest.UniqueID,
            computer,
            this);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        try
        {
            this.state = this.helper.Data.ReadSaveData<WorldCommerceSaveData>(WorldCommerceSaveKeys.Orders)
                ?? new WorldCommerceSaveData();
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not read World Commerce save data: {ex.Message}", LogLevel.Error);
            this.state = new WorldCommerceSaveData();
        }

        this.state.Normalize();
        this.saveLoaded = true;
        this.productKnowledgeSyncCompleted = false;
        this.EnsureProductKnowledge();
        this.ProcessDeliveries();
        this.monitor.Log($"World Commerce loaded with {this.state.Orders.Count} order(s).", LogLevel.Trace);
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.ProcessDeliveries();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.saveLoaded = false;
        this.productKnowledgeSyncCompleted = false;
        this.state = new WorldCommerceSaveData();
    }

    private void ProcessDeliveries()
    {
        if (!this.saveLoaded || !Context.IsWorldReady)
            return;

        DeliveryRunResult result = DeliveryService.ProcessDueOrders(
            this.state,
            Game1.Date.TotalDays,
            this.memorySink,
            this.wallet,
            this.IsNpcAvailable,
            this.SaveState,
            this.GetMemoryFallbackText());
        if (!result.StateChanged && result.Refunded <= 0)
            return;

        this.SaveState();
        this.monitor.Log(
            $"World Commerce delivery run: attempted={result.Attempted}, delivered={result.Delivered}, retried={result.Retried}, refunded={result.Refunded}.",
            LogLevel.Info);
    }

    private GiftMemoryFallbackText GetMemoryFallbackText()
    {
        return new GiftMemoryFallbackText(
            this.helper.Translation.Get("world-commerce.memory.fallback").ToString(),
            this.helper.Translation.Get("world-commerce.memory.fallback-with-note").ToString(),
            this.helper.Translation.Get("world-commerce.memory.player-fallback").ToString());
    }

    private bool IsNpcAvailable(string npcName)
    {
        if (!Context.IsWorldReady || this.aliveNpcs is null)
            return false;

        return WorldCommerceHostGuards.IsNpcAvailable(
            npcName,
            this.aliveNpcs.IsNpcDisabled,
            this.aliveNpcs.GetAvailableNpcNames);
    }

    private string ResolveNpcDisplayName(string npcName)
    {
        string fallback = (npcName ?? "").Trim();
        if (fallback.Length == 0)
            return "";

        try
        {
            string display = (Game1.getCharacterFromName(fallback, mustBeVillager: false)?.displayName ?? "").Trim();
            if (display.Length > 0 && !display.Contains("[LocalizedText", StringComparison.OrdinalIgnoreCase))
                return display;
        }
        catch
        {
        }

        try
        {
            if (NPC.TryGetData(fallback, out var data))
            {
                string display = (data.DisplayName ?? "").Trim();
                if (display.Length > 0 && !display.Contains("[LocalizedText", StringComparison.OrdinalIgnoreCase))
                    return display;
            }
        }
        catch
        {
        }

        return fallback;
    }

    private bool SaveState()
    {
        try
        {
            this.state.Normalize();
            this.helper.Data.WriteSaveData(WorldCommerceSaveKeys.Orders, this.state);
            return true;
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Could not save World Commerce data: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    private void LoadCatalog()
    {
        string catalogJson = this.ReadAsset(CatalogPath);
        string defaultJson = this.ReadAsset(ContentRoot + "/default/world_commerce.json");
        var localized = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string contentDirectory = Path.Combine(
            this.helper.DirectoryPath,
            ContentRoot.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(contentDirectory))
        {
            foreach (string directory in Directory.GetDirectories(contentDirectory))
            {
                string language = Path.GetFileName(directory);
                if (string.Equals(language, "default", StringComparison.OrdinalIgnoreCase))
                    continue;

                string json = this.ReadAsset(ContentRoot + "/" + language + "/world_commerce.json");
                if (!string.IsNullOrWhiteSpace(json))
                    localized[language] = json;
            }
        }

        bool loaded = WorldCommerceCatalogLoader.TryLoad(
            catalogJson,
            defaultJson,
            localized,
            out ProductCatalog parsed,
            out IReadOnlyList<string> errors);
        this.catalog = parsed;
        if (!loaded)
            this.monitor.Log("World Commerce catalog could not be loaded; using an empty catalog.", LogLevel.Warn);
        foreach (string error in errors)
            this.monitor.Log($"World Commerce catalog: {error}", LogLevel.Warn);
    }

    private string ReadAsset(string relativePath)
    {
        string path = Path.Combine(
            this.helper.DirectoryPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
    }

    private static string FormatDate(int totalDay)
    {
        return new WorldDate { TotalDays = totalDay }.Localize();
    }
}

