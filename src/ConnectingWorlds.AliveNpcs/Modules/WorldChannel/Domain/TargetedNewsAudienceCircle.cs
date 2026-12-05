using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TargetedNewsAudienceCircle
{
    public string Id { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public List<string> NpcNames { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.NpcNames = TargetedNewsNpcProfile.NormalizeList(this.NpcNames);
    }
}