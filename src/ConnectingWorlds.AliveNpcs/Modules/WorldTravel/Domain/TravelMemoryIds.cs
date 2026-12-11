using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelMemoryIds
{
    public static string Trip(string orderId, string npcName) =>
        "world_travel.trip." + Safe(orderId) + "." + Safe(npcName);

    public static string NoShow(string orderId, string npcName) =>
        "world_travel.no_show." + Safe(orderId) + "." + Safe(npcName);

    private static string Safe(string? value)
    {
        string text = (value ?? "").Trim();
        if (text.Length == 0)
            return "unknown";
        var chars = text.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.' ? ch : '_').ToArray();
        return new string(chars);
    }
}