using Central.Application.Procurement.PurchaseOrders.Models;
using Central.Domain.Procurement.PurchaseOrders;

namespace Central.Application.Procurement.PurchaseOrders.Repositories;

/// <summary>Persistence contract for the PurchaseOrder aggregate root. Domain never needs the stored revisions.</summary>
public interface IPurchaseOrderRepository
{
    /// <summary>Loads the tracked order without its lines, for a change that does not read them.</summary>
    Task<PurchaseOrder?> GetByIdAsync(Guid purchaseOrderId, CancellationToken cancellationToken);

    /// <summary>Loads the tracked order with its lines.</summary>
    Task<PurchaseOrder?> GetWithLinesAsync(Guid purchaseOrderId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads everything an order refers to in one query; null means that the supplier does not exist. A unit that is
    /// missing or inactive, or whose product is a draft or deactivated (BRS-PRD-006), is left out.
    /// </summary>
    Task<PurchaseOrderReferences?> GetReferencesAsync(
        Guid supplierId, Guid branchId, IReadOnlyCollection<Guid> productUnitIds, DateTime atUtc,
        CancellationToken cancellationToken);


    /// <summary>The orders with their lines and every approved revision, by order.</summary>
    Task<IReadOnlyDictionary<Guid, PurchaseOrder>> GetWithLinesAndRevisionsAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken);
    void Add(PurchaseOrder order);
}
