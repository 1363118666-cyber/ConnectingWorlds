using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelActivationRules
{
    public static void RescheduleToNextDay(TravelOrder? order, int day)
    {
        RescheduleToNextAvailableDay(order, null, day);
    }

    public static bool RescheduleToNextAvailableDay(
        TravelOrder? order,
        IEnumerable<TravelOrder>? orders,
        int day)
    {
        if (order is null)
            return false;

        var occupied = new HashSet<(int Day, int Time)>(
            (orders ?? Array.Empty<TravelOrder>())
                .Where(candidate => candidate is not null
                    && !ReferenceEquals(candidate, order)
                    && TravelRules.IsIncomplete(candidate.Status))
                .Select(candidate => (candidate.DepartureDay, candidate.DepartureTime)));
        int candidateDay = Math.Max(0, day) + 1;
        while (occupied.Contains((candidateDay, order.DepartureTime)))
            candidateDay++;

        order.DepartureDay = candidateDay;
        order.RescheduleCount = Math.Max(0, order.RescheduleCount) + 1;
        return true;
    }

    public static int RescheduleBlockedDueOrders(
        WorldTravelSaveData? state,
        int day,
        int time)
    {
        if (state?.Orders is null || day <= 0 || time < 0)
            return 0;

        bool blocked = state.ActiveSession?.IsActive == true
            || state.Orders.Any(order => order?.Status == TravelOrderStatus.WaitingForDeparture);
        if (!blocked)
            return 0;

        List<TravelOrder> due = state.Orders
            .Where(order => order is not null
                && order.Status == TravelOrderStatus.Scheduled
                && order.DepartureDay == day
                && order.DepartureTime >= 0
                && order.DepartureTime <= time)
            .OrderBy(order => order.DepartureTime)
            .ThenBy(order => order.OrderId, StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (TravelOrder order in due)
            RescheduleToNextAvailableDay(order, state.Orders, day);
        return due.Count;
    }

    public static bool IsExpiredScheduled(TravelOrder? order, int today) =>
        order is not null
        && order.Status == TravelOrderStatus.Scheduled
        && order.DepartureDay < today;

    public static bool IsExpiredWaiting(TravelOrder? order, int today) =>
        order is not null
        && order.Status == TravelOrderStatus.WaitingForDeparture
        && order.DepartureDay < today;

    public static TravelOrder? FindDueScheduledOrder(
        WorldTravelSaveData? state,
        int day,
        int time)
    {
        if (state?.Orders is null || day <= 0 || time < 0)
            return null;
        if (state.ActiveSession?.IsActive == true)
            return null;
        if (state.Orders.Any(order => order?.Status == TravelOrderStatus.WaitingForDeparture))
            return null;

        return state.Orders
            .Where(order => order is not null
                && order.Status == TravelOrderStatus.Scheduled
                && order.DepartureDay == day
                && order.DepartureTime >= 0
                && order.DepartureTime <= time)
            .OrderBy(order => order.DepartureDay)
            .ThenBy(order => order.DepartureTime)
            .FirstOrDefault();
    }
}