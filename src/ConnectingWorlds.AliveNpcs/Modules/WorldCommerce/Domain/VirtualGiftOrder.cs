using System;

namespace ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

public enum WorldCommerceOrderStatus
{
    Pending = 0,
    Delivered = 1,
    Refunded = 2
}

/// <summary>One virtual gift order with purchase-time snapshots.</summary>
public sealed class VirtualGiftOrder
{
    public string OrderId { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string RecipientNpcName { get; set; } = "";
    public string RecipientDisplayNameSnapshot { get; set; } = "";
    public string ProductNameSnapshot { get; set; } = "";
    public string StyleSnapshot { get; set; } = "";
    public string ProductContentLocaleSnapshot { get; set; } = "";
    public string PlayerNameSnapshot { get; set; } = "";
    public int PricePaid { get; set; }
    public string PlayerNote { get; set; } = "";
    public int OrderedTotalDay { get; set; } = -1;
    public int DeliveryTotalDay { get; set; } = -1;
    public string OrderedDateText { get; set; } = "";
    public string DeliveryDateText { get; set; } = "";
    public string MemoryTemplateSnapshot { get; set; } = "";
    public WorldCommerceOrderStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public int LastAttemptTotalDay { get; set; } = -1;
    public int NextAttemptTotalDay { get; set; } = -1;
    public string MemoryId { get; set; } = "";
    public bool MemoryAccepted { get; set; }
    public bool InjectionAttempted { get; set; }
    public bool InjectionAccepted { get; set; }
    public string FailureSummary { get; set; } = "";
    public bool RefundApplied { get; set; }
    public int RefundedTotalDay { get; set; } = -1;
    public int RetentionDays { get; set; } = 14;

    public void Normalize()
    {
        this.OrderId = (this.OrderId ?? "").Trim();
        this.ProductId = (this.ProductId ?? "").Trim();
        this.RecipientNpcName = (this.RecipientNpcName ?? "").Trim();
        this.RecipientDisplayNameSnapshot = (this.RecipientDisplayNameSnapshot ?? "").Trim();
        this.ProductNameSnapshot = (this.ProductNameSnapshot ?? "").Trim();
        this.StyleSnapshot = (this.StyleSnapshot ?? "").Trim();
        this.ProductContentLocaleSnapshot = (this.ProductContentLocaleSnapshot ?? "").Trim();
        this.PlayerNameSnapshot = (this.PlayerNameSnapshot ?? "").Trim();
        this.PlayerNote = (this.PlayerNote ?? "").Trim();
        this.OrderedDateText = (this.OrderedDateText ?? "").Trim();
        this.DeliveryDateText = (this.DeliveryDateText ?? "").Trim();
        this.MemoryTemplateSnapshot = (this.MemoryTemplateSnapshot ?? "").Trim();
        this.MemoryId = (this.MemoryId ?? "").Trim();
        this.FailureSummary = (this.FailureSummary ?? "").Trim();
        this.PricePaid = Math.Max(0, this.PricePaid);
        this.AttemptCount = Math.Max(0, this.AttemptCount);
        this.RetentionDays = Math.Clamp(this.RetentionDays, 1, 60);

        if (!Enum.IsDefined(typeof(WorldCommerceOrderStatus), this.Status))
            this.Status = WorldCommerceOrderStatus.Pending;
        if (this.RefundApplied)
            this.Status = WorldCommerceOrderStatus.Refunded;
        if (this.NextAttemptTotalDay < 0)
            this.NextAttemptTotalDay = this.DeliveryTotalDay;
        if (this.Status is WorldCommerceOrderStatus.Delivered or WorldCommerceOrderStatus.Refunded)
            this.NextAttemptTotalDay = -1;
        if (this.MemoryId.Length == 0 && this.OrderId.Length > 0)
            this.MemoryId = "world_commerce.order." + this.OrderId;
    }
}