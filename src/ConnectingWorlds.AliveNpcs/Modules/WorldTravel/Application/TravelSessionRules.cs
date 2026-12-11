using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelSessionError
{
    None = 0,
    InvalidRequest = 1,
    OrderNotReady = 2,
    DestinationUnavailable = 3,
    AnotherTripActive = 4
}

public static class TravelSessionRules
{
    public static bool TryBegin(
        WorldTravelSaveData? state,
        TravelOrder? order,
        TravelDestination? destination,
        int day,
        int time,
        out TravelSession? session,
        out TravelSessionError error)
    {
        session = null;
        error = TravelSessionError.InvalidRequest;
        if (state is null || order is null || destination is null || day <= 0 || time < 0)
            return false;

        if (state.ActiveSession?.IsActive == true)
        {
            error = TravelSessionError.AnotherTripActive;
            return false;
        }

        if (order.Status is not (TravelOrderStatus.Scheduled or TravelOrderStatus.WaitingForDeparture))
        {
            error = TravelSessionError.OrderNotReady;
            return false;
        }

        destination.Normalize();
        if (!destination.IsUsable
            || !string.Equals(order.DestinationId, destination.DestinationId, StringComparison.Ordinal))
        {
            error = TravelSessionError.DestinationUnavailable;
            return false;
        }

        session = new TravelSession
        {
            IsActive = true,
            OrderId = order.OrderId,
            DestinationId = destination.DestinationId,
            DestinationNameSnapshot = destination.DisplayName,
            LocationUniqueName = destination.LocationUniqueName,
            TileX = destination.TileX,
            TileY = destination.TileY,
            StartedDay = day,
            StartedTime = time,
            CompanionNpcNames = order.CompanionNpcNames.ToList()
        };
        session.Normalize();
        order.Status = TravelOrderStatus.Active;
        state.ActiveSession = session;
        error = TravelSessionError.None;
        return true;
    }

    public static bool TryComplete(WorldTravelSaveData? state, string? orderId, out TravelSessionError error, int completedDay = 0)
    {
        error = TravelSessionError.InvalidRequest;
        if (state?.ActiveSession is not { IsActive: true } session)
            return false;

        string id = (orderId ?? "").Trim();
        if (!string.Equals(session.OrderId, id, StringComparison.OrdinalIgnoreCase))
            return false;

        TravelOrder? order = state.Orders?.FirstOrDefault(candidate =>
            string.Equals(candidate.OrderId, id, StringComparison.OrdinalIgnoreCase));
        if (order is null)
            return false;

        order.Status = TravelOrderStatus.Completed;
        order.CompletedUtc = DateTime.UtcNow;
        if (completedDay > 0)
            order.CompletedTotalDay = completedDay;
        state.ActiveSession = null;
        error = TravelSessionError.None;
        return true;
    }

    public static void Rollback(WorldTravelSaveData? state, string? orderId, TravelOrderStatus restoreStatus = TravelOrderStatus.Scheduled)
    {
        if (state is null)
            return;

        string id = (orderId ?? "").Trim();
        if (state.ActiveSession is { } session
            && string.Equals(session.OrderId, id, StringComparison.OrdinalIgnoreCase))
        {
            state.ActiveSession = null;
        }

        TravelOrder? order = state.Orders?.FirstOrDefault(candidate =>
            string.Equals(candidate.OrderId, id, StringComparison.OrdinalIgnoreCase));
        if (order is not null && order.Status == TravelOrderStatus.Active)
        {
            order.Status = restoreStatus is TravelOrderStatus.Scheduled or TravelOrderStatus.WaitingForDeparture
                ? restoreStatus
                : TravelOrderStatus.Scheduled;
        }
    }
}