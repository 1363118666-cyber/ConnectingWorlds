using ConnectingWorlds.AliveNpcs.Core.Config;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;
using ConnectingWorlds.AliveNpcs.Modules.WorldMap;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs;

/// <summary>SMAPI bootstrap; each feature owns its lifecycle inside its module.</summary>
public sealed class ModEntry : Mod
{
    private WorldChannelModule Module = null!;
    private WorldKnowledgeModule WorldKnowledge = null!;
    private WorldCommerceModule WorldCommerce = null!;
    private WorldMapModule WorldMap = null!;

    public override void Entry(IModHelper helper)
    {
        ModConfig config = helper.ReadConfig<ModConfig>();
        this.Module = new WorldChannelModule(helper, this.ModManifest, this.Monitor, config);
        this.Module.Initialize();
        this.WorldKnowledge = new WorldKnowledgeModule(helper, this.ModManifest.UniqueID, this.Monitor);
        this.WorldKnowledge.Initialize();
        this.WorldCommerce = new WorldCommerceModule(
            helper,
            this.ModManifest,
            this.Monitor,
            config,
            this.WorldKnowledge.CreateCommerceBridge());
        this.WorldCommerce.Initialize();
        this.WorldMap = new WorldMapModule(
            helper,
            this.ModManifest,
            this.Monitor,
            this.WorldKnowledge.CreateCommerceBridge());
        this.WorldMap.Initialize();
    }
}