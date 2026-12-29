using Branch.Domain.Procurement.BranchPurchaseOrders;
using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Procurement.BranchPurchaseOrders.Filters;

/// <summary>Search criteria for the orders of the branch; the text matches the order number and the supplier name.</summary>
public sealed class BranchPurchaseOrderFilter : BaseFilter
{
    public string? Search { get; init; }
    public BranchPurchaseOrderStatus? Status { get; init; }
}
