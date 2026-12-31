using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Procurement.PurchaseReceipts.ReadServices;

/// <summary>The receipts that changed since Central last confirmed them.</summary>
public interface IPurchaseReceiptChangeReadService
{
    Task<BranchChangesPage<PurchaseReceiptContent>> GetChangedReceiptsAsync(long knownSequence, CancellationToken cancellationToken);
}
