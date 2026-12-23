using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public static class WorldMapSerializer
{
    public const int CurrentSchemaVersion = 2;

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
                var coordinate = new WorldMapCell(x, y);
                string? background = document.GetBackgroundColor(coordinate);
                if (background is not null)
                {
                    data.BackgroundCells.Add(new WorldMapBackgroundCellSaveData
                    {
                        X = x,
                        Y = y,
                        ColorId = background
                    });
                }

                WorldMapDecoration? decoration = document.GetDecoration(coordinate);
                if (decoration is WorldMapDecoration value)
                {
                    data.DecorationCells.Add(new WorldMapDecorationCellSaveData
                    {
                        X = x,
                        Y = y,
                        Kind = WorldMapDecorationIds.ToId(value.Kind),
                        ColorId = value.ColorId
                    });
                }

                string? owner = document.GetPlaceId(coordinate);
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
        if (data.SchemaVersion < 1 || data.SchemaVersion > CurrentSchemaVersion)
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

        if (data.SchemaVersion >= 2)
        {
            ReadBackgroundCells(data, document, issues);
            ReadDecorationCells(data, document, issues);
        }

        errors = issues;
        return true;
    }

    private static void ReadBackgroundCells(
        WorldMapSaveData data,
        WorldMapDocument document,
        List<string> issues)
    {
        var seen = new HashSet<WorldMapCell>();
        foreach (WorldMapBackgroundCellSaveData? cell in data.BackgroundCells
                     ?? Enumerable.Empty<WorldMapBackgroundCellSaveData>())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            if (!document.IsInside(coordinate))
            {
                issues.Add($"Dropped out-of-bounds background cell {cell.X},{cell.Y}.");
                continue;
            }
            string color = (cell.ColorId ?? "").Trim();
            if (!WorldMapPalette.IsValid(color))
            {
                issues.Add($"Dropped background cell {cell.X},{cell.Y} with invalid color '{color}'.");
                continue;
            }
            if (!seen.Add(coordinate))
            {
                issues.Add($"Dropped duplicate background cell {cell.X},{cell.Y}.");
                continue;
            }
            document.TrySetBackgroundColor(coordinate, color);
        }
    }

    private static void ReadDecorationCells(
        WorldMapSaveData data,
        WorldMapDocument document,
        List<string> issues)
    {
        var seen = new HashSet<WorldMapCell>();
        foreach (WorldMapDecorationCellSaveData? cell in data.DecorationCells
                     ?? Enumerable.Empty<WorldMapDecorationCellSaveData>())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            if (!document.IsInside(coordinate))
            {
                issues.Add($"Dropped out-of-bounds decoration cell {cell.X},{cell.Y}.");
                continue;
            }
            string color = (cell.ColorId ?? "").Trim();
            if (!WorldMapPalette.IsValid(color))
            {
                issues.Add($"Dropped decoration cell {cell.X},{cell.Y} with invalid color '{color}'.");
                continue;
            }
            if (!WorldMapDecorationIds.TryParse(cell.Kind, out WorldMapDecorationKind kind))
            {
                issues.Add($"Dropped decoration cell {cell.X},{cell.Y} with invalid kind '{cell.Kind ?? ""}'.");
                continue;
            }
            if (!seen.Add(coordinate))
            {
                issues.Add($"Dropped duplicate decoration cell {cell.X},{cell.Y}.");
                continue;
            }
            document.TrySetDecoration(coordinate, new WorldMapDecoration(kind, color));
        }
    }
}