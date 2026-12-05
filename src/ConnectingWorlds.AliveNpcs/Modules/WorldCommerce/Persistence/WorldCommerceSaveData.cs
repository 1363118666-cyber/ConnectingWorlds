using System;
using System.Collections.Generic;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

/// <summary>Per-save orders and delivery/refund state for World Commerce.</summary>
public sealed class WorldCommerceSaveData
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; }
    public List<VirtualGiftOrder> Orders { get; set; } = new();
    public Dictionary<string, string> ProductNameOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public void Normalize()
    {
        this.SchemaVersion = CurrentSchemaVersion;
        this.Orders ??= new List<VirtualGiftOrder>();
        var normalizedNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string rawId, string rawName) in this.ProductNameOverrides ?? new Dictionary<string, string>())
        {
            string id = (rawId ?? "").Trim();
            string name = ProductNameRules.Normalize(rawName);
            if (id.Length > 0 && name.Length > 0)
                normalizedNames[id] = name;
        }

        this.ProductNameOverrides = normalizedNames;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = new List<VirtualGiftOrder>();
        foreach (VirtualGiftOrder? order in this.Orders)
        {
            if (order is null)
                continue;

            order.Normalize();
            if (order.OrderId.Length == 0 || !seen.Add(order.OrderId))
                continue;

            normalized.Add(order);
        }

        this.Orders = normalized;
    }
}