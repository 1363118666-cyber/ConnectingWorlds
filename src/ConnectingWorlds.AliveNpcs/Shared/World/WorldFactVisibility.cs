using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Shared.World;

/// <summary>Controls whether a fact may enter public NPC context.</summary>
internal enum WorldFactVisibility
{
    Public = 0,
    ProgramOnly = 1
}

internal static class WorldFactVisibilityPolicy
{
    public static bool IsPublic(WorldFact fact)
    {
        return fact is not null && fact.Visibility == WorldFactVisibility.Public;
    }

    public static IEnumerable<WorldFact> PublicOnly(IEnumerable<WorldFact> facts)
    {
        return (facts ?? Enumerable.Empty<WorldFact>()).Where(IsPublic);
    }

    public static WorldFactVisibility Normalize(WorldFactVisibility visibility)
    {
        return visibility == WorldFactVisibility.ProgramOnly
            ? WorldFactVisibility.ProgramOnly
            : WorldFactVisibility.Public;
    }
}