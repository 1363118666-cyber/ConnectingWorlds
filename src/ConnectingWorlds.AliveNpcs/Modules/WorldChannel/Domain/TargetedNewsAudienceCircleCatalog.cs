using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TargetedNewsAudienceCircleFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<TargetedNewsAudienceCircle> Circles { get; set; } = new();
}

internal sealed class TargetedNewsAudienceCircleCatalog
{
    private TargetedNewsAudienceCircleCatalog(IReadOnlyList<TargetedNewsAudienceCircle> circles)
    {
        this.Circles = circles;
    }

    public IReadOnlyList<TargetedNewsAudienceCircle> Circles { get; }

    public static TargetedNewsAudienceCircleCatalog FromCircles(IEnumerable<TargetedNewsAudienceCircle>? circles)
    {
        List<TargetedNewsAudienceCircle> normalized = (circles ?? Enumerable.Empty<TargetedNewsAudienceCircle>())
            .Where(circle => circle is not null)
            .Select(circle =>
            {
                circle.Normalize();
                return circle;
            })
            .Where(circle => circle.Id.Length > 0 && circle.NpcNames.Count > 0)
            .GroupBy(circle => circle.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(circle => circle.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return new TargetedNewsAudienceCircleCatalog(normalized);
    }
}