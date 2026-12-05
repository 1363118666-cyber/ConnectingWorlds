using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>One language layer for world-channel long content.</summary>
internal sealed class WorldChannelContentFile
{
    public int SchemaVersion { get; set; } = 1;
    public Dictionary<string, WorldLocationContent> Locations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorldEffectContent> Effects { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorldBindingContent> Bindings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorldBindingContent> GlobalBindings { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> CategoryLabels { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public TargetedNewsContent TargetedNews { get; set; } = new();
}

internal sealed class WorldLocationContent
{
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Tone { get; set; } = "";
    public string Background { get; set; } = "";
    public Dictionary<string, WorldLandmarkContent> Landmarks { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorldGroupContent> Groups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, WorldNewsAngleContent> NewsAngles { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Constraints { get; set; } = new();
}

internal sealed class WorldLandmarkContent
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}

internal sealed class WorldGroupContent
{
    public string Name { get; set; } = "";
    public List<string> Interests { get; set; } = new();
}

internal sealed class WorldNewsAngleContent
{
    public string Description { get; set; } = "";
    public List<string> Examples { get; set; } = new();
}

internal sealed class WorldEffectContent
{
    public string DisplayName { get; set; } = "";
    public string MemoryFact { get; set; } = "";
    public string Description { get; set; } = "";
    public List<string> TriggerScenarios { get; set; } = new();
}

internal sealed class WorldBindingContent
{
    public string CauseHint { get; set; } = "";
}

internal sealed class TargetedNewsContent
{
    public Dictionary<string, string> Templates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> InterestLabels { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
