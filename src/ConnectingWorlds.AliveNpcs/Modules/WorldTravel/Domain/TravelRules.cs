using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelOrderConflict
{
    None = 0,
    DuplicateDeparture = 1,
    TooManyIncomplete = 2
}

public static class TravelRules
{
    public const int MaxCompanions = 2;
    public const int MaxIncompleteTickets = 3;
    public const int MaxTicketPrice = 1_000_000;
    public const int EarliestDepartureTime = 600;
    public const int LatestDepartureTime = 1200;

    public static IReadOnlyList<string> NormalizeCompanions(IEnumerable<string>? names)
    {
        return (names ?? Array.Empty<string>())
            .Select(name => (name ?? "").Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxCompanions)
            .ToList();
    }

    public static bool IsValidPrice(int price) => price is >= 0 and <= MaxTicketPrice;

    public static bool IsValidDepartureTime(int time)
    {
        return time is >= EarliestDepartureTime and <= LatestDepartureTime
            && time % 100 < 60;
    }

    public static bool IsIncomplete(TravelOrderStatus status) =>
        status is TravelOrderStatus.Scheduled
            or TravelOrderStatus.WaitingForDeparture
            or TravelOrderStatus.Active
            or TravelOrderStatus.ReturnPending;

    public static bool TryFindConflict(
        IEnumerable<TravelOrder>? orders,
        int departureDay,
        int departureTime,
        out TravelOrderConflict conflict)
    {
        List<TravelOrder> incomplete = (orders ?? Array.Empty<TravelOrder>())
            .Where(order => order is not null && IsIncomplete(order.Status))
            .ToList();

        if (incomplete.Any(order => order.DepartureDay == departureDay && order.DepartureTime == departureTime))
        {
            conflict = TravelOrderConflict.DuplicateDeparture;
            return true;
        }

        if (incomplete.Count >= MaxIncompleteTickets)
        {
            conflict = TravelOrderConflict.TooManyIncomplete;
            return true;
        }

        conflict = TravelOrderConflict.None;
        return false;
    }

    public static bool IsValidOrderId(string? orderId)
    {
        string value = (orderId ?? "").Trim();
        if (value.Length is < 1 or > 80)
            return false;
        return value.All(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.');
    }
}