using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;
using Xunit;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldTravel;

public sealed class WorldTravelAppContractTests
{
    [Fact]
    public void StableIds_MatchTheApprovedDesign()
    {
        Assert.Equal("world-travel", WorldTravelModuleInfo.SaveKey);
        Assert.Equal("WorldTravel", WorldTravelModuleInfo.AppId);
        Assert.Equal("world_travel", WorldTravelModuleInfo.ModuleId);
    }

    [Fact]
    public void AppRegistrar_RegistersTheStableAppAndIcon()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "Presentation", "WorldTravelAppRegistrar.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("RegisterComputerApp", source);
        Assert.Contains("WorldTravelModuleInfo.AppId", source);
        Assert.Contains("WorldTravelAssetPaths.AppIcon", source);
        Assert.Contains("world-travel.app.name", source);
    }

    [Fact]
    public void Module_WiresComputerApiAndSaveLifecycle()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("GameLaunched", source);
        Assert.Contains("SaveLoaded", source);
        Assert.Contains("ReturnedToTitle", source);
        Assert.Contains("GetApi<IAliveNpcsComputerApi>", source);
        Assert.Contains("WorldTravelAppRegistrar.Register", source);
    }

    [Fact]
    public void ModEntry_InitializesWorldTravel()
    {
        string source = File.ReadAllText(SourcePath("src", "ConnectingWorlds.AliveNpcs", "ModEntry.cs"));
        Assert.Contains("using ConnectingWorlds.AliveNpcs.Modules.WorldTravel;", source);
        Assert.Contains("new WorldTravelModule", source);
        Assert.Contains(".Initialize();", source);
    }

    [Theory]
    [InlineData("world-travel.png", 16)]
    [InlineData("world-travel@4x.png", 64)]
    public void AppIcon_HasExpectedSizeAndAlpha(string fileName, int expectedSize)
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "assets", "world-travel", "ui", fileName);
        Assert.True(File.Exists(path), path);
        byte[] bytes = File.ReadAllBytes(path);
        Assert.Equal(137, bytes[0]);
        Assert.Equal(80, bytes[1]);
        Assert.Equal(78, bytes[2]);
        Assert.Equal(71, bytes[3]);
        int width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        int height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        Assert.Equal(expectedSize, width);
        Assert.Equal(expectedSize, height);
        Assert.Equal(6, bytes[25]);
    }

    [Theory]
    [InlineData("default.json")]
    [InlineData("zh.json")]
    [InlineData("pt.json")]
    public void Localization_ContainsAppKeys(string fileName)
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "i18n", fileName);
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = document.RootElement;
        foreach (string key in new[]
                 {
                     "world-travel.app.name",
                     "world-travel.title",
                     "world-travel.tab.destinations",
                     "world-travel.tab.tickets",
                     "world-travel.button.record",
                     "world-travel.hint.record",
                     "world-travel.button.knowledge",
                     "world-travel.status.knowledge-linked",
                     "world-travel.status.knowledge-none",
                     "world-travel.status.knowledge-failed",
                     "world-travel.button.buy",
                     "world-travel.button.cancel",
                     "world-travel.status.host-unavailable",
                     "world-travel.status.multiplayer-unavailable",
                     "world-travel.hud.returning",
                     "world-travel.ticket.status.returning",
                     "world-travel.label.departure",
                     "world-travel.dialogue.depart",
                     "world-travel.dialogue.depart-yes",
                     "world-travel.dialogue.depart-no",
                     "world-travel.status.return-pending",
                     "world-travel.button.confirm-purchase",
                     "world-travel.purchase.heading",
                     "world-travel.purchase.destination",
                     "world-travel.purchase.date-label",
                     "world-travel.purchase.time-label",
                     "world-travel.purchase.warning",
                     "world-travel.status.departure-conflict",
                     "world-travel.status.departure-expired",
                     "world-travel.status.insufficient-funds",
                     "world-travel.status.too-many-tickets",
                     "world-travel.purchase.current-gold",
                     "world-travel.status.rescheduled-busy"
                 })
        {
            Assert.True(root.TryGetProperty(key, out _), $"{fileName} is missing {key}");
        }
    }

    [Fact]
    public void Module_UsesUiCoordinatesAndSuppressesHandledHudClicks()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("Game1.getMouseX()", source);
        Assert.Contains("Game1.getMouseY()", source);
        Assert.Contains("Input.Suppress(SButton.MouseLeft)", source);
    }

    [Fact]
    public void Module_SkipsDayStartedTriggeredBySaveLoad()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("skipDayStartedForLoadedDay", source);
        Assert.Contains("today == this.loadedDay", source);
    }

    [Fact]
    public void Module_BlocksReturnInputDuringMenusAndEvents()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("bool canUseReturnInput = Context.IsPlayerFree", source);
        Assert.Contains("Game1.activeClickableMenu is null", source);
        Assert.Contains("!Game1.eventUp", source);
    }

    [Fact]
    public void Module_DoesNotShowRawTechnicalTransitionErrorsToPlayers()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.DoesNotContain("Game1.showRedMessage(error.Length > 0 ? error", source);
    }

    [Fact]
    public void Module_UsesCursorTileForPlaceSelectionAndDoesNotChangeMapTiles()
    {
        string source = File.ReadAllText(SourcePath(
            "src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs"));
        Assert.Contains("e.Cursor.Tile", source);
        Assert.Contains("selectPlaceAreaKey", source);
        Assert.Contains("WorldPlaceBindingMenu", source);
        Assert.Contains("WorldPlaceSelectionOverlay", source);
        Assert.DoesNotContain("setTile", source);
        Assert.DoesNotContain("tileIndex", source);
    }

    [Fact]
    public void PlaceSelection_IsIndependentOfTravelSaveAndOpeningApi()
    {
        string module = File.ReadAllText(SourcePath(
            "src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "WorldTravelModule.cs"));
        string host = File.ReadAllText(SourcePath(
            "src", "ConnectingWorlds.AliveNpcs", "Integrations", "AliveNpcs", "AliveNpcsPlaceDialogueContextHost.cs"));
        Assert.Contains("WorldTravelSaveKeys.PlaceData", module);
        Assert.Contains("world-travel-places", module);
        Assert.Contains("LoadPlaceData()", module);
        Assert.Contains("ActivatePlaceDialogueInjection()", module);
        Assert.Contains("GetApi(aliveNpcsId)", host);
        Assert.Contains("RegisterDialoguePlaceContextProvider", host);
    }

    [Fact]
    public void PlaceDialogueProvider_ReturnsEmptyForUnmatchedLocations()
    {
        var places = new WorldPlaceSaveData();
        var context = new PlaceDialogueContext
        {
            LocationUniqueName = "Town",
            PlayerTileX = 1,
            PlayerTileY = 1,
            ParticipantNpcNames = new[] { "Abigail" }
        };
        Assert.Equal("", PlaceKnowledgePromptSelector.Build(places, Array.Empty<Shared.WorldKnowledge.WorldKnowledgeBridgeEntry>(), context));
    }
    [Fact]
    public void Hud_DoesNotDrawOverOpenMenusOrEvents()
    {
        string path = SourcePath("src", "ConnectingWorlds.AliveNpcs", "Modules", "WorldTravel", "Presentation", "WorldTravelHud.cs");
        Assert.True(File.Exists(path), path);
        string source = File.ReadAllText(path);
        Assert.Contains("Game1.activeClickableMenu is not null", source);
        Assert.Contains("Game1.eventUp", source);
    }

    private static string SourcePath(params string[] parts)
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(new[] { current.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            current = current.Parent;
        }
        return Path.Combine(new[] { AppContext.BaseDirectory }.Concat(parts).ToArray());
    }
}