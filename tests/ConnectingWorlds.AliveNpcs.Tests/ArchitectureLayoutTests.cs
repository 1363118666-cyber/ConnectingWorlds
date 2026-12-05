using System;
using System.IO;
using Xunit;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Tests;

public sealed class ArchitectureLayoutTests
{
    [Fact]
    public void WorldChannelAndHostCodeUseApprovedFolders()
    {
        string root = FindModuleRoot();

        Assert.True(File.Exists(Path.Combine(root, "Integrations", "AliveNpcs", "IAliveNpcsApi.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Integrations", "AliveNpcs", "IAliveNpcsComputerApi.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Integrations", "Game", "PricePatcher.cs")));

        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "Localization", "WorldChannelText.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Persistence", "WorldChannelSaveKeys.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldTvMenu.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Application", "TvService.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "Effects", "LotteryResult.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "World", "WorldFact.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Domain", "TvEpisode.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Application", "TvService.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Persistence", "TvSaveData.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Prompting", "NewsPromptPolicy.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Infrastructure", "WorldLocationCatalog.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Localization", "TvFallbackText.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "World", "WorldFactSaveData.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "Effects", "EconomicImpact.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Shared", "Effects", "WorldEffectPlan.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Core", "Config", "ModConfig.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Core", "Localization", "GameLanguageService.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Core", "Localization", "GameLanguageSnapshot.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Core", "Localization", "GameLanguageResolver.cs")));

        string channelAssets = Path.Combine(root, "assets", "world-channel");
        Assert.True(File.Exists(Path.Combine(channelAssets, "data", "economy_effects.json")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "data", "effect_catalog.json")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "data", "location_effect_bindings.json")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "data", "npc_interest_profiles.json")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "data", "world_locations.json")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "ui", "world-tv.png")));
        Assert.True(File.Exists(Path.Combine(channelAssets, "ui", "news-studio.png")));
        Assert.False(Directory.Exists(Path.Combine(root, "assets", "data")));
        Assert.False(Directory.Exists(Path.Combine(root, "assets", "ui")));

        string assetPathConstants = Path.Combine(module, "Infrastructure", "WorldChannelAssetPaths.cs");
        Assert.True(File.Exists(assetPathConstants));
        string pathConstantsSource = File.ReadAllText(assetPathConstants);
        Assert.Contains("assets/world-channel/data", pathConstantsSource);
        Assert.Contains("assets/world-channel/ui", pathConstantsSource);

        string[] runtimeAssetSourceFiles =
        {
            Path.Combine(root, "ModEntry.cs"),
            Path.Combine(module, "Effects", "EconomyEffectConfigLoader.cs"),
            Path.Combine(module, "Effects", "WorldEffectBranchCatalog.cs"),
            Path.Combine(module, "Infrastructure", "NpcInterestProfileCatalog.cs"),
            Path.Combine(module, "Infrastructure", "WorldLocationCatalog.cs")
        };
        foreach (string sourcePath in runtimeAssetSourceFiles)
        {
            Assert.True(File.Exists(sourcePath), sourcePath);
            string source = File.ReadAllText(sourcePath);
            Assert.False(source.Contains("assets/data/", StringComparison.Ordinal), sourcePath);
            Assert.False(source.Contains("assets/ui/", StringComparison.Ordinal), sourcePath);
        }

        Assert.False(File.Exists(Path.Combine(module, "World", "WorldFact.cs")));
        Assert.False(File.Exists(Path.Combine(module, "World", "WorldFactSaveData.cs")));
        Assert.False(File.Exists(Path.Combine(module, "Effects", "EconomicImpact.cs")));
        Assert.False(File.Exists(Path.Combine(module, "Effects", "WorldEffectPlan.cs")));
        Assert.False(File.Exists(Path.Combine(module, "Effects", "LotteryResult.cs")));
        Assert.False(Directory.Exists(Path.Combine(module, "Tv")));

        Assert.False(File.Exists(Path.Combine(root, "Integrations", "PricePatcher.cs")));
        Assert.False(Directory.Exists(Path.Combine(root, "Integration")));
        Assert.False(Directory.Exists(Path.Combine(root, "Localization")));
        Assert.False(Directory.Exists(Path.Combine(root, "Storage")));
        Assert.False(Directory.Exists(Path.Combine(root, "Tv")));
        Assert.False(Directory.Exists(Path.Combine(root, "UI")));
        Assert.False(Directory.Exists(Path.Combine(root, "Effects")));
        Assert.False(Directory.Exists(Path.Combine(root, "World")));
    }

    [Fact]
    public void WorldMapUsesItsOwnModuleBoundaryAndOriginalAssets()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldMap");
        Assert.True(File.Exists(Path.Combine(module, "WorldMapModule.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Domain", "WorldMapDocument.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Application", "WorldMapEditor.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Persistence", "WorldMapSerializer.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldMapMenu.cs")));
        Assert.True(File.Exists(Path.Combine(root, "assets", "world-map", "ui", "world-map.png")));
        Assert.True(File.Exists(Path.Combine(root, "assets", "world-map", "ui", "world-map@4x.png")));

        string modEntry = File.ReadAllText(Path.Combine(root, "ModEntry.cs"));
        Assert.Contains("new WorldMapModule", modEntry);
        Assert.DoesNotContain("RegisterComputerApp", modEntry);

        foreach (string sourcePath in Directory.GetFiles(module, "*.cs", SearchOption.AllDirectories))
        {
            string source = File.ReadAllText(sourcePath);
            Assert.False(source.Contains("using ConnectingWorlds.AliveNpcs.Modules.WorldKnowledge;", StringComparison.Ordinal), sourcePath);
            Assert.False(source.Contains("SVPaint", StringComparison.Ordinal), sourcePath);
        }
    }
    [Fact]
    public void ModEntryOnlyBootstrapsWorldChannelModule()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "WorldChannelModule.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Commands", "WorldChannelDebugCommands.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldChannelHud.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Presentation", "WorldTvAppRegistrar.cs")));
        Assert.True(File.Exists(Path.Combine(root, "Integrations", "AliveNpcs", "WorldContextBridge.cs")));

        string modEntryPath = Path.Combine(root, "ModEntry.cs");
        string source = File.ReadAllText(modEntryPath);
        Assert.Contains("new WorldChannelModule", source);
        Assert.DoesNotContain("HarmonyLib", source);
        Assert.DoesNotContain("StardewValley.Menus", source);
        Assert.DoesNotContain("OnRenderedHud", source);
        Assert.DoesNotContain("DrawPriceHud", source);
        Assert.DoesNotContain("cw_facts", source);
        Assert.DoesNotContain("RegisterComputerApp", source);
        Assert.True(source.Split('\n').Length <= 80);
    }
    [Fact]
    public void TvServiceDelegatesPromptCompositionAndCleaning()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "Prompting", "NewsPromptComposer.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Prompting", "NewsResponseCleaner.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Application", "TvEpisodeSlot.cs")));

        string source = File.ReadAllText(Path.Combine(module, "Application", "TvService.cs"));
        Assert.Contains("PromptComposer.Build", source);
        Assert.Contains("NewsResponseCleaner.Clean", source);
        Assert.DoesNotContain("private (string SystemPrompt, string UserPrompt) BuildPrompt", source);
        Assert.DoesNotContain("private static string DescribeImportance", source);
        Assert.DoesNotContain("private static string CleanGeneratedText", source);
        Assert.True(source.Split('\n').Length <= 900);
    }
    [Fact]
    public void TvServiceDelegatesSaveAndUnsavedCachePersistence()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "Persistence", "TvEpisodeStore.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Persistence", "TvUnsavedCacheStore.cs")));

        string source = File.ReadAllText(Path.Combine(module, "Application", "TvService.cs"));
        Assert.Contains("TvEpisodeStore", source);
        Assert.Contains("TvUnsavedCacheStore", source);
        Assert.DoesNotContain("ReadSaveData<TvSaveData>", source);
        Assert.DoesNotContain("WriteSaveData", source);
        Assert.DoesNotContain("ReadGlobalData<TvUnsavedCacheData>", source);
        Assert.DoesNotContain("WriteGlobalData", source);
        Assert.True(source.Split('\n').Length <= 760);
    }
    [Fact]
    public void TvServiceDelegatesGenerationPlanning()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "Application", "TvEpisodePlanner.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Application", "TvEpisodePlan.cs")));

        string source = File.ReadAllText(Path.Combine(module, "Application", "TvService.cs"));
        Assert.Contains("Planner.Plan", source);
        Assert.DoesNotContain("private NewsEffectChoice? SelectNewsEffect", source);
        Assert.DoesNotContain("private ChainPlan BuildChainPlan", source);
        Assert.DoesNotContain("private SpotlightInfo SelectSpotlight", source);
        Assert.DoesNotContain("private int RollImportance", source);
        Assert.DoesNotContain("private HashSet<string> GetRecentAngleIds", source);
        Assert.True(source.Split('\n').Length <= 650);
    }
    [Fact]
    public void TvSpotlightCooldownReadsWorldFactLedger()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        string planner = File.ReadAllText(Path.Combine(module, "Application", "TvEpisodePlanner.cs"));

        Assert.Contains("this.facts.GetRecent(100)", planner);
        Assert.Contains("IReadOnlyList<WorldFact> recentFacts", planner);
        Assert.DoesNotContain("SelectSpotlight(api, effect, totalDay, program, episodes)", planner);
    }
    [Fact]
    public void WorldTvMenuDelegatesLayoutDrawingInputAndState()
    {
        string root = FindModuleRoot();
        string presentation = Path.Combine(root, "Modules", "WorldChannel", "Presentation");
        string layoutPath = Path.Combine(presentation, "WorldTvMenu.Layout.cs");
        string drawingPath = Path.Combine(presentation, "WorldTvMenu.Drawing.cs");
        string inputPath = Path.Combine(presentation, "WorldTvMenu.Input.cs");
        string statePath = Path.Combine(presentation, "WorldTvMenu.State.cs");

        Assert.True(File.Exists(layoutPath));
        Assert.True(File.Exists(drawingPath));
        Assert.True(File.Exists(inputPath));
        Assert.True(File.Exists(statePath));

        string layout = File.ReadAllText(layoutPath);
        Assert.Contains("RebuildLayout", layout);
        Assert.Contains("GetFrameBorder", layout);

        string drawing = File.ReadAllText(drawingPath);
        Assert.Contains("DrawTodayPage", drawing);
        Assert.Contains("DrawSettingsPage", drawing);
        Assert.Contains("DrawPanelFrame", drawing);
        Assert.Contains("DrawScrollBar", drawing);

        string input = File.ReadAllText(inputPath);
        Assert.Contains("receiveLeftClick", input);
        Assert.Contains("receiveKeyPress", input);
        Assert.Contains("NavigateOlder", input);

        string state = File.ReadAllText(statePath);
        Assert.Contains("RefreshLines", state);
        Assert.Contains("PrepareEpisodePresentation", state);
        Assert.Contains("BuildEconomicImpactText", state);

        string menu = File.ReadAllText(Path.Combine(presentation, "WorldTvMenu.cs"));
        Assert.Contains("partial class WorldTvMenu", menu);
        Assert.DoesNotContain("private void RebuildLayout", menu);
        Assert.DoesNotContain("private void DrawTodayPage", menu);
        Assert.DoesNotContain("private void DrawSettingsPage", menu);
        Assert.DoesNotContain("private void RefreshLines", menu);
        Assert.DoesNotContain("private void PrepareEpisodePresentation", menu);
        Assert.DoesNotContain("public override void receiveLeftClick", menu);
        Assert.True(menu.Split('\n').Length <= 220);
    }
    [Fact]
    public void LongContentUsesCoreDataAndLanguageLayers()
    {
        string root = FindModuleRoot();
        string module = Path.Combine(root, "Modules", "WorldChannel");
        Assert.True(File.Exists(Path.Combine(module, "Localization", "WorldChannelContentData.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Localization", "WorldChannelContentCatalog.cs")));
        Assert.True(File.Exists(Path.Combine(module, "Infrastructure", "WorldChannelContentLoader.cs")));

        string assets = Path.Combine(root, "assets", "world-channel");
        string defaultContent = Path.Combine(assets, "content", "default", "world_channel.json");
        string chineseContent = Path.Combine(assets, "content", "zh", "world_channel.json");
        Assert.True(File.Exists(defaultContent));
        Assert.True(File.Exists(chineseContent));

        string locations = File.ReadAllText(Path.Combine(assets, "data", "world_locations.json"));
        string effects = File.ReadAllText(Path.Combine(assets, "data", "effect_catalog.json"));
        string bindings = File.ReadAllText(Path.Combine(assets, "data", "location_effect_bindings.json"));
        string economy = File.ReadAllText(Path.Combine(assets, "data", "economy_effects.json"));
        Assert.DoesNotContain("\"Name\"", locations);
        Assert.DoesNotContain("\"DisplayName\"", effects);
        Assert.DoesNotContain("\"Description\"", effects);
        Assert.DoesNotContain("\"TriggerScenarios\"", effects);
        Assert.DoesNotContain("\"CauseHint\"", bindings);
        Assert.DoesNotContain("\"CategoryLabels\"", economy);

        string paths = File.ReadAllText(Path.Combine(module, "Infrastructure", "WorldChannelAssetPaths.cs"));
        Assert.Contains("assets/world-channel/content", paths);
    }
    [Fact]
    public void WorldContextPromptBudgetMatchesProviderAndHostRegistration()
    {
        string root = FindModuleRoot();
        string provider = File.ReadAllText(Path.Combine(
            root,
            "Modules",
            "WorldChannel",
            "World",
            "WorldContextProvider.cs"));
        string bridge = File.ReadAllText(Path.Combine(
            root,
            "Integrations",
            "AliveNpcs",
            "WorldContextBridge.cs"));

        Assert.Contains("MaxChars = 1800", provider);
        Assert.Contains("MaxChars = 1800", bridge);
    }
    [Fact]
    public void WorldContextPrompt_PrioritizesRelevantPrivateMemory()
    {
        string root = FindModuleRoot();
        string contextPath = Path.Combine(root, "assets", "world-channel", "prompts", "world_context.txt");

        string context = File.ReadAllText(contextPath);
        string provider = File.ReadAllText(Path.Combine(
            root,
            "Modules",
            "WorldChannel",
            "World",
            "WorldContextProvider.cs"));

        Assert.Contains("prefer a relevant private memory", context, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("over a public item", context, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("prefer a relevant private memory over a public item", provider, StringComparison.OrdinalIgnoreCase);
    }
    [Fact]
    public void PromptTemplatesUseGameLanguage()
    {
        string root = FindModuleRoot();
        string prompts = Path.Combine(root, "assets", "world-channel", "prompts");
        string systemPath = Path.Combine(prompts, "news_episode_system.txt");
        string userPath = Path.Combine(prompts, "news_episode_user.txt");
        string contextPath = Path.Combine(prompts, "world_context.txt");

        Assert.True(File.Exists(systemPath));
        Assert.True(File.Exists(userPath));
        Assert.True(File.Exists(contextPath));

        string system = File.ReadAllText(systemPath);
        string user = File.ReadAllText(userPath);
        string context = File.ReadAllText(contextPath);
        Assert.Contains("{{LANGUAGE}}", system);
        Assert.Contains("RESPOND EXCLUSIVELY IN {{LANGUAGE}}", system);
        Assert.Contains("NEVER respond in a different language", system);
        Assert.Contains("{{LANGUAGE}}", user);
        Assert.Contains("{{LANGUAGE}}", context);

        string promptPolicy = File.ReadAllText(Path.Combine(root, "Modules", "WorldChannel", "Prompting", "NewsPromptPolicy.cs"));
        Assert.DoesNotContain("个中文字符", promptPolicy);
        Assert.Contains("sentences", promptPolicy);

        string composer = File.ReadAllText(Path.Combine(root, "Modules", "WorldChannel", "Prompting", "NewsPromptComposer.cs"));
        Assert.Contains("LANGUAGE", composer);
        Assert.Contains("templates.Render", composer);

        string tvService = File.ReadAllText(Path.Combine(root, "Modules", "WorldChannel", "Application", "TvService.cs"));
        Assert.Contains("PromptComposer.Build", tvService);
    }
    private static string FindModuleRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "src", "ConnectingWorlds.AliveNpcs");
            if (Directory.Exists(candidate))
                return candidate;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not find src/ConnectingWorlds.AliveNpcs.");
    }
}