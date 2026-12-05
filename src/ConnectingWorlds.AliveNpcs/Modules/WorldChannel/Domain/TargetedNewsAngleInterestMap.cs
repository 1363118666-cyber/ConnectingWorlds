using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TargetedNewsAngleInterestFile
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, List<string>> Angles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal sealed class TargetedNewsAngleInterestCatalog
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> angles;

    private TargetedNewsAngleInterestCatalog(IReadOnlyDictionary<string, IReadOnlyList<string>> angles)
    {
        this.angles = angles;
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Angles => this.angles;

    public IReadOnlyList<string> Get(string? angleId)
    {
        string id = (angleId ?? "").Trim();
        return id.Length > 0 && this.angles.TryGetValue(id, out IReadOnlyList<string>? tags)
            ? tags
            : Array.Empty<string>();
    }

    public static TargetedNewsAngleInterestCatalog FromMap(IReadOnlyDictionary<string, List<string>>? source)
    {
        var normalized = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, List<string> values) in source ?? new Dictionary<string, List<string>>())
        {
            string id = (key ?? "").Trim();
            if (id.Length == 0)
                continue;

            normalized[id] = TargetedNewsNpcProfile.NormalizeList(values);
        }

        return new TargetedNewsAngleInterestCatalog(normalized);
    }
}