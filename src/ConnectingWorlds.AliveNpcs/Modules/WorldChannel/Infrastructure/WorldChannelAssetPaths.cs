namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>Runtime-relative paths owned by the world-channel module.</summary>
internal static class WorldChannelAssetPaths
{
    public const string DataRoot = "assets/world-channel/data";
    public const string ContentRoot = "assets/world-channel/content";
    public const string UiRoot = "assets/world-channel/ui";
    public const string PromptsRoot = "assets/world-channel/prompts";

    public const string EconomyEffects = DataRoot + "/economy_effects.json";
    public const string EffectCatalog = DataRoot + "/effect_catalog.json";
    public const string LocationEffectBindings = DataRoot + "/location_effect_bindings.json";
    public const string NpcInterestProfiles = DataRoot + "/npc_interest_profiles.json";
    public const string TargetedNewsProfiles = DataRoot + "/targeted_news_npc_profiles.json";
    public const string TargetedNewsAudienceCircles = DataRoot + "/targeted_news_audience_circles.json";
    public const string TargetedNewsAngleInterestMap = DataRoot + "/targeted_news_angle_interest_map.json";
    public const string WorldLocations = DataRoot + "/world_locations.json";

    public const string AppIcon = UiRoot + "/world-tv.png";
    public const string StudioArt = UiRoot + "/news-studio.png";
    public const string NewsFrame = UiRoot + "/news-frame.png";
    public const string NewsBackground = UiRoot + "/news-background.png";
    public const string NewsHeader = UiRoot + "/news-header.png";
    public const string EconomicEffectIcon = UiRoot + "/economic-effect.png";

    public const string NewsSystemPrompt = PromptsRoot + "/news_episode_system.txt";
    public const string NewsUserPrompt = PromptsRoot + "/news_episode_user.txt";
    public const string WorldContextPrompt = PromptsRoot + "/world_context.txt";

    public static string ContentFile(string locale)
    {
        return ContentRoot + "/" + locale + "/world_channel.json";
    }
}