using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewValley;

using ConnectingWorlds.AliveNpcs.Shared.Effects;

using ConnectingWorlds.AliveNpcs.Shared.World;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldChannel;

internal sealed class PriceEffectService
{
    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;
    private PriceEffectSaveData State = new();
    private bool SellPatchReady;
    private bool ShopPatchReady;

    public PriceEffectService(IModHelper helper, IMonitor monitor)
    {
        this.Helper = helper;
        this.Monitor = monitor;
    }

    public void Load()
    {
        try
        {
            this.State = this.Helper.Data.ReadSaveData<PriceEffectSaveData>(WorldChannelSaveKeys.PriceEffects) ?? new PriceEffectSaveData();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not read world price effects: {ex.Message}", LogLevel.Error);
            this.State = new PriceEffectSaveData();
        }

        this.State.Normalize();
    }

    public void Save()
    {
        try
        {
            this.State.Normalize();
            this.Helper.Data.WriteSaveData(WorldChannelSaveKeys.PriceEffects, this.State);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not save world price effects: {ex.Message}", LogLevel.Error);
        }
    }

    public void Reset()
    {
        this.State = new PriceEffectSaveData();
    }

    public void SetPatchAvailability(bool sellPatchReady, bool shopPatchReady)
    {
        this.SellPatchReady = sellPatchReady;
        this.ShopPatchReady = shopPatchReady;
    }

    public bool IsKindAvailable(string kind)
    {
        return string.Equals(kind, EconomicEffectKinds.SellBonus, StringComparison.Ordinal)
                ? this.SellPatchReady
                : string.Equals(kind, EconomicEffectKinds.ShopDiscount, StringComparison.Ordinal)
                    && this.ShopPatchReady;
    }

    public void SyncFromFacts(IReadOnlyList<WorldFact> facts)
    {
        foreach (WorldFact fact in facts)
        {
            if (fact.Effect?.IsPrice == true || fact.EconomicImpact is not null)
                this.EnsureFromFact(fact);
        }
    }

    public void EnsureFromFact(WorldFact fact)
    {
        EconomicImpact? source = fact.Effect?.ToEconomicImpact() ?? fact.EconomicImpact;
        if (source is null || string.IsNullOrWhiteSpace(fact.Id))
            return;

        source.Normalize();
        string id = $"price:{fact.Id}";
        this.State.Effects.RemoveAll(effect => string.Equals(effect.Id, id, StringComparison.Ordinal));
        this.State.Effects.Add(new PriceEffect
        {
            Id = id,
            SourceFactId = fact.Id,
            Impact = new EconomicImpact
            {
                EffectId = source.EffectId,
                Kind = source.Kind,
                CategoryGroupId = source.CategoryGroupId,
                CategoryLabel = source.CategoryLabel,
                Multiplier = source.Multiplier,
                StartTotalDay = source.StartTotalDay,
                DurationDays = source.DurationDays,
                EndTotalDay = source.EndTotalDay
            }
        });
        this.State.Normalize();
        this.Save();
    }

    public void PruneExpired(int totalDay)
    {
        int removed = this.State.Effects.RemoveAll(effect => totalDay > effect.Impact.EndTotalDay);
        if (removed > 0)
            this.Save();
    }

    public IReadOnlyList<PriceEffect> GetActiveEffects(int totalDay)
    {
        return this.State.Effects
            .Where(effect => effect.IsActiveOn(totalDay) && this.IsKindAvailable(effect.Impact.Kind))
            .OrderByDescending(effect => effect.Impact.StartTotalDay)
            .ThenBy(effect => effect.Impact.Kind, StringComparer.Ordinal)
            .ToList();
    }

    public int ActiveCount(int totalDay)
    {
        return this.GetActiveEffects(totalDay).Count;
    }

    public double GetSellMultiplier(Item item, int totalDay)
    {
        if (!this.SellPatchReady)
            return 1.0;

        PriceEffect? effect = this.GetActiveEffects(totalDay)
            .Where(effect => effect.Impact.Kind == EconomicEffectKinds.SellBonus)
            .Where(effect => EconomicCategories.Matches(effect.Impact.CategoryGroupId, item))
            .OrderByDescending(effect => effect.Impact.Multiplier)
            .FirstOrDefault();
        return effect?.Impact.Multiplier ?? 1.0;
    }

    public double GetShopMultiplier(Item item, int totalDay)
    {
        if (!this.ShopPatchReady)
            return 1.0;

        PriceEffect? effect = this.GetActiveEffects(totalDay)
            .Where(effect => effect.Impact.Kind == EconomicEffectKinds.ShopDiscount)
            .Where(effect => EconomicCategories.Matches(effect.Impact.CategoryGroupId, item))
            .OrderBy(effect => effect.Impact.Multiplier)
            .FirstOrDefault();
        return effect?.Impact.Multiplier ?? 1.0;
    }
}