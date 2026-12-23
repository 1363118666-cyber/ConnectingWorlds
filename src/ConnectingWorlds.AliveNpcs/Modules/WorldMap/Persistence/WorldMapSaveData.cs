using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed class WorldMapSaveData
{
    public int SchemaVersion { get; set; } = WorldMapSerializer.CurrentSchemaVersion;
    public int Width { get; set; } = WorldMapDocument.DefaultWidth;
    public int Height { get; set; } = WorldMapDocument.DefaultHeight;
    public List<WorldMapPlaceSaveData> Places { get; set; } = new();
    public List<WorldMapCellSaveData> Cells { get; set; } = new();
    public List<WorldMapBackgroundCellSaveData> BackgroundCells { get; set; } = new();
    public List<WorldMapDecorationCellSaveData> DecorationCells { get; set; } = new();
}

public sealed class WorldMapPlaceSaveData
{
    public string PlaceId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string ColorId { get; set; } = "";
    public string KnowledgeId { get; set; } = "";
}

public sealed class WorldMapCellSaveData
{
    public int X { get; set; }
    public int Y { get; set; }
    public string PlaceId { get; set; } = "";
}

public sealed class WorldMapBackgroundCellSaveData
{
    public int X { get; set; }
    public int Y { get; set; }
    public string ColorId { get; set; } = "";
}

public sealed class WorldMapDecorationCellSaveData
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Kind { get; set; } = "";
    public string ColorId { get; set; } = "";
}