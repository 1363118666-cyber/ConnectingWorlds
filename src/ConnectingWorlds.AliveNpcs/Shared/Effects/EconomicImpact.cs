using System;

namespace ConnectingWorlds.AliveNpcs.Shared.Effects;

internal sealed class EconomicImpact
{
    public string EffectId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string CategoryGroupId { get; set; } = "";
    public string CategoryLabel { get; set; } = "";
    public double Multiplier { get; set; } = 1.0;
    public int StartTotalDay { get; set; }
    public int DurationDays { get; set; } = 1;
    public int EndTotalDay { get; set; }

    public void Normalize()
    {
        this.EffectId = (this.EffectId ?? "").Trim();
        this.Kind = (this.Kind ?? "").Trim();
        this.CategoryGroupId = (this.CategoryGroupId ?? "").Trim();
        this.CategoryLabel = (this.CategoryLabel ?? "").Trim();
        this.Multiplier = Math.Clamp(this.Multiplier, 0.10, 5.00);
        this.DurationDays = Math.Clamp(this.DurationDays, 1, 30);
        this.EndTotalDay = this.StartTotalDay + this.DurationDays - 1;
    }

    public bool IsActiveOn(int totalDay)
    {
        return totalDay >= this.StartTotalDay && totalDay <= this.EndTotalDay;
    }

    public int RemainingDays(int totalDay)
    {
        return this.IsActiveOn(totalDay) ? this.EndTotalDay - totalDay + 1 : 0;
    }
}