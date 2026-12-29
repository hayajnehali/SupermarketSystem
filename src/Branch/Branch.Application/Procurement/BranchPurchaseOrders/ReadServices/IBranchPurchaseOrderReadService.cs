using Branch.Application.Procurement.BranchPurchaseOrders.DTOs;
using Branch.Application.Procurement.BranchPurchaseOrders.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Procurement.BranchPurchaseOrders.ReadServices;

/// <summary>Read-only queries on the orders that arrived from Central; they work without internet.</summary>
public interface IBranchPurchaseOrderReadService
{
    Task<Result<PagedResult<BranchPurchaseOrderSummaryResponse>>> SearchAsync(
        BranchPurchaseOrderFilter filter, CancellationToken cancellationToken);

    /// <param name="includePrices">False leaves the purchase prices empty.</param>
    Task<Result<BranchPurchaseOrderResponse>> GetAsync(
        Guid purchaseOrderId, bool includePrices, CancellationToken cancellationToken);
}
