using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

/// <summary>Tracks the open state, selected row and scroll window of the place-category dropdown.</summary>
public sealed class PlaceCategoryPicker
{
    public bool IsOpen { get; private set; }
    public int SelectedIndex { get; private set; }
    public int ScrollOffset { get; private set; }

    public void Initialize(int categoryCount)
    {
        this.IsOpen = false;
        this.SelectedIndex = categoryCount > 0 ? Math.Clamp(this.SelectedIndex, 0, categoryCount - 1) : 0;
        this.ScrollOffset = 0;
    }

    public void Toggle(int categoryCount, int visibleRows)
    {
        if (categoryCount <= 0)
        {
            this.IsOpen = false;
            this.ScrollOffset = 0;
            return;
        }
        if (this.IsOpen)
        {
            this.IsOpen = false;
            return;
        }

        this.IsOpen = true;
        int visible = Math.Max(1, visibleRows);
        int maxOffset = Math.Max(0, categoryCount - visible);
        if (this.SelectedIndex < this.ScrollOffset)
            this.ScrollOffset = this.SelectedIndex;
        else if (this.SelectedIndex >= this.ScrollOffset + visible)
            this.ScrollOffset = this.SelectedIndex - visible + 1;
        this.ScrollOffset = Math.Clamp(this.ScrollOffset, 0, maxOffset);
    }

    public void Close() => this.IsOpen = false;

    public bool Select(int index, int categoryCount)
    {
        if (index < 0 || index >= categoryCount)
            return false;
        this.SelectedIndex = index;
        this.IsOpen = false;
        return true;
    }

    public void Scroll(int delta, int categoryCount, int visibleRows)
    {
        if (categoryCount <= 0)
        {
            this.ScrollOffset = 0;
            return;
        }
        int maxOffset = Math.Max(0, categoryCount - Math.Max(1, visibleRows));
        this.ScrollOffset = Math.Clamp(this.ScrollOffset + delta, 0, maxOffset);
    }

    public int VisibleOffset(int categoryCount, int visibleRows)
    {
        int maxOffset = Math.Max(0, categoryCount - Math.Max(1, visibleRows));
        this.ScrollOffset = Math.Clamp(this.ScrollOffset, 0, maxOffset);
        return this.ScrollOffset;
    }
}
