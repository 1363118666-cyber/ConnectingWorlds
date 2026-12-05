using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed class WorldMapInitialPresetData
{
    public int SchemaVersion { get; set; } = 1;
    public int Width { get; set; } = WorldMapDocument.DefaultWidth;
    public int Height { get; set; } = WorldMapDocument.DefaultHeight;
    public List<WorldMapInitialPresetPlaceData> Places { get; set; } = new();
    public List<WorldMapCellSaveData> Cells { get; set; } = new();
}

public sealed class WorldMapInitialPresetPlaceData
{
    public string PlaceId { get; set; } = "";
    public string ColorId { get; set; } = "";
    public string KnowledgeId { get; set; } = "";
    public string DisplayNameKey { get; set; } = "";
}