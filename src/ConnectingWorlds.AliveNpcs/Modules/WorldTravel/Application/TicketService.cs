using System;
using System.Collections.Generic;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldTravel;

public sealed class TravelPurchaseRequest
{
    public string OrderId { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public int DepartureDay { get; set; }
    public int DepartureTime { get; set; }
    public List<string> CompanionNpcNames { get; set; } = new();
}

public enum TravelPurchaseStatus
{
    Success = 0,
    InvalidRequest = 1,
    DuplicateOrder = 2,
    DestinationUnavailable = 3,
    DuplicateDeparture = 4,
    TooManyIncomplete = 5,
    InsufficientFunds = 6,
    PersistenceFailed = 7,
    HostUnavailable = 8,
    MultiplayerUnavailable = 9
}

public sealed class TravelPurchaseResult
{
    public TravelPurchaseStatus Status { get; init; }
    public TravelOrder? Order { get; init; }
}

public enum TravelCancelStatus
{
    Success = 0,
    NotFound = 1,
    NotCancellable = 2,
    PersistenceFailed = 3
}

public sealed class TravelCancelResult
{
    public TravelCancelStatus Status { get; init; }
}

public static class TicketService
{
    public static TravelPurchaseResult TryPurchase(
        TravelPurchaseRequest? request,
        TravelDestination? destination,
        ITravelWallet? wallet,
        WorldTravelSaveData? state,
        Func<WorldTravelSaveData, bool>? persist,
        Func<TravelDestination, bool>? isDestinationAvailable = null)
    {
        if (request is null || destination is null || wallet is null || state is null)
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.InvalidRequest };

        destination.Normalize();
        string orderId = (request.OrderId ?? "").Trim();
        string destinationId = (request.DestinationId ?? "").Trim();
        if (!TravelRules.IsValidOrderId(orderId)
            || destinationId.Length == 0
            || !string.Equals(destinationId, destination.DestinationId, StringComparison.Ordinal)
            || request.DepartureDay <= 0
            || !TravelRules.IsValidDepartureTime(request.DepartureTime))
        {
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.InvalidRequest };
        }

        state.Orders ??= new List<TravelOrder>();
        if (state.Orders.Any(order => string.Equals(order.OrderId, orderId, StringComparison.OrdinalIgnoreCase)))
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.DuplicateOrder };

        if (!destination.IsUsable
            || (isDestinationAvailable is not null && !isDestinationAvailable(destination)))
        {
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.DestinationUnavailable };
        }

        if (TravelRules.TryFindConflict(state.Orders, request.DepartureDay, request.DepartureTime, out TravelOrderConflict conflict))
        {
            return new TravelPurchaseResult
            {
                Status = conflict == TravelOrderConflict.DuplicateDeparture
                    ? TravelPurchaseStatus.DuplicateDeparture
                    : TravelPurchaseStatus.TooManyIncomplete
            };
        }

        if (!TravelWalletRules.CanSpend(wallet.Money, destination.TicketPrice)
            || !wallet.TrySpend(destination.TicketPrice))
        {
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.InsufficientFunds };
        }

        var order = new TravelOrder
        {
            OrderId = orderId,
            DestinationId = destination.DestinationId,
            DestinationNameSnapshot = destination.DisplayName,
            LocationUniqueNameSnapshot = destination.LocationUniqueName,
            TileX = destination.TileX,
            TileY = destination.TileY,
            KnowledgeEntryIdSnapshot = destination.KnowledgeEntryId,
            KnowledgeTitleSnapshot = destination.KnowledgeTitle,
            KnowledgeTextSnapshot = destination.KnowledgeText,
            KeywordSnapshots = destination.Keywords.ToList(),
            DepartureDay = request.DepartureDay,
            DepartureTime = request.DepartureTime,
            CompanionNpcNames = TravelRules.NormalizeCompanions(request.CompanionNpcNames).ToList(),
            PricePaid = destination.TicketPrice,
            Status = TravelOrderStatus.Scheduled,
            CreatedUtc = DateTime.UtcNow,
            PaidUtc = DateTime.UtcNow
        };
        order.Normalize();
        state.Orders.Add(order);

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
            state.Orders.Remove(order);
            wallet.Refund(order.PricePaid);
            return new TravelPurchaseResult { Status = TravelPurchaseStatus.PersistenceFailed };
        }

        return new TravelPurchaseResult { Status = TravelPurchaseStatus.Success, Order = order };
    }

    public static TravelCancelResult TryCancel(
        string? orderId,
        ITravelWallet? wallet,
        WorldTravelSaveData? state,
        Func<WorldTravelSaveData, bool>? persist,
        ITravelCompanionPort? companions = null)
    {
        if (wallet is null || state is null)
            return new TravelCancelResult { Status = TravelCancelStatus.NotFound };

        string id = (orderId ?? "").Trim();
        TravelOrder? order = state.Orders?.FirstOrDefault(candidate =>
            string.Equals(candidate.OrderId, id, StringComparison.OrdinalIgnoreCase));
        if (order is null)
            return new TravelCancelResult { Status = TravelCancelStatus.NotFound };
        if (order.Status is not (TravelOrderStatus.Scheduled or TravelOrderStatus.WaitingForDeparture))
            return new TravelCancelResult { Status = TravelCancelStatus.NotCancellable };

        TravelOrderStatus previous = order.Status;
        order.Status = TravelOrderStatus.CancelledRefunded;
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
            order.Status = previous;
            return new TravelCancelResult { Status = TravelCancelStatus.PersistenceFailed };
        }

        if (previous == TravelOrderStatus.WaitingForDeparture)
            companions?.DetachAndRestore(order.CompanionNpcNames);
        wallet.Refund(order.PricePaid);
        return new TravelCancelResult { Status = TravelCancelStatus.Success };
    }
}