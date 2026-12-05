using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class WorldEffectBranch
{
    public string Id { get; set; } = "";
    public string HandlerId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string CategoryGroupId { get; set; } = "";
    public string CauseHint { get; set; } = "";
    public string MemoryFact { get; set; } = "";
    public List<string> LocationIds { get; set; } = new();
    public List<string> AngleIds { get; set; } = new();
    public List<string> CauseTags { get; set; } = new();
    public List<string> FollowUpTags { get; set; } = new();
    public List<string> InterestTags { get; set; } = new();
    public int ImportanceMin { get; set; } = 1;
    public int ImportanceMax { get; set; } = 5;
    public int Weight { get; set; } = 10;
    public bool SupportsFollowUp { get; set; }
    public bool IsFallback { get; set; }

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.HandlerId = (this.HandlerId ?? "").Trim();
        this.Kind = (this.Kind ?? "").Trim();
        this.CategoryGroupId = (this.CategoryGroupId ?? "").Trim();
        this.CauseHint = (this.CauseHint ?? "").Trim();
        this.MemoryFact = (this.MemoryFact ?? "").Trim();
        this.ImportanceMin = Math.Clamp(this.ImportanceMin, 1, 5);
        this.ImportanceMax = Math.Clamp(this.ImportanceMax, 1, 5);
        if (this.ImportanceMax < this.ImportanceMin)
            this.ImportanceMax = this.ImportanceMin;
        this.Weight = Math.Max(1, this.Weight);
        this.LocationIds = NormalizeList(this.LocationIds);
        this.AngleIds = NormalizeList(this.AngleIds);
        this.CauseTags = NormalizeList(this.CauseTags);
        this.FollowUpTags = NormalizeList(this.FollowUpTags);
        this.InterestTags = NormalizeList(this.InterestTags);
    }

    public bool MatchesLocation(string locationId)
    {
        return this.LocationIds.Count == 0
            || this.LocationIds.Contains(locationId, StringComparer.OrdinalIgnoreCase);
    }

    public bool MatchesImportance(int importance)
    {
        return importance >= this.ImportanceMin && importance <= this.ImportanceMax;
    }

    public bool MatchesFollowUp(IEnumerable<string>? parentTags)
    {
        if (parentTags is null)
            return true;
        if (!this.SupportsFollowUp)
            return false;
        return this.FollowUpTags.Count == 0
            || parentTags.Any(tag => this.FollowUpTags.Contains(tag, StringComparer.OrdinalIgnoreCase));
    }

    private static List<string> NormalizeList(List<string>? values)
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
