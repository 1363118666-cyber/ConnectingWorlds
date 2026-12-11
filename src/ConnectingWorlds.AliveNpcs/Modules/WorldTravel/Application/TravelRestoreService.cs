using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public enum TravelRestoreOutcome
{
    NoActiveTrip = 0,
    Restored = 1,
    InvalidCancelled = 2,
    Failed = 3,
    ReturnCompleted = 4
}

public static class TravelRestoreService
{
    public static TravelRestoreOutcome TryRestore(
        WorldTravelSaveData? state,
        TravelDestination? destination,
        ITravelWorldPort? world,
        ITravelCompanionPort? companions,
        Func<WorldTravelSaveData, bool>? persist,
        out string error,
        int currentDay = 0)
    {
        error = "";
        if (state?.ActiveSession is not { IsActive: true } session)
            return TravelRestoreOutcome.NoActiveTrip;
        if (world is null || companions is null)
        {
            error = "Travel restore ports are unavailable.";
            return TravelRestoreOutcome.Failed;
        }

        TravelOrder? order = state.Orders?.FirstOrDefault(candidate =>
            string.Equals(candidate.OrderId, session.OrderId, StringComparison.OrdinalIgnoreCase));
        if (order is null)
            return AbortToHome(state, session, null, world, companions, persist,
                "Active trip order is missing.", out error);
        if (session.ReturnPending || order.Status == TravelOrderStatus.ReturnPending)
            return FinishPendingReturn(state, session, order, world, companions, persist, currentDay, out error);
        if (order.Status != TravelOrderStatus.Active)
            return AbortToHome(state, session, order, world, companions, persist,
                "Active trip order is not active.", out error);

        if (destination is null || !destination.IsUsable
            || !string.Equals(session.DestinationId, destination.DestinationId, StringComparison.Ordinal))
        {
            return AbortToHome(state, session, order, world, companions, persist,
                "Destination is no longer available.", out error);
        }

        if (!companions.Attach(session.CompanionNpcNames, out string companionError))
        {
            return AbortToHome(state, session, order, world, companions, persist,
                string.IsNullOrWhiteSpace(companionError)
                    ? "Could not restore the travel companions."
                    : companionError,
                out error);
        }

        if (!world.IsPlayerAt(destination) && !world.WarpPlayer(destination, out string warpError))
        {
            return AbortToHome(state, session, order, world, companions, persist,
                string.IsNullOrWhiteSpace(warpError)
                    ? "Could not return the player to the destination."
                    : warpError,
                out error);
        }

        return TravelRestoreOutcome.Restored;
    }

    private static TravelRestoreOutcome FinishPendingReturn(
        WorldTravelSaveData state,
        TravelSession session,
        TravelOrder order,
        ITravelWorldPort world,
        ITravelCompanionPort companions,
        Func<WorldTravelSaveData, bool>? persist,
        int currentDay,
        out string error)
    {
        if (!world.WarpPlayerHome(out string homeError))
        {
            error = string.IsNullOrWhiteSpace(homeError)
                ? "Could not finish the pending return."
                : homeError;
            return TravelRestoreOutcome.Failed;
        }

        DateTime? previousCompletedUtc = order.CompletedUtc;
        session.ReturnPending = true;
        companions.DetachAndRestore(session.CompanionNpcNames);
        if (!TravelSessionRules.TryComplete(state, session.OrderId, out _, currentDay > 0 ? currentDay : session.StartedDay))
        {
            error = "Could not complete the pending return.";
            return TravelRestoreOutcome.Failed;
        }

        bool persisted = false;
        try
        {
            persisted = persist?.Invoke(state) == true;
        }
        catch
        {
            persisted = false;
        }

        if (!persisted)
        {
            order.Status = TravelOrderStatus.ReturnPending;
            order.CompletedUtc = previousCompletedUtc;
            state.ActiveSession = session;
            session.ReturnPending = true;
            error = "Could not save the completed return.";
            return TravelRestoreOutcome.Failed;
        }

        error = "";
        return TravelRestoreOutcome.ReturnCompleted;
    }

    private static TravelRestoreOutcome AbortToHome(
        WorldTravelSaveData state,
        TravelSession session,
        TravelOrder? order,
        ITravelWorldPort world,
        ITravelCompanionPort companions,
        Func<WorldTravelSaveData, bool>? persist,
        string reason,
        out string error)
    {
        if (!world.WarpPlayerHome(out string homeError))
        {
            error = string.IsNullOrWhiteSpace(homeError)
                ? reason + " Could not return the player home."
                : reason + " " + homeError;
            return TravelRestoreOutcome.Failed;
        }

        companions.DetachAndRestore(session.CompanionNpcNames);
        if (order is not null)
            order.Status = TravelOrderStatus.InvalidCancelled;
        state.ActiveSession = null;

        bool persisted = false;
        try
        {
            persisted = persist?.Invoke(state) == true;
        }
        catch
        {
            persisted = false;
        }

        if (!persisted)
        {
            error = "Could not save the cancelled trip.";
            return TravelRestoreOutcome.Failed;
        }

        error = reason;
        return TravelRestoreOutcome.InvalidCancelled;
    }
}