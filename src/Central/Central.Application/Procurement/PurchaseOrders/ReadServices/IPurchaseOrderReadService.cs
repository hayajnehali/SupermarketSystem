using Central.Application.Procurement.PurchaseOrders.DTOs;
using Central.Application.Procurement.PurchaseOrders.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.PurchaseOrders.ReadServices;

/// <summary>Read-only purchase order queries that project straight to response models.</summary>
public interface IPurchaseOrderReadService
{
    Task<Result<PagedResult<PurchaseOrderSummaryResponse>>> SearchAsync(
        PurchaseOrderFilter filter, CancellationToken cancellationToken);
    Task<Result<PurchaseOrderResponse>> GetAsync(Guid purchaseOrderId, CancellationToken cancellationToken);
    Task<Result<PurchaseOrderRevisionResponse>> GetRevisionAsync(
        Guid purchaseOrderId, int revisionNumber, CancellationToken cancellationToken);
}
