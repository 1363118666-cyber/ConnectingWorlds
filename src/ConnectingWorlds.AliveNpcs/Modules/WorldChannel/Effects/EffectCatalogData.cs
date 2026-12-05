using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class WorldEffectCatalogFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<WorldEffectDefinition> Effects { get; set; } = new();
}

internal sealed class WorldEffectDefinition
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string MemoryFact { get; set; } = "";
    public string Description { get; set; } = "";
    public string HandlerId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string CategoryGroupId { get; set; } = "";
    public int ImportanceMin { get; set; } = 1;
    public int ImportanceMax { get; set; } = 5;
    public bool IsFallback { get; set; }
    public List<string> TriggerScenarios { get; set; } = new();
    public List<string> MatchTags { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.DisplayName = (this.DisplayName ?? "").Trim();
        this.MemoryFact = (this.MemoryFact ?? "").Trim();
        this.Description = (this.Description ?? "").Trim();
        this.HandlerId = (this.HandlerId ?? "").Trim();
        this.Kind = (this.Kind ?? "").Trim();
        this.CategoryGroupId = (this.CategoryGroupId ?? "").Trim();
        this.TriggerScenarios = NormalizeList(this.TriggerScenarios);
        this.MatchTags = NormalizeList(this.MatchTags);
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

internal sealed class LocationEffectBindingFile
{
    public int SchemaVersion { get; set; } = 1;
    public List<LocationEffectBinding> Bindings { get; set; } = new();
    public List<GlobalEffectBinding> GlobalBindings { get; set; } = new();
}

internal sealed class LocationEffectBinding
{
    public string Id { get; set; } = "";
    public string EffectId { get; set; } = "";
    public string LocationId { get; set; } = "";
    public List<string> AngleIds { get; set; } = new();
    public string CauseHint { get; set; } = "";
    public List<string> CauseTags { get; set; } = new();
    public List<string> FollowUpTags { get; set; } = new();
    public List<string> InterestTags { get; set; } = new();
    public int Weight { get; set; } = 10;
    public bool SupportsFollowUp { get; set; }
    public bool Enabled { get; set; } = true;

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.EffectId = (this.EffectId ?? "").Trim();
        this.LocationId = (this.LocationId ?? "").Trim();
        this.CauseHint = (this.CauseHint ?? "").Trim();
        this.AngleIds = WorldEffectDefinition.NormalizeList(this.AngleIds);
        this.CauseTags = WorldEffectDefinition.NormalizeList(this.CauseTags);
        this.FollowUpTags = WorldEffectDefinition.NormalizeList(this.FollowUpTags);
        this.InterestTags = WorldEffectDefinition.NormalizeList(this.InterestTags);
    }
}

internal sealed class GlobalEffectBinding
{
    public string Id { get; set; } = "";
    public string EffectId { get; set; } = "";
    public string CauseHint { get; set; } = "";
    public List<string> CauseTags { get; set; } = new();
    public List<string> FollowUpTags { get; set; } = new();
    public List<string> InterestTags { get; set; } = new();
    public int Weight { get; set; } = 1;
    public bool SupportsFollowUp { get; set; }
    public bool Enabled { get; set; } = true;

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.EffectId = (this.EffectId ?? "").Trim();
        this.CauseHint = (this.CauseHint ?? "").Trim();
        this.CauseTags = WorldEffectDefinition.NormalizeList(this.CauseTags);
        this.FollowUpTags = WorldEffectDefinition.NormalizeList(this.FollowUpTags);
        this.InterestTags = WorldEffectDefinition.NormalizeList(this.InterestTags);
    }
}
