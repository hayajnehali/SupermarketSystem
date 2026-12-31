using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Filters;

/// <summary>Search criteria for the receipts of all branches; the end of the period is exclusive.</summary>
public sealed class BranchPurchaseReceiptFilter : BaseFilter
{
    public Guid? BranchId { get; init; }
    public Guid? PurchaseOrderId { get; init; }
    /// <summary>True for receipts whose excess waits for a decision.</summary>
    public bool? AwaitsDecision { get; init; }
    /// <summary>True for receipts of an order that was cancelled or amended meanwhile.</summary>
    public bool? HasOrderConflict { get; init; }
    public DateTime? ReceivedFromUtc { get; init; }
    public DateTime? ReceivedToUtc { get; init; }
}
