using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class NpcInterestProfile
{
    public string NpcName { get; set; } = "";
    public List<string> InterestTags { get; set; } = new();

    public void Normalize()
    {
        this.NpcName = (this.NpcName ?? "").Trim();
        this.InterestTags ??= new List<string>();
        for (int i = this.InterestTags.Count - 1; i >= 0; i--)
        {
            this.InterestTags[i] = (this.InterestTags[i] ?? "").Trim();
            if (this.InterestTags[i].Length == 0)
                this.InterestTags.RemoveAt(i);
        }
        this.InterestTags = this.InterestTags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
