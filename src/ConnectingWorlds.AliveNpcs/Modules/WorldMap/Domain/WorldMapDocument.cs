using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed class WorldMapDocument
{
    public const int DefaultWidth = 64;
    public const int DefaultHeight = 48;
    public const int MaxPlaces = 24;

    private readonly List<WorldMapPlace> places = new();
    private readonly string?[] cells;

    private WorldMapDocument(int width, int height)
    {
        this.Width = width;
        this.Height = height;
        this.cells = new string?[checked(width * height)];
    }

    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<WorldMapPlace> Places => this.places;

    public static WorldMapDocument CreateEmpty() => new(DefaultWidth, DefaultHeight);

    public bool IsInside(WorldMapCell cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.X < this.Width && cell.Y < this.Height;

    public WorldMapPlace? FindPlace(string? placeId)
    {
        string id = (placeId ?? "").Trim();
        return id.Length == 0 ? null : this.places.FirstOrDefault(place =>
            string.Equals(place.PlaceId, id, StringComparison.Ordinal));
    }

    public string? GetPlaceId(WorldMapCell cell) =>
        this.IsInside(cell) ? this.cells[this.Index(cell)] : null;

    public bool TryCreatePlace(string displayName, string colorId, Func<string> newPlaceId,
        out WorldMapPlace? place, out WorldMapPlaceError error)
    {
        place = null;
        error = this.ValidateNewPlace(displayName, colorId);
        if (error != WorldMapPlaceError.None)
            return false;

        string id = (newPlaceId?.Invoke() ?? "").Trim();
        if (id.Length == 0) { error = WorldMapPlaceError.InvalidPlaceId; return false; }
        if (this.FindPlace(id) is not null) { error = WorldMapPlaceError.DuplicatePlaceId; return false; }

        place = new WorldMapPlace
        {
            PlaceId = id,
            DisplayName = NormalizeName(displayName),
            ColorId = (colorId ?? "").Trim(),
            KnowledgeId = ""
        };
        this.places.Add(place);
        error = WorldMapPlaceError.None;
        return true;
    }

    public bool TryRenamePlace(string? placeId, string? displayName, out WorldMapPlaceError error)
    {
        WorldMapPlace? place = this.FindPlace(placeId);
        if (place is null) { error = WorldMapPlaceError.NotFound; return false; }
        string name = NormalizeName(displayName);
        error = this.ValidateName(name, place);
        if (error != WorldMapPlaceError.None)
            return false;
        place.DisplayName = name;
        return true;
    }

    public bool TryRecolorPlace(string? placeId, string? colorId, out WorldMapPlaceError error)
    {
        WorldMapPlace? place = this.FindPlace(placeId);
        if (place is null) { error = WorldMapPlaceError.NotFound; return false; }
        string target = (colorId ?? "").Trim();
        if (!WorldMapPalette.IsValid(target)) { error = WorldMapPlaceError.InvalidColor; return false; }
        if (this.places.Any(other => !ReferenceEquals(other, place)
            && string.Equals(other.ColorId, target, StringComparison.Ordinal)))
        {
            error = WorldMapPlaceError.ColorInUse;
            return false;
        }
        place.ColorId = target;
        error = WorldMapPlaceError.None;
        return true;
    }

    public bool DeletePlace(string? placeId)
    {
        WorldMapPlace? place = this.FindPlace(placeId);
        if (place is null) return false;
        this.places.Remove(place);
        for (int index = 0; index < this.cells.Length; index++)
        {
            if (string.Equals(this.cells[index], place.PlaceId, StringComparison.Ordinal))
                this.cells[index] = null;
        }
        return true;
    }

    internal bool TrySetCellOwner(WorldMapCell cell, string? placeId)
    {
        if (!this.IsInside(cell)) return false;
        string? owner = string.IsNullOrWhiteSpace(placeId) ? null : placeId.Trim();
        if (owner is not null && this.FindPlace(owner) is null) return false;
        this.cells[this.Index(cell)] = owner;
        return true;
    }

    internal string?[] SnapshotCells() => (string?[])this.cells.Clone();

    internal void RestoreCells(IReadOnlyList<string?> snapshot)
    {
        if (snapshot.Count != this.cells.Length) return;
        for (int index = 0; index < this.cells.Length; index++)
            this.cells[index] = snapshot[index];
    }

    internal bool TryRestorePlace(WorldMapPlace? source, out WorldMapPlaceError error)
    {
        if (source is null) { error = WorldMapPlaceError.InvalidPlaceId; return false; }
        string id = (source.PlaceId ?? "").Trim();
        string name = NormalizeName(source.DisplayName);
        string color = (source.ColorId ?? "").Trim();
        if (id.Length == 0 || this.FindPlace(id) is not null)
        {
            error = WorldMapPlaceError.InvalidPlaceId;
            return false;
        }
        WorldMapPlaceError nameError = this.ValidateName(name, null);
        if (nameError != WorldMapPlaceError.None) { error = nameError; return false; }
        if (!WorldMapPalette.IsValid(color)
            || this.places.Any(place => string.Equals(place.ColorId, color, StringComparison.Ordinal)))
        {
            error = WorldMapPlaceError.InvalidColor;
            return false;
        }
        if (this.places.Count >= MaxPlaces) { error = WorldMapPlaceError.PlaceLimit; return false; }
        this.places.Add(new WorldMapPlace
        {
            PlaceId = id,
            DisplayName = name,
            ColorId = color,
            KnowledgeId = (source.KnowledgeId ?? "").Trim()
        });
        error = WorldMapPlaceError.None;
        return true;
    }

    private WorldMapPlaceError ValidateNewPlace(string? displayName, string? colorId)
    {
        if (this.places.Count >= MaxPlaces) return WorldMapPlaceError.PlaceLimit;
        WorldMapPlaceError name = this.ValidateName(NormalizeName(displayName), null);
        if (name != WorldMapPlaceError.None) return name;
        string color = (colorId ?? "").Trim();
        if (!WorldMapPalette.IsValid(color)) return WorldMapPlaceError.InvalidColor;
        if (this.places.Any(place => string.Equals(place.ColorId, color, StringComparison.Ordinal)))
            return WorldMapPlaceError.ColorInUse;
        return WorldMapPlaceError.None;
    }

    private WorldMapPlaceError ValidateName(string name, WorldMapPlace? except)
    {
        if (name.Length == 0) return WorldMapPlaceError.InvalidName;
        if (StringInfo.ParseCombiningCharacters(name).Length > WorldMapPlace.MaxDisplayNameLength)
            return WorldMapPlaceError.NameTooLong;
        if (this.places.Any(place => !ReferenceEquals(place, except)
            && string.Equals(place.DisplayName, name, StringComparison.OrdinalIgnoreCase)))
        {
            return WorldMapPlaceError.DuplicateName;
        }
        return WorldMapPlaceError.None;
    }

    private static string NormalizeName(string? value) => (value ?? "").Trim();

    private int Index(WorldMapCell cell) => cell.Y * this.Width + cell.X;
}