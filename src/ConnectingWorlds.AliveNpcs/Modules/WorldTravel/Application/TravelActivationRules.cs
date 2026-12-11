using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelActivationRules
{
    public static void RescheduleToNextDay(TravelOrder? order, int day)
    {
        if (order is null)
            return;
        order.DepartureDay = Math.Max(0, day) + 1;
        order.RescheduleCount = Math.Max(0, order.RescheduleCount) + 1;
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