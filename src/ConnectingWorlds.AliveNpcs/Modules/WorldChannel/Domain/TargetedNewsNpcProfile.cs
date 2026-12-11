using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TargetedNewsNpcProfile
{
    public string NpcName { get; set; } = "";
    public string PrimaryCircleId { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool CanReceivePrivateMemory { get; set; } = true;
    public bool CanAnchor { get; set; } = true;
    public List<string> InterestTags { get; set; } = new();
    public List<string> AffinityLocationIds { get; set; } = new();

    public void Normalize()
    {
        this.NpcName = (this.NpcName ?? "").Trim();
        this.PrimaryCircleId = (this.PrimaryCircleId ?? "").Trim();
        this.InterestTags = NormalizeList(this.InterestTags);
        this.AffinityLocationIds = NormalizeList(this.AffinityLocationIds);
    }

    internal static List<string> NormalizeList(List<string>? values)
    {
        values ??= new List<string>();
        for (int i = values.Count - 1; i >= 0; i--)
        {
            values[i] = (values[i] ?? "").Trim();
            if (values[i].Length == 0)
                values.RemoveAt(i);
        }

        return values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}