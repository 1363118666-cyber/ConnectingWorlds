using System;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class PriceEffect
{
    public string Id { get; set; } = "";
    public string SourceFactId { get; set; } = "";
    public EconomicImpact Impact { get; set; } = new();

    public void Normalize()
    {
        this.Id = (this.Id ?? "").Trim();
        this.SourceFactId = (this.SourceFactId ?? "").Trim();
        this.Impact ??= new EconomicImpact();
        this.Impact.Normalize();
    }

    public bool IsActiveOn(int totalDay)
    {
        return this.Impact.IsActiveOn(totalDay);
    }
}

internal sealed class PriceEffectSaveData
{
    public int SchemaVersion { get; set; } = 1;
    public List<PriceEffect> Effects { get; set; } = new();

    public void Normalize()
    {
        this.Effects ??= new List<PriceEffect>();
        for (int i = this.Effects.Count - 1; i >= 0; i--)
        {
            PriceEffect? effect = this.Effects[i];
            if (effect is null)
            {
                this.Effects.RemoveAt(i);
                continue;
            }

            effect.Normalize();
            if (string.IsNullOrWhiteSpace(effect.Id))
                this.Effects.RemoveAt(i);
        }

        this.SchemaVersion = Math.Max(1, this.SchemaVersion);
    }
}