using System;
using System.Globalization;
using System.Linq;
using StardewModdingAPI;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

internal static class WorldCommerceDebugCommands
{
    public static void Register(IModHelper helper, IMonitor monitor, WorldCommerceModule module)
    {
        helper.ConsoleCommands.Add(
            "cw_shop_status",
            "Show World Commerce framework status.",
            (_, _) => PrintStatus(monitor, module));

        helper.ConsoleCommands.Add(
            "cw_shop_orders",
            "List World Commerce orders. Usage: cw_shop_orders [count]",
            (_, args) => PrintOrders(monitor, module, args));
    }

    private static void PrintStatus(IMonitor monitor, WorldCommerceModule module)
    {
        if (!module.IsSaveLoaded)
        {
            monitor.Log("World Commerce: load a save first.", LogLevel.Warn);
            return;
        }

        monitor.Log(
            $"World Commerce: products={module.Catalog.Products.Count}, orders={module.GetOrders().Count}, wallet={module.WalletMoney}, knowledge={module.IsKnowledgeAvailable}, targetedMemory={module.IsTargetedMemoryAvailable}, locale={module.Locale}.",
            LogLevel.Info);
    }

    private static void PrintOrders(IMonitor monitor, WorldCommerceModule module, string[] args)
    {
        if (!module.IsSaveLoaded)
        {
            monitor.Log("World Commerce: load a save first.", LogLevel.Warn);
            return;
        }

        int count = 10;
        if (args.Length > 0
            && (!int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out count)
                || count <= 0))
        {
            monitor.Log("Usage: cw_shop_orders [count]", LogLevel.Warn);
            return;
        }

        var orders = module.GetOrders().Take(count).ToArray();
        if (orders.Length == 0)
        {
            monitor.Log("World Commerce: no orders.", LogLevel.Info);
            return;
        }

        foreach (VirtualGiftOrder order in orders)
        {
            monitor.Log(
                $"  {order.OrderId}: {order.ProductNameSnapshot} -> {order.RecipientNpcName}, {order.Status}, price={order.PricePaid}, attempts={order.AttemptCount}, refund={order.RefundApplied}, failure={order.FailureSummary}",
                LogLevel.Info);
        }
    }
}