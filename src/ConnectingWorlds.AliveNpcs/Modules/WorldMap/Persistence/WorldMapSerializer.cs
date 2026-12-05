using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public static class WorldMapSerializer
{
    public const int CurrentSchemaVersion = 1;

    public static WorldMapSaveData ToSaveData(WorldMapDocument document)
    {
        if (document is null) throw new ArgumentNullException(nameof(document));
        var data = new WorldMapSaveData
        {
            SchemaVersion = CurrentSchemaVersion,
            Width = document.Width,
            Height = document.Height,
            Places = document.Places.Select(place => new WorldMapPlaceSaveData
            {
                PlaceId = place.PlaceId,
                DisplayName = place.DisplayName,
                ColorId = place.ColorId,
                KnowledgeId = place.KnowledgeId
            }).ToList()
        };
        for (int y = 0; y < document.Height; y++)
        {
            for (int x = 0; x < document.Width; x++)
            {
                string? owner = document.GetPlaceId(new WorldMapCell(x, y));
                if (owner is not null)
                    data.Cells.Add(new WorldMapCellSaveData { X = x, Y = y, PlaceId = owner });
            }
        }
        return data;
    }

    public static bool TryFromSaveData(WorldMapSaveData? data, out WorldMapDocument document,
        out IReadOnlyList<string> errors)
    {
        return TryFromSaveData(data, out document, out errors, out _);
    }

    public static bool TryFromSaveData(WorldMapSaveData? data, out WorldMapDocument document,
        out IReadOnlyList<string> errors, out bool fatal)
    {
        var issues = new List<string>();
        document = WorldMapDocument.CreateEmpty();
        fatal = false;
        if (data is null) { errors = issues; return true; }
        if (data.SchemaVersion != CurrentSchemaVersion)
        {
            issues.Add($"Unsupported WorldMap schema version {data.SchemaVersion}.");
            errors = issues;
            fatal = true;
            return true;
        }
        if (data.Width != WorldMapDocument.DefaultWidth || data.Height != WorldMapDocument.DefaultHeight)
        {
            issues.Add($"Unsupported WorldMap dimensions {data.Width}x{data.Height}.");
            errors = issues;
            fatal = true;
            return true;
        }

        foreach (WorldMapPlaceSaveData? source in data.Places ?? Enumerable.Empty<WorldMapPlaceSaveData>())
        {
            var place = source is null ? null : new WorldMapPlace
            {
                PlaceId = source.PlaceId ?? "",
                DisplayName = source.DisplayName ?? "",
                ColorId = source.ColorId ?? "",
                KnowledgeId = source.KnowledgeId ?? ""
            };
            if (!document.TryRestorePlace(place, out WorldMapPlaceError error))
                issues.Add($"Dropped invalid place '{source?.PlaceId ?? ""}': {error}.");
        }

        foreach (WorldMapCellSaveData? cell in data.Cells ?? Enumerable.Empty<WorldMapCellSaveData>())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            if (!document.IsInside(coordinate))
            {
                issues.Add($"Dropped out-of-bounds cell {cell.X},{cell.Y}.");
                continue;
            }
            string owner = (cell.PlaceId ?? "").Trim();
            if (document.FindPlace(owner) is null)
            {
                issues.Add($"Dropped cell {cell.X},{cell.Y} with unknown owner '{owner}'.");
                continue;
            }
            document.TrySetCellOwner(coordinate, owner);
        }
        errors = issues;
        return true;
    }
}