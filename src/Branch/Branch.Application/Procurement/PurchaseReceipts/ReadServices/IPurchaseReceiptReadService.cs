using Branch.Application.Procurement.PurchaseReceipts.DTOs;
using Branch.Application.Procurement.PurchaseReceipts.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Procurement.PurchaseReceipts.ReadServices;

/// <summary>Read-only queries on the receipts of the branch.</summary>
public interface IPurchaseReceiptReadService
{
    Task<Result<PagedResult<PurchaseReceiptSummaryResponse>>> SearchAsync(PurchaseReceiptFilter filter, CancellationToken cancellationToken);

    /// <param name="includeCosts">False leaves the unit costs empty.</param>
    Task<Result<PurchaseReceiptResponse>> GetAsync(Guid purchaseReceiptId, bool includeCosts, CancellationToken cancellationToken);
}
