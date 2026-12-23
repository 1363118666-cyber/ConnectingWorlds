using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class WorldPlaceSaveData
{
    public int SchemaVersion { get; set; } = 3;
    public List<WorldPlaceBinding> Bindings { get; set; } = new();

    public void Normalize()
    {
        SchemaVersion = 3;
        Bindings ??= new List<WorldPlaceBinding>();
        Bindings = Bindings
            .Where(binding => binding is not null && !string.IsNullOrWhiteSpace(binding.PlaceId))
            .GroupBy(binding => binding.PlaceId.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        foreach (WorldPlaceBinding binding in Bindings)
            binding.Normalize();
    }

    public WorldPlaceBinding? FindAt(string? locationUniqueName, int tileX, int tileY) =>
        Bindings.FirstOrDefault(binding => binding.Contains(locationUniqueName, tileX, tileY));

    public bool CanAdd(string? locationUniqueName, PlaceTileArea area)
    {
        if (!area.IsValid || string.IsNullOrWhiteSpace(locationUniqueName))
            return false;
        string location = (locationUniqueName ?? "").Trim();
        return !Bindings.Any(binding =>
            SameLocation(binding, location) && binding.Intersects(area));
    }

    public bool CanAddShape(
        string? locationUniqueName,
        IEnumerable<PlaceTileCoordinate>? tiles)
    {
        if (string.IsNullOrWhiteSpace(locationUniqueName))
            return false;
        List<PlaceTileCoordinate> candidate = NormalizeTiles(tiles);
        if (candidate.Count == 0)
            return false;
        string location = (locationUniqueName ?? "").Trim();
        return !Bindings.Any(binding =>
            SameLocation(binding, location) && binding.Intersects(candidate));
    }

    public PlaceSaveResult TryCreate(
        string? locationUniqueName,
        string? displayName,
        PlaceTileArea area,
        IEnumerable<string>? knowledgeIds,
        string? colorId = null)
    {
        string location = CleanLine(locationUniqueName);
        string name = CleanLine(displayName);
        if (location.Length == 0 || name.Length == 0 || !area.IsValid)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };
        if (!this.CanAdd(location, area))
            return new PlaceSaveResult { Status = PlaceSaveStatus.Overlap };

        var binding = new WorldPlaceBinding
        {
            PlaceId = "place-" + Guid.NewGuid().ToString("N"),
            DisplayName = name,
            LocationUniqueName = location,
            LocationDisplayName = location,
            ColorId = WorldPlaceColors.Normalize(colorId),
            Areas = new List<PlaceTileArea> { area },
            KnowledgeEntryIds = NormalizeKnowledgeIds(knowledgeIds),
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow
        };
        binding.Normalize();
        if (binding.KnowledgeEntryIds.Count == 0)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };
        this.Bindings.Add(binding);
        return new PlaceSaveResult { Status = PlaceSaveStatus.Saved, Binding = binding };
    }

    public PlaceSaveResult TryCreateShape(
        string? locationUniqueName,
        string? locationDisplayName,
        string? displayName,
        IEnumerable<PlaceTileCoordinate>? tiles,
        IEnumerable<string>? knowledgeIds,
        string? colorId = null)
    {
        string location = CleanLine(locationUniqueName);
        string mapName = CleanLine(locationDisplayName);
        string name = CleanLine(displayName);
        List<PlaceTileCoordinate> shape = NormalizeTiles(tiles);
        List<string> ids = NormalizeKnowledgeIds(knowledgeIds);
        if (location.Length == 0 || name.Length == 0 || shape.Count == 0 || ids.Count == 0)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };
        if (!this.CanAddShape(location, shape))
            return new PlaceSaveResult { Status = PlaceSaveStatus.Overlap };

        var binding = new WorldPlaceBinding
        {
            PlaceId = "place-" + Guid.NewGuid().ToString("N"),
            DisplayName = name,
            LocationUniqueName = location,
            LocationDisplayName = mapName.Length > 0 ? mapName : location,
            ColorId = WorldPlaceColors.Normalize(colorId),
            Tiles = shape,
            KnowledgeEntryIds = ids,
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow
        };
        binding.Normalize();
        this.Bindings.Add(binding);
        return new PlaceSaveResult { Status = PlaceSaveStatus.Saved, Binding = binding };
    }

    public PlaceSaveResult TryUpdate(
        string? placeId,
        string? displayName,
        IEnumerable<string>? knowledgeIds,
        string? locationDisplayName = null,
        string? colorId = null)
    {
        string id = CleanLine(placeId);
        string name = CleanLine(displayName);
        if (id.Length == 0 || name.Length == 0)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };
        WorldPlaceBinding? binding = FindBinding(id);
        if (binding is null)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };

        List<string> ids = NormalizeKnowledgeIds(knowledgeIds);
        if (ids.Count == 0)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };

        binding.DisplayName = name;
        binding.KnowledgeEntryIds = ids;
        if (colorId is not null)
            binding.ColorId = WorldPlaceColors.Normalize(colorId);
        string mapName = CleanLine(locationDisplayName);
        if (mapName.Length > 0)
            binding.LocationDisplayName = mapName;
        binding.UpdatedUtc = DateTime.UtcNow;
        binding.Normalize();
        return new PlaceSaveResult { Status = PlaceSaveStatus.Saved, Binding = binding };
    }

    public PlaceSaveResult TryUpdateShape(
        string? placeId,
        IEnumerable<PlaceTileCoordinate>? tiles)
    {
        string id = CleanLine(placeId);
        WorldPlaceBinding? binding = FindBinding(id);
        List<PlaceTileCoordinate> shape = NormalizeTiles(tiles);
        if (binding is null || shape.Count == 0)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Invalid };

        bool overlaps = this.Bindings.Any(candidate =>
            !ReferenceEquals(candidate, binding)
            && SameLocation(candidate, binding.LocationUniqueName)
            && candidate.Intersects(shape));
        if (overlaps)
            return new PlaceSaveResult { Status = PlaceSaveStatus.Overlap };

        binding.Areas = new List<PlaceTileArea>();
        binding.Tiles = shape;
        binding.UpdatedUtc = DateTime.UtcNow;
        binding.Normalize();
        return new PlaceSaveResult { Status = PlaceSaveStatus.Saved, Binding = binding };
    }

    public bool Remove(string? placeId)
    {
        string id = (placeId ?? "").Trim();
        return id.Length > 0 && this.Bindings.RemoveAll(binding =>
            string.Equals(binding.PlaceId, id, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    public void ReplaceWith(WorldPlaceSaveData? source)
    {
        this.SchemaVersion = source?.SchemaVersion ?? 3;
        this.Bindings = source?.Bindings?.Select(Clone).ToList() ?? new List<WorldPlaceBinding>();
        this.Normalize();
    }

    public WorldPlaceSaveData Snapshot()
    {
        var copy = new WorldPlaceSaveData();
        copy.ReplaceWith(this);
        return copy;
    }

    private WorldPlaceBinding? FindBinding(string id) =>
        this.Bindings.FirstOrDefault(candidate =>
            string.Equals(candidate.PlaceId, id, StringComparison.OrdinalIgnoreCase));

    private static bool SameLocation(WorldPlaceBinding binding, string location) =>
        string.Equals(binding.LocationUniqueName, (location ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    private static string CleanLine(string? value) =>
        (value ?? "").Replace("\r", "").Replace("\n", "").Trim();

    private static List<string> NormalizeKnowledgeIds(IEnumerable<string>? values) =>
        (values ?? Array.Empty<string>())
            .Select(id => (id ?? "").Trim())
            .Where(id => id.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static List<PlaceTileCoordinate> NormalizeTiles(
        IEnumerable<PlaceTileCoordinate>? values) =>
        (values ?? Array.Empty<PlaceTileCoordinate>())
            .Where(tile => tile.IsValid)
            .Distinct()
            .ToList();

    private static WorldPlaceBinding Clone(WorldPlaceBinding source) => new()
    {
        PlaceId = source.PlaceId,
        DisplayName = source.DisplayName,
        LocationUniqueName = source.LocationUniqueName,
        LocationDisplayName = source.LocationDisplayName,
        ColorId = source.ColorId,
        Areas = source.Areas?.ToList() ?? new List<PlaceTileArea>(),
        Tiles = source.Tiles?.ToList() ?? new List<PlaceTileCoordinate>(),
        KnowledgeEntryIds = source.KnowledgeEntryIds?.ToList() ?? new List<string>(),
        CreatedUtc = source.CreatedUtc,
        UpdatedUtc = source.UpdatedUtc
    };
}

public enum PlaceSaveStatus
{
    Saved = 0,
    Invalid = 1,
    Overlap = 2,
    SaveFailed = 3
}

public sealed class PlaceSaveResult
{
    public PlaceSaveStatus Status { get; init; }
    public WorldPlaceBinding? Binding { get; init; }
}
