using Central.Application.Procurement.BranchPurchaseReceipts.DTOs;
using Central.Application.Procurement.BranchPurchaseReceipts.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Central.Application.Procurement.BranchPurchaseReceipts.ReadServices;

/// <summary>Read-only queries on the receipts of all branches.</summary>
public interface IBranchPurchaseReceiptReadService
{
    Task<Result<PagedResult<BranchPurchaseReceiptSummaryResponse>>> SearchAsync(BranchPurchaseReceiptFilter filter, CancellationToken cancellationToken);
    Task<Result<BranchPurchaseReceiptResponse>> GetAsync(Guid purchaseReceiptId, CancellationToken cancellationToken);

    /// <summary>The decisions for one branch that changed since it last asked.</summary>
    Task<Result<ChangesResponse<PurchaseReceiptDecisionContent>>> GetDecisionChangesAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken);
}
