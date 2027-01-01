using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Pos.Sales.SalesInvoices.ReadServices;

/// <summary>The completed invoices that Central has not confirmed yet.</summary>
public interface ISalesInvoiceChangeReadService
{
    Task<BranchChangesPage<SalesInvoiceContent>> GetCompletedInvoicesAsync(long knownSequence, CancellationToken cancellationToken);
}
