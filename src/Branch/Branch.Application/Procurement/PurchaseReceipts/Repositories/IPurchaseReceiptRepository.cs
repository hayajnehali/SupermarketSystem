using Branch.Application.Procurement.PurchaseReceipts.Models;
using Branch.Domain.Procurement.PurchaseReceipts;

namespace Branch.Application.Procurement.PurchaseReceipts.Repositories;

/// <summary>Persistence contract for the PurchaseReceipt aggregate root; receipts are loaded with their lines.</summary>
public interface IPurchaseReceiptRepository
{
    Task<PurchaseReceipt?> GetByIdAsync(Guid purchaseReceiptId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PurchaseReceipt>> GetByIdsAsync(IReadOnlyCollection<Guid> purchaseReceiptIds, CancellationToken cancellationToken);

    /// <summary>What earlier receipts of an order already recorded.</summary>
    Task<IReadOnlyList<ReceivedOrderLine>> GetReceivedLinesAsync(Guid purchaseOrderId, CancellationToken cancellationToken);
    void Add(PurchaseReceipt receipt);
}
