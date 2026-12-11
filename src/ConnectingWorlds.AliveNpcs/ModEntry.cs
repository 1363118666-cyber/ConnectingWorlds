using ConnectingWorlds.AliveNpcs.Core.Config;
using ConnectingWorlds.AliveNpcs.Integrations.GenericModConfigMenu;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace ConnectingWorlds.AliveNpcs;

/// <summary>SMAPI bootstrap; each feature owns its lifecycle inside its module.</summary>
public sealed class ModEntry : Mod
{
    private IModHelper helper = null!;
    private ModConfig Config = null!;
    private WorldChannelModule Module = null!;
    private WorldKnowledgeModule WorldKnowledge = null!;
    private WorldCommerceModule WorldCommerce = null!;
    private WorldMapModule WorldMap = null!;
    private WorldTravelModule WorldTravel = null!;

    public override void Entry(IModHelper helper)
    {
        this.helper = helper;
        this.Config = helper.ReadConfig<ModConfig>();
        this.Module = new WorldChannelModule(helper, this.ModManifest, this.Monitor, this.Config);
        this.Module.Initialize();
        this.WorldKnowledge = new WorldKnowledgeModule(helper, this.ModManifest.UniqueID, this.Monitor);
        this.WorldKnowledge.Initialize();
        this.WorldCommerce = new WorldCommerceModule(
            helper,
            this.ModManifest,
            this.Monitor,
            this.Config,
            this.WorldKnowledge.CreateCommerceBridge());
        this.WorldCommerce.Initialize();
        this.WorldMap = new WorldMapModule(
            helper,
            this.ModManifest,
            this.Monitor,
            this.WorldKnowledge.CreateCommerceBridge());
        this.WorldMap.Initialize();
        this.WorldTravel = new WorldTravelModule(
            helper,
            this.ModManifest,
            this.Monitor,
            this.Config,
            this.WorldKnowledge.CreateTravelBridge());
        this.WorldTravel.Initialize();
        this.helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        GenericModConfigMenuIntegration.Register(
            this.helper,
            this.ModManifest,
            this.Monitor,
            this.Config,
            this.WorldTravel.ApplyConfiguredShortcuts);
    }
}