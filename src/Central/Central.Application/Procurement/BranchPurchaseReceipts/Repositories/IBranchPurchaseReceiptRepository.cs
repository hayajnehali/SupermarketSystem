using Central.Application.Procurement.BranchPurchaseReceipts.Models;
using Central.Domain.Procurement.BranchPurchaseReceipts;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Repositories;

/// <summary>Persistence contract for the BranchPurchaseReceipt aggregate root; receipts are found by their identity in the branch.</summary>
public interface IBranchPurchaseReceiptRepository
{
    Task<IReadOnlyDictionary<Guid, BranchPurchaseReceipt>> GetByReceiptIdsAsync(
        IReadOnlyCollection<Guid> purchaseReceiptIds, CancellationToken cancellationToken);

    /// <summary>What the stored receipts took from the lines of these orders, without excess.</summary>
    Task<IReadOnlyList<ReceivedOrderQuantity>> GetReceivedQuantitiesAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken);

    /// <summary>The allowed decimals of product units, by unit.</summary>
    Task<IReadOnlyDictionary<Guid, byte>> GetUnitPrecisionsAsync(
        IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken);
    void Add(BranchPurchaseReceipt receipt);
}
