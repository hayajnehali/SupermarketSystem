using Branch.Domain.Procurement.PurchaseReceipts;
using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Procurement.PurchaseReceipts.Filters;

/// <summary>Search criteria for receipts.</summary>
public sealed class PurchaseReceiptFilter : BaseFilter
{
    public Guid? PurchaseOrderId { get; init; }
    public PurchaseReceiptStatus? Status { get; init; }
}
