using System;
using System.Linq;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public sealed class PurchaseRequest
{
    public string OrderId { get; init; } = "";
    public string ProductId { get; init; } = "";
    public string RecipientNpcName { get; init; } = "";
    public string RecipientDisplayName { get; init; } = "";
    public string PlayerNote { get; init; } = "";
    public string Locale { get; init; } = "";
}

public sealed class PurchaseEnvironment
{
    public ProductCatalog Catalog { get; init; } = ProductCatalog.Create(null, null, null);
    public IReadOnlyDictionary<string, string> ProductNameOverrides { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public ICommerceWallet Wallet { get; init; } = null!;
    public Func<string, bool> IsNpcAvailable { get; init; } = _ => false;
    public bool TargetedMemoryAvailable { get; init; }
    public Func<string, bool> IsAdultTargetAllowed { get; init; } = _ => false;
    public int TotalDay { get; init; }
    public string PlayerName { get; init; } = "";
    public Func<int, string> FormatDate { get; init; } = day => day.ToString();
}

public enum PurchaseStatus
{
    Success = 0,
    InvalidRequest = 1,
    DuplicateOrder = 2,
    ProductUnavailable = 3,
    NpcUnavailable = 4,
    TargetedMemoryUnavailable = 5,
    MatureContentBlocked = 6,
    InsufficientFunds = 7,
    PersistenceFailed = 8
}

public sealed class PurchaseResult
{
    public PurchaseStatus Status { get; init; }
    public VirtualGiftOrder? Order { get; init; }
}

/// <summary>Executes the single-order purchase transaction after revalidating every dependency.</summary>
public static class PurchaseService
{
    private const int MaxNoteLength = 240;

    public static PurchaseResult TryPurchase(
        PurchaseRequest request,
        PurchaseEnvironment environment,
        WorldCommerceSaveData state)
    {
        if (request is null || environment?.Wallet is null || state is null)
            return new PurchaseResult { Status = PurchaseStatus.InvalidRequest };

        state.Orders ??= new System.Collections.Generic.List<VirtualGiftOrder>();
        string orderId = (request.OrderId ?? "").Trim();
        string productId = (request.ProductId ?? "").Trim();
        string npcName = (request.RecipientNpcName ?? "").Trim();
        if (!IsValidOrderId(orderId) || productId.Length == 0 || npcName.Length == 0)
            return new PurchaseResult { Status = PurchaseStatus.InvalidRequest };

        if (state.Orders.Any(order => string.Equals(order.OrderId, orderId, StringComparison.OrdinalIgnoreCase)))
            return new PurchaseResult { Status = PurchaseStatus.DuplicateOrder };

        if (!environment.Catalog.TryGet(productId, request.Locale, out ProductOffer? offer) || offer is null)
            return new PurchaseResult { Status = PurchaseStatus.ProductUnavailable };

        if (!(environment.IsNpcAvailable?.Invoke(npcName) ?? false))
            return new PurchaseResult { Status = PurchaseStatus.NpcUnavailable };

        if (!environment.TargetedMemoryAvailable)
            return new PurchaseResult { Status = PurchaseStatus.TargetedMemoryUnavailable };

        if (offer.Definition.MatureContent && !(environment.IsAdultTargetAllowed?.Invoke(npcName) ?? false))
            return new PurchaseResult { Status = PurchaseStatus.MatureContentBlocked };

        if (environment.Wallet.Money < offer.Definition.Price
            || !environment.Wallet.TrySpend(offer.Definition.Price))
        {
            return new PurchaseResult { Status = PurchaseStatus.InsufficientFunds };
        }

        int deliveryTotalDay = environment.TotalDay + offer.Definition.DeliveryDays;
        var order = new VirtualGiftOrder
        {
            OrderId = orderId,
            ProductId = offer.Definition.ProductId,
            RecipientNpcName = npcName,
            RecipientDisplayNameSnapshot = (request.RecipientDisplayName ?? "").Trim(),
            ProductNameSnapshot = ProductNameOverrideService.Resolve(
                environment.ProductNameOverrides,
                offer.Definition.ProductId,
                offer.Content.Name),
            StyleSnapshot = offer.Content.StyleName,
            ProductContentLocaleSnapshot = offer.ContentLocale,
            PlayerNameSnapshot = (environment.PlayerName ?? "").Trim(),
            PricePaid = offer.Definition.Price,
            PlayerNote = CleanNote(request.PlayerNote),
            OrderedTotalDay = environment.TotalDay,
            DeliveryTotalDay = deliveryTotalDay,
            OrderedDateText = SafeFormatDate(environment, environment.TotalDay),
            DeliveryDateText = SafeFormatDate(environment, deliveryTotalDay),
            MemoryTemplateSnapshot = offer.Content.MemoryTemplate,
            Status = WorldCommerceOrderStatus.Pending,
            NextAttemptTotalDay = deliveryTotalDay,
            MemoryId = "world_commerce.order." + orderId,
            RetentionDays = offer.Definition.RetentionDays
        };
        order.Normalize();
        state.Orders.Add(order);
        return new PurchaseResult
        {
            Status = PurchaseStatus.Success,
            Order = order
        };
    }

    private static bool IsValidOrderId(string orderId)
    {
        if (orderId.Length is < 1 or > 80)
            return false;

        foreach (char ch in orderId)
        {
            bool allowed = (ch >= 'A' && ch <= 'Z')
                || (ch >= 'a' && ch <= 'z')
                || (ch >= '0' && ch <= '9')
                || ch is '-' or '_' or '.';
            if (!allowed)
                return false;
        }

        return true;
    }

    private static string SafeFormatDate(PurchaseEnvironment environment, int totalDay)
    {
        try
        {
            return (environment.FormatDate?.Invoke(totalDay) ?? "").Trim();
        }
        catch
        {
            return totalDay.ToString();
        }
    }

    private static string CleanNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return "";

        var chars = note
            .Where(ch => !char.IsControl(ch) || ch == '\n' || ch == '\t')
            .ToArray();
        string cleaned = new string(chars).Replace("\r\n", "\n").Trim();
        return cleaned.Length <= MaxNoteLength ? cleaned : cleaned.Substring(0, MaxNoteLength).TrimEnd();
    }
}