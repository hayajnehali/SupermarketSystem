using Branch.Domain.Procurement.BranchPurchaseOrders;

namespace Branch.Application.Procurement.BranchPurchaseOrders.Repositories;

/// <summary>Persistence contract for the BranchPurchaseOrder aggregate root.</summary>
public interface IBranchPurchaseOrderRepository
{
    /// <summary>The known orders among these Central identities, with their lines.</summary>
    Task<IReadOnlyDictionary<Guid, BranchPurchaseOrder>> GetByPurchaseOrderIdsAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken);
    void Add(BranchPurchaseOrder order);
}
