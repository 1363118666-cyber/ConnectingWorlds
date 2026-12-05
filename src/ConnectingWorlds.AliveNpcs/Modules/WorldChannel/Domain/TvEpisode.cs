using System;
using System.Collections.Generic;
using System.Linq;

using ConnectingWorlds.AliveNpcs.Shared.Effects;
using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

/// <summary>One cached World News episode.</summary>
internal sealed class TvEpisode
{
    public string Id { get; set; } = "";
    public WorldFactVisibility Visibility { get; set; } = WorldFactVisibility.Public;
    public NewsReach Reach { get; set; } = NewsReach.Public;
    public NewsLayout Layout { get; set; } = NewsLayout.Standard;
    public string ProgramId { get; set; } = "world_news";
    public string LocationId { get; set; } = "";
    public string LocationName { get; set; } = "";
    public int Year { get; set; }
    public string Season { get; set; } = "";
    public int Day { get; set; }
    public string Title { get; set; } = "";
    public string Headline { get; set; } = "";
    public string Body { get; set; } = "";
    public string Source { get; set; } = "Fallback";
    public string AngleId { get; set; } = "";
    public List<string> AngleTags { get; set; } = new();
    public int Importance { get; set; } = 2;
    public string ParentFactId { get; set; } = "";
    public string ChainId { get; set; } = "";
    public int ChainDepth { get; set; }
    public string LinkType { get; set; } = "";
    public bool Seen { get; set; }
    public WorldEffectPlan? Effect { get; set; }
    public string SpotlightNpcName { get; set; } = "";
    public List<string> SpotlightInterestTags { get; set; } = new();
    public EconomicImpact? EconomicImpact { get; set; }
    public string EffectMemoryFact { get; set; } = "";
    public TargetedNewsAudiencePlan? TargetedAudience { get; set; }

    public bool MarkSeen()
    {
        if (this.Seen)
            return false;

        this.Seen = true;
        return true;
    }

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.Reach = NewsDistributionPolicy.Normalize(this.Reach);
        this.Layout = NewsDistributionPolicy.Normalize(this.Layout);
        this.Visibility = WorldFactVisibilityPolicy.Normalize(this.Visibility);
        this.EffectMemoryFact = (this.EffectMemoryFact ?? "").Trim();
        this.TargetedAudience?.Normalize();
        if (this.TargetedAudience is { Recipients.Count: > 0 })
        {
            this.Reach = NewsReach.Targeted;
            this.Layout = NewsLayout.Standard;
            this.Visibility = WorldFactVisibility.ProgramOnly;
        }
        else
        {
            this.TargetedAudience = null;
            if (this.Reach == NewsReach.Targeted)
                this.Reach = NewsReach.Public;
            this.Visibility = WorldFactVisibility.Public;
        }
        this.ProgramId = string.IsNullOrWhiteSpace(this.ProgramId) ? "world_news" : this.ProgramId.Trim();
        this.LocationId = (this.LocationId ?? "").Trim();
        this.LocationName = (this.LocationName ?? "").Trim();
        this.Season = (this.Season ?? "").Trim();
        this.Title = (this.Title ?? "").Trim();
        this.Headline = (this.Headline ?? "").Trim();
        this.Body = (this.Body ?? "").Trim();
        this.Source = this.Source == "Ai" ? "Ai" : "Fallback";
        this.AngleId = (this.AngleId ?? "").Trim();
        this.AngleTags = NormalizeList(this.AngleTags);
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
        this.EconomicImpact ??= this.Effect?.ToEconomicImpact();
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