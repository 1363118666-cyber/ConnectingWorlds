using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Shared.World;

/// <summary>Per-save storage for the world fact ledger.</summary>
internal sealed class WorldFactSaveData
{
    public int SchemaVersion { get; set; } = 4;
    public List<WorldFact> Facts { get; set; } = new();

    public void Normalize()
    {
        if (this.SchemaVersion < 4)
            this.SchemaVersion = 4;

        this.Facts ??= new List<WorldFact>();

        var byId = new Dictionary<string, WorldFact>(StringComparer.Ordinal);
        foreach (WorldFact fact in this.Facts)
        {
            if (fact is null)
                continue;

            fact.Normalize();
            if (string.IsNullOrWhiteSpace(fact.Id))
                continue;

            byId[fact.Id] = fact;
        }

        this.Facts = byId.Values.ToList();
    }
}