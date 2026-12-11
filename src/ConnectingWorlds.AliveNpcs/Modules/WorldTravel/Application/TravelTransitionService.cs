using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public static class TravelTransitionService
{
    public static bool TryDepart(
        WorldTravelSaveData? state,
        TravelOrder? order,
        TravelDestination? destination,
        int day,
        int time,
        ITravelWorldPort? world,
        ITravelCompanionPort? companions,
        Func<WorldTravelSaveData, bool>? persist,
        out string error)
    {
        error = "";
        if (state is null || order is null || destination is null || world is null || companions is null)
        {
            error = "Invalid travel transition.";
            return false;
        }

        TravelOrderStatus previousStatus = order.Status;
        if (!TravelSessionRules.TryBegin(state, order, destination, day, time, out _, out TravelSessionError sessionError))
        {
            error = sessionError.ToString();
            return false;
        }

        if (!world.CanWarpTo(destination, out error))
        {
            TravelSessionRules.Rollback(state, order.OrderId, previousStatus);
            return false;
        }

        if (!companions.AreAvailable(order.CompanionNpcNames, out error))
        {
            TravelSessionRules.Rollback(state, order.OrderId, previousStatus);
            return false;
        }

        if (!companions.Attach(order.CompanionNpcNames, out error))
        {
            TravelSessionRules.Rollback(state, order.OrderId, previousStatus);
            return false;
        }

        if (!world.WarpPlayer(destination, out error))
        {
            companions.DetachAndRestore(order.CompanionNpcNames);
            TravelSessionRules.Rollback(state, order.OrderId, previousStatus);
            return false;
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
            if (!world.WarpPlayerHome(out string homeError))
            {
                error = "Could not save the active trip or return the player home.";
                if (!string.IsNullOrWhiteSpace(homeError))
                    error += " " + homeError;
                return false;
            }

            companions.DetachAndRestore(order.CompanionNpcNames);
            TravelSessionRules.Rollback(state, order.OrderId, previousStatus);
            error = "Could not save the active trip.";
            return false;
        }

        return true;
    }

    public static bool TryReturn(
        WorldTravelSaveData? state,
        ITravelWorldPort? world,
        ITravelCompanionPort? companions,
        Func<WorldTravelSaveData, bool>? persist,
        out string error)
    {
        return TryReturn(state, world, companions, persist, out error, out _);
    }

    public static bool TryReturn(
        WorldTravelSaveData? state,
        ITravelWorldPort? world,
        ITravelCompanionPort? companions,
        Func<WorldTravelSaveData, bool>? persist,
        out string error,
        out TravelReturnOutcome outcome,
        Action<TravelOrder>? onReturned = null,
        int completedDay = 0)
    {
        error = "";
        outcome = TravelReturnOutcome.InvalidOrder;
        if (state?.ActiveSession is not { IsActive: true } session || world is null || companions is null)
        {
            error = "No active trip.";
            outcome = TravelReturnOutcome.NoActiveTrip;
            return false;
        }

        TravelOrder? order = state.Orders?.FirstOrDefault(candidate =>
            string.Equals(candidate.OrderId, session.OrderId, StringComparison.OrdinalIgnoreCase));
        if (order is null)
        {
            error = "Active trip order is missing.";
            outcome = TravelReturnOutcome.InvalidOrder;
            return false;
        }

        if (order.Status is not (TravelOrderStatus.Active or TravelOrderStatus.ReturnPending))
        {
            error = "The active trip is not in a returnable state.";
            outcome = TravelReturnOutcome.InvalidOrder;
            return false;
        }

        if (order.Status == TravelOrderStatus.Active)
        {
            order.Status = TravelOrderStatus.ReturnPending;
            session.ReturnPending = true;
            if (!TryPersist(state, persist, out string requestPersistError))
            {
                order.Status = TravelOrderStatus.Active;
                session.ReturnPending = false;
                error = "Could not save the return request.";
                if (!string.IsNullOrWhiteSpace(requestPersistError))
                    error += " " + requestPersistError;
                outcome = TravelReturnOutcome.RequestPersistenceFailed;
                return false;
            }
        }
        else
        {
            session.ReturnPending = true;
        }

        if (!world.WarpPlayerHome(out string warpError))
        {
            error = string.IsNullOrWhiteSpace(warpError)
                ? "Could not warp the player home."
                : warpError;
            outcome = TravelReturnOutcome.WarpFailed;
            return false;
        }

        DateTime? previousCompletedUtc = order.CompletedUtc;
        companions.DetachAndRestore(session.CompanionNpcNames);
        if (!TravelSessionRules.TryComplete(state, session.OrderId, out _, completedDay > 0 ? completedDay : session.StartedDay))
        {
            error = "Could not complete the trip.";
            outcome = TravelReturnOutcome.CompleteFailed;
            return false;
        }

        if (!TryPersist(state, persist, out string finalPersistError))
        {
            order.Status = TravelOrderStatus.ReturnPending;
            order.CompletedUtc = previousCompletedUtc;
            state.ActiveSession = session;
            session.ReturnPending = true;
            error = "Could not save the completed trip; return remains pending.";
            if (!string.IsNullOrWhiteSpace(finalPersistError))
                error += " " + finalPersistError;
            outcome = TravelReturnOutcome.FinalPersistenceFailed;
            return false;
        }

        outcome = TravelReturnOutcome.Success;
        try
        {
            onReturned?.Invoke(order);
        }
        catch
        {
            // The return is already committed; a post-commit side effect must not recreate the trip.
        }

        return true;
    }

    private static bool TryPersist(
        WorldTravelSaveData state,
        Func<WorldTravelSaveData, bool>? persist,
        out string error)
    {
        error = "";
        try
        {
            return persist?.Invoke(state) == true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }}