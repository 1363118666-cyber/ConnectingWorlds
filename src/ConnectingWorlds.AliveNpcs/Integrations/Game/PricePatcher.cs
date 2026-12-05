using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using ConnectingWorlds.AliveNpcs.Modules.WorldChannel;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewObject = StardewValley.Object;

namespace ConnectingWorlds.AliveNpcs.Integrations.Game;

internal static class PricePatcher
{
    private static readonly ConditionalWeakTable<ShopMenu, Dictionary<Item, int>> OriginalShopPrices = new();
    private static readonly HashSet<string> LoggedErrors = new(StringComparer.Ordinal);

    private static PriceEffectService? Effects;
    private static IMonitor? Monitor;

    public static (bool SellReady, bool ShopReady) Apply(
        Harmony harmony,
        PriceEffectService effects,
        IMonitor monitor)
    {
        Effects = effects;
        Monitor = monitor;
        bool sellReady = TryPatchSellPrices(harmony);
        bool shopReady = TryPatchShopPrices(harmony);
        effects.SetPatchAvailability(sellReady, shopReady);
        return (sellReady, shopReady);
    }

    private static bool TryPatchSellPrices(Harmony harmony)
    {
        try
        {
            MethodInfo? target = AccessTools.Method(
                typeof(StardewObject),
                nameof(StardewObject.sellToStorePrice),
                new[] { typeof(long) });
            if (target is null)
                return false;

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(typeof(PricePatcher), nameof(SellToStorePricePostfix)));
            return true;
        }
        catch (Exception ex)
        {
            Monitor?.Log($"Could not patch sell prices: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    private static bool TryPatchShopPrices(Harmony harmony)
    {
        try
        {
            ConstructorInfo[] constructors = AccessTools.GetDeclaredConstructors(typeof(ShopMenu)).ToArray();
            if (constructors.Length == 0)
                return false;

            foreach (ConstructorInfo constructor in constructors)
            {
                harmony.Patch(
                    constructor,
                    postfix: new HarmonyMethod(typeof(PricePatcher), nameof(ShopMenuPostfix)));
            }

            return true;
        }
        catch (Exception ex)
        {
            Monitor?.Log($"Could not patch shop prices: {ex.Message}", LogLevel.Error);
            return false;
        }
    }

    private static void SellToStorePricePostfix(StardewObject __instance, ref int __result)
    {
        try
        {
            if (!Context.IsWorldReady || __result <= 0 || Effects is null)
                return;

            double multiplier = Effects.GetSellMultiplier(__instance, (int)Game1.stats.DaysPlayed);
            __result = PriceMath.Apply(__result, multiplier);
        }
        catch (Exception ex)
        {
            LogOnce("sell", ex);
        }
    }

    private static void ShopMenuPostfix(ShopMenu __instance)
    {
        try
        {
            if (!Context.IsWorldReady || Effects is null || __instance.currency != 0)
                return;

            Dictionary<Item, int> originals = OriginalShopPrices.GetOrCreateValue(__instance);
            foreach ((ISalable salable, ItemStockInformation stock) in __instance.itemPriceAndStock.ToList())
            {
                if (salable is not Item item || stock.Price <= 0 || stock.TradeItem is not null)
                    continue;

                if (!originals.TryGetValue(item, out int originalPrice))
                {
                    originalPrice = stock.Price;
                    originals[item] = originalPrice;
                }

                double multiplier = Effects.GetShopMultiplier(item, (int)Game1.stats.DaysPlayed);
                if (multiplier < 1.0)
                    stock.Price = PriceMath.Apply(originalPrice, multiplier);
            }
        }
        catch (Exception ex)
        {
            LogOnce("shop", ex);
        }
    }

    private static void LogOnce(string area, Exception ex)
    {
        if (Monitor is null || !LoggedErrors.Add(area))
            return;

        Monitor.Log($"Price patch failed in {area}; original prices are being kept. {ex.Message}", LogLevel.Error);
    }
}