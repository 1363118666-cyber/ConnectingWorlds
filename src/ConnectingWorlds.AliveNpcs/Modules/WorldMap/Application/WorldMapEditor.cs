using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldMap;

public sealed class WorldMapEditor
{
    private const int UndoLimit = 40;
    private readonly WorldMapDocument document;
    private readonly List<string?[]> undo = new();
    private readonly List<string?[]> redo = new();
    private string?[]? strokeStart;

    public WorldMapEditor(WorldMapDocument document)
    {
        this.document = document ?? throw new ArgumentNullException(nameof(document));
    }

    public bool CanUndo => this.undo.Count > 0;
    public bool CanRedo => this.redo.Count > 0;

    public void BeginStroke() => this.strokeStart ??= this.document.SnapshotCells();

    public bool Paint(WorldMapCell cell, string? placeId)
    {
        return this.document.FindPlace(placeId) is not null
            && this.document.TrySetCellOwner(cell, placeId);
    }

    public bool Erase(WorldMapCell cell) => this.document.TrySetCellOwner(cell, null);

    public bool Fill(WorldMapCell seed, string? placeId)
    {
        if (this.document.FindPlace(placeId) is null || !this.document.IsInside(seed))
            return false;

        string? sourceOwner = this.document.GetPlaceId(seed);
        string? target = placeId?.Trim();
        var queue = new Queue<WorldMapCell>();
        var visited = new HashSet<WorldMapCell>();
        queue.Enqueue(seed);
        while (queue.Count > 0)
        {
            WorldMapCell cell = queue.Dequeue();
            if (!visited.Add(cell) || !this.document.IsInside(cell))
                continue;
            if (!string.Equals(this.document.GetPlaceId(cell), sourceOwner, StringComparison.Ordinal))
                continue;
            this.document.TrySetCellOwner(cell, target);
            queue.Enqueue(new WorldMapCell(cell.X - 1, cell.Y));
            queue.Enqueue(new WorldMapCell(cell.X + 1, cell.Y));
            queue.Enqueue(new WorldMapCell(cell.X, cell.Y - 1));
            queue.Enqueue(new WorldMapCell(cell.X, cell.Y + 1));
        }
        return true;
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
        string?[] before = this.strokeStart;
        this.strokeStart = null;
        string?[] after = this.document.SnapshotCells();
        if (before.SequenceEqual(after)) return false;
        this.undo.Add(before);
        if (this.undo.Count > UndoLimit) this.undo.RemoveAt(0);
        this.redo.Clear();
        return true;
    }

    public bool Undo()
    {
        if (this.undo.Count == 0) return false;
        string?[] current = this.document.SnapshotCells();
        string?[] target = this.undo[^1];
        this.undo.RemoveAt(this.undo.Count - 1);
        this.redo.Add(current);
        this.document.RestoreCells(target);
        return true;
    }

    public bool Redo()
    {
        if (this.redo.Count == 0) return false;
        string?[] current = this.document.SnapshotCells();
        string?[] target = this.redo[^1];
        this.redo.RemoveAt(this.redo.Count - 1);
        this.undo.Add(current);
        if (this.undo.Count > UndoLimit) this.undo.RemoveAt(0);
        this.document.RestoreCells(target);
        return true;
    }
}