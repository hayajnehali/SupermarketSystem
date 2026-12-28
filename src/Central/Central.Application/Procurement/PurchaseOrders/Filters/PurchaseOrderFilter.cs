using Central.Domain.Procurement.PurchaseOrders;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Procurement.PurchaseOrders.Filters;

/// <summary>Search criteria for purchase orders; the text matches the order number.</summary>
public sealed class PurchaseOrderFilter : BaseFilter
{
    public string? Search { get; init; }
    public Guid? SupplierId { get; init; }
    public Guid? BranchId { get; init; }
    public PurchaseOrderStatus? Status { get; init; }
    public DateOnly? OrderedFrom { get; init; }
    public DateOnly? OrderedTo { get; init; }
}
