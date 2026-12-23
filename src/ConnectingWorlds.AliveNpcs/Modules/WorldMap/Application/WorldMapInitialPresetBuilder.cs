using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public static class WorldMapInitialPresetBuilder
{
    public static WorldMapSaveData Build(
        WorldMapInitialPresetData? data,
        Func<string, string> resolveDisplayName)
    {
        if (data is null) throw new InvalidOperationException("Initial World Map preset is missing.");
        if (resolveDisplayName is null) throw new ArgumentNullException(nameof(resolveDisplayName));
        if (data.SchemaVersion != 1 && data.SchemaVersion != WorldMapSerializer.CurrentSchemaVersion)
            throw new InvalidOperationException($"Unsupported initial map schema {data.SchemaVersion}.");
        if (data.Width != WorldMapDocument.DefaultWidth || data.Height != WorldMapDocument.DefaultHeight)
            throw new InvalidOperationException($"Unsupported initial map size {data.Width}x{data.Height}.");

        List<WorldMapInitialPresetPlaceData> definitions = (data.Places ?? new())
            .Where(place => place is not null)
            .ToList();
        if (definitions.Count != WorldMapBuiltinCatalog.All.Count)
            throw new InvalidOperationException("Initial map must define exactly five built-in places.");

        var placeIds = new HashSet<string>(StringComparer.Ordinal);
        var colorIds = new HashSet<string>(StringComparer.Ordinal);
        var displayNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var places = new List<WorldMapPlaceSaveData>();
        foreach (WorldMapInitialPresetPlaceData definition in definitions)
        {
            if (!WorldMapBuiltinCatalog.TryFind(definition.PlaceId, out WorldMapBuiltinPlace builtin))
                throw new InvalidOperationException($"Unknown built-in place '{definition.PlaceId}'.");
            if (!placeIds.Add(builtin.PlaceId))
                throw new InvalidOperationException($"Duplicate built-in place '{builtin.PlaceId}'.");
            if (!string.Equals(definition.ColorId, builtin.ColorId, StringComparison.Ordinal))
                throw new InvalidOperationException($"Built-in place '{builtin.PlaceId}' has the wrong color.");
            if (!string.Equals(definition.KnowledgeId, builtin.KnowledgeId, StringComparison.Ordinal))
                throw new InvalidOperationException($"Built-in place '{builtin.PlaceId}' has the wrong knowledge id.");
            if (!string.Equals(definition.DisplayNameKey, builtin.DisplayNameKey, StringComparison.Ordinal))
                throw new InvalidOperationException($"Built-in place '{builtin.PlaceId}' has the wrong name key.");
            if (!colorIds.Add(builtin.ColorId))
                throw new InvalidOperationException($"Duplicate built-in color '{builtin.ColorId}'.");

            string displayName = (resolveDisplayName(builtin.DisplayNameKey) ?? "").Trim();
            if (displayName.Length == 0
                || string.Equals(displayName, builtin.DisplayNameKey, StringComparison.Ordinal)
                || StringInfoLength(displayName) > WorldMapPlace.MaxDisplayNameLength)
                throw new InvalidOperationException($"Built-in place '{builtin.PlaceId}' has an invalid display name.");
            if (!displayNames.Add(displayName))
                throw new InvalidOperationException($"Built-in display name '{displayName}' is duplicated.");

            places.Add(new WorldMapPlaceSaveData
            {
                PlaceId = builtin.PlaceId,
                DisplayName = displayName,
                ColorId = builtin.ColorId,
                KnowledgeId = builtin.KnowledgeId
            });
        }

        if (WorldMapBuiltinCatalog.All.Any(builtin => !placeIds.Contains(builtin.PlaceId)))
            throw new InvalidOperationException("Initial map is missing a built-in place.");

        var occupied = new HashSet<WorldMapCell>();
        var cells = new List<WorldMapCellSaveData>();
        foreach (WorldMapCellSaveData? cell in data.Cells ?? new())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            EnsureInside(coordinate, "place");
            if (!placeIds.Contains(cell.PlaceId ?? ""))
                throw new InvalidOperationException($"Initial map cell {cell.X},{cell.Y} has an unknown place.");
            if (!occupied.Add(coordinate))
                throw new InvalidOperationException($"Initial map cell {cell.X},{cell.Y} is duplicated.");
            cells.Add(new WorldMapCellSaveData { X = cell.X, Y = cell.Y, PlaceId = (cell.PlaceId ?? "").Trim() });
        }

        if (placeIds.Any(placeId => cells.All(cell => !string.Equals(cell.PlaceId, placeId, StringComparison.Ordinal))))
            throw new InvalidOperationException("Every built-in place must own at least one initial map cell.");

        var backgroundCells = new List<WorldMapBackgroundCellSaveData>();
        var backgroundCoordinates = new HashSet<WorldMapCell>();
        foreach (WorldMapBackgroundCellSaveData? cell in data.BackgroundCells ?? new())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            EnsureInside(coordinate, "background");
            string color = (cell.ColorId ?? "").Trim();
            if (!WorldMapPalette.IsValid(color))
                throw new InvalidOperationException($"Initial background cell {cell.X},{cell.Y} has an invalid color.");
            if (!backgroundCoordinates.Add(coordinate))
                throw new InvalidOperationException($"Initial background cell {cell.X},{cell.Y} is duplicated.");
            backgroundCells.Add(new WorldMapBackgroundCellSaveData { X = cell.X, Y = cell.Y, ColorId = color });
        }

        var decorationCells = new List<WorldMapDecorationCellSaveData>();
        var decorationCoordinates = new HashSet<WorldMapCell>();
        foreach (WorldMapDecorationCellSaveData? cell in data.DecorationCells ?? new())
        {
            if (cell is null) continue;
            var coordinate = new WorldMapCell(cell.X, cell.Y);
            EnsureInside(coordinate, "decoration");
            string color = (cell.ColorId ?? "").Trim();
            if (!WorldMapPalette.IsValid(color))
                throw new InvalidOperationException($"Initial decoration cell {cell.X},{cell.Y} has an invalid color.");
            if (!WorldMapDecorationIds.TryParse(cell.Kind, out WorldMapDecorationKind kind))
                throw new InvalidOperationException($"Initial decoration cell {cell.X},{cell.Y} has an invalid kind.");
            if (!decorationCoordinates.Add(coordinate))
                throw new InvalidOperationException($"Initial decoration cell {cell.X},{cell.Y} is duplicated.");
            decorationCells.Add(new WorldMapDecorationCellSaveData
            {
                X = cell.X,
                Y = cell.Y,
                Kind = WorldMapDecorationIds.ToId(kind),
                ColorId = color
            });
        }

        return new WorldMapSaveData
        {
            SchemaVersion = WorldMapSerializer.CurrentSchemaVersion,
            Width = WorldMapDocument.DefaultWidth,
            Height = WorldMapDocument.DefaultHeight,
            Places = places,
            Cells = cells,
            BackgroundCells = backgroundCells,
            DecorationCells = decorationCells
        };
    }

    private static void EnsureInside(WorldMapCell coordinate, string layer)
    {
        if (coordinate.X < 0 || coordinate.Y < 0
            || coordinate.X >= WorldMapDocument.DefaultWidth
            || coordinate.Y >= WorldMapDocument.DefaultHeight)
        {
            throw new InvalidOperationException(
                $"Initial {layer} cell {coordinate.X},{coordinate.Y} is out of bounds.");
        }
    }

    private static int StringInfoLength(string value) =>
        System.Globalization.StringInfo.ParseCombiningCharacters(value).Length;
}