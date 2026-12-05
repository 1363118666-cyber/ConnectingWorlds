using System;
using System.Collections.Generic;
using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Shared.World;

/// <summary>One structured fact about the outside world.</summary>
internal sealed class WorldFact
{
    public string Id { get; set; } = "";
    public WorldFactVisibility Visibility { get; set; } = WorldFactVisibility.Public;
    public string SourceType { get; set; } = "";
    public string SourceId { get; set; } = "";
    public string LocationId { get; set; } = "";
    public string LocationName { get; set; } = "";
    public int Year { get; set; }
    public string Season { get; set; } = "";
    public int Day { get; set; }
    public string Title { get; set; } = "";
    public string Headline { get; set; } = "";
    public string Summary { get; set; } = "";
    public string AngleId { get; set; } = "";
    public int Importance { get; set; } = 1;
    public List<string> Tags { get; set; } = new();
    public string ParentFactId { get; set; } = "";
    public string ChainId { get; set; } = "";
    public int ChainDepth { get; set; }
    public string LinkType { get; set; } = "";
    public WorldEffectPlan? Effect { get; set; }
    public string SpotlightNpcName { get; set; } = "";
    public List<string> SpotlightInterestTags { get; set; } = new();
    public EconomicImpact? EconomicImpact { get; set; }

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Visibility = WorldFactVisibilityPolicy.Normalize(this.Visibility);
        this.SourceType = (this.SourceType ?? "").Trim();
        this.SourceId = (this.SourceId ?? "").Trim();
        this.LocationId = (this.LocationId ?? "").Trim();
        this.LocationName = (this.LocationName ?? "").Trim();
        this.Season = (this.Season ?? "").Trim();
        this.Title = (this.Title ?? "").Trim();
        this.Headline = (this.Headline ?? "").Trim();
        this.Summary = (this.Summary ?? "").Trim();
        this.AngleId = (this.AngleId ?? "").Trim();
        this.Importance = Math.Clamp(this.Importance, 1, 5);
        this.ParentFactId = (this.ParentFactId ?? "").Trim();
        this.ChainId = (this.ChainId ?? "").Trim();
        this.ChainDepth = Math.Max(0, this.ChainDepth);
        this.LinkType = (this.LinkType ?? "").Trim();
        this.SpotlightNpcName = (this.SpotlightNpcName ?? "").Trim();
        this.SpotlightInterestTags = NormalizeList(this.SpotlightInterestTags);
        this.EconomicImpact?.Normalize();
        this.Effect ??= WorldEffectPlan.FromEconomicImpact(this.EconomicImpact);
        this.Effect?.Normalize();
        if (IsRetiredEffect(this.Effect))
            this.Effect = null;
        this.EconomicImpact ??= this.Effect?.ToEconomicImpact();

        this.Tags ??= new List<string>();
        for (int i = this.Tags.Count - 1; i >= 0; i--)
        {
            this.Tags[i] = (this.Tags[i] ?? "").Trim();
            if (this.Tags[i].Length == 0)
                this.Tags.RemoveAt(i);
        }
    }

    private static bool IsRetiredEffect(WorldEffectPlan? effect)
    {
        return string.Equals(effect?.HandlerId, "attention", StringComparison.OrdinalIgnoreCase)
            || string.Equals(effect?.Kind, "Attention", StringComparison.OrdinalIgnoreCase);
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
