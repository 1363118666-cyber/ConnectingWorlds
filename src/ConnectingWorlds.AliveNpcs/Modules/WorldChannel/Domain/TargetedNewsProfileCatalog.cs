using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class TargetedNewsProfileFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<TargetedNewsNpcProfile> Profiles { get; set; } = new();
}

internal sealed class TargetedNewsProfileCatalog
{
    private TargetedNewsProfileCatalog(IReadOnlyList<TargetedNewsNpcProfile> profiles)
    {
        this.Profiles = profiles;
    }

    public IReadOnlyList<TargetedNewsNpcProfile> Profiles { get; }

    public static TargetedNewsProfileCatalog FromProfiles(IEnumerable<TargetedNewsNpcProfile>? profiles)
    {
        List<TargetedNewsNpcProfile> normalized = (profiles ?? Enumerable.Empty<TargetedNewsNpcProfile>())
            .Where(profile => profile is not null)
            .Select(profile =>
            {
                profile.Normalize();
                return profile;
            })
            .Where(profile => profile.NpcName.Length > 0)
            .GroupBy(profile => profile.NpcName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(profile => profile.NpcName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return new TargetedNewsProfileCatalog(normalized);
    }
}