using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed class WorldMapEditor
{
    private const int UndoLimit = 40;
    private readonly WorldMapDocument document;
    private readonly List<WorldMapDocumentState> undo = new();
    private readonly List<WorldMapDocumentState> redo = new();
    private WorldMapDocumentState? strokeStart;

    public WorldMapEditor(WorldMapDocument document)
    {
        this.document = document ?? throw new ArgumentNullException(nameof(document));
    }

    public bool CanUndo => this.undo.Count > 0;
    public bool CanRedo => this.redo.Count > 0;

    public void BeginStroke() => this.strokeStart ??= this.document.SnapshotState();

    public bool Paint(WorldMapCell cell, string? placeId)
    {
        return this.document.FindPlace(placeId) is not null
            && this.document.TrySetCellOwner(cell, placeId);
    }

    public bool Erase(WorldMapCell cell) => this.document.TrySetCellOwner(cell, null);

    public bool PaintBackground(WorldMapCell cell, string colorId) =>
        this.document.TrySetBackgroundColor(cell, colorId);

    public bool EraseBackground(WorldMapCell cell) =>
        this.document.TrySetBackgroundColor(cell, null);

    public bool PaintDecoration(WorldMapCell cell, WorldMapDecorationKind kind, string colorId) =>
        this.document.TrySetDecoration(cell, new WorldMapDecoration(kind, (colorId ?? "").Trim()));

    public bool EraseDecoration(WorldMapCell cell) =>
        this.document.TrySetDecoration(cell, null);

    public bool Fill(WorldMapCell seed, string? placeId)
    {
        if (this.document.FindPlace(placeId) is null || !this.document.IsInside(seed))
            return false;

        return this.FloodFill(seed, this.document.GetPlaceId, (cell, value) => this.document.TrySetCellOwner(cell, value), placeId?.Trim());
    }

    public bool FillBackground(WorldMapCell seed, string colorId)
    {
        string target = (colorId ?? "").Trim();
        if (!WorldMapPalette.IsValid(target) || !this.document.IsInside(seed))
            return false;

        return this.FloodFill(seed, this.document.GetBackgroundColor, (cell, value) =>
            this.document.TrySetBackgroundColor(cell, value), target);
    }

    public bool FillDecoration(WorldMapCell seed, WorldMapDecorationKind kind, string colorId)
    {
        string targetColor = (colorId ?? "").Trim();
        if (!WorldMapPalette.IsValid(targetColor)
            || !Enum.IsDefined(typeof(WorldMapDecorationKind), kind)
            || !this.document.IsInside(seed))
        {
            return false;
        }

        var target = new WorldMapDecoration(kind, targetColor);
        return this.FloodFill(
            seed,
            this.document.GetDecoration,
            (cell, value) => this.document.TrySetDecoration(cell, value),
            target);
    }

    public bool DeletePlace(string? placeId)
    {
        if (!this.document.DeletePlace(placeId))
            return false;

        this.undo.Clear();
        this.redo.Clear();
        this.strokeStart = null;
        return true;
    }

    public bool EndStroke()
    {
        if (this.strokeStart is null) return false;
        WorldMapDocumentState before = this.strokeStart;
        this.strokeStart = null;
        WorldMapDocumentState after = this.document.SnapshotState();
        if (before.Matches(after)) return false;
        this.undo.Add(before);
        if (this.undo.Count > UndoLimit) this.undo.RemoveAt(0);
        this.redo.Clear();
        return true;
    }

    public bool Undo()
    {
        if (this.undo.Count == 0) return false;
        WorldMapDocumentState current = this.document.SnapshotState();
        WorldMapDocumentState target = this.undo[^1];
        this.undo.RemoveAt(this.undo.Count - 1);
        this.redo.Add(current);
        this.document.RestoreState(target);
        return true;
    }

    public bool Redo()
    {
        if (this.redo.Count == 0) return false;
        WorldMapDocumentState current = this.document.SnapshotState();
        WorldMapDocumentState target = this.redo[^1];
        this.redo.RemoveAt(this.redo.Count - 1);
        this.undo.Add(current);
        if (this.undo.Count > UndoLimit) this.undo.RemoveAt(0);
        this.document.RestoreState(target);
        return true;
    }

    private bool FloodFill<T>(
        WorldMapCell seed,
        Func<WorldMapCell, T> read,
        Func<WorldMapCell, T, bool> write,
        T target)
    {
        T source = read(seed);
        var queue = new Queue<WorldMapCell>();
        var visited = new HashSet<WorldMapCell>();
        queue.Enqueue(seed);
        while (queue.Count > 0)
        {
            WorldMapCell cell = queue.Dequeue();
            if (!visited.Add(cell) || !this.document.IsInside(cell))
                continue;
            if (!EqualityComparer<T>.Default.Equals(read(cell), source))
                continue;
            write(cell, target);
            queue.Enqueue(new WorldMapCell(cell.X - 1, cell.Y));
            queue.Enqueue(new WorldMapCell(cell.X + 1, cell.Y));
            queue.Enqueue(new WorldMapCell(cell.X, cell.Y - 1));
            queue.Enqueue(new WorldMapCell(cell.X, cell.Y + 1));
        }
        return true;
    }
}