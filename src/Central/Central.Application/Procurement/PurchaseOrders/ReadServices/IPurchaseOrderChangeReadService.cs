using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Central.Application.Procurement.PurchaseOrders.ReadServices;

/// <summary>The approved orders of one branch that changed since it last asked, cancelled ones included.</summary>
public interface IPurchaseOrderChangeReadService
{
    Task<Result<ChangesResponse<PurchaseOrderContent>>> GetChangedPurchaseOrdersAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken);
}
