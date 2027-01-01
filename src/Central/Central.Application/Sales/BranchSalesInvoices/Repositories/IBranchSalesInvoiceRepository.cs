using Central.Application.Sales.BranchSalesInvoices.Models;
using Central.Domain.Sales.BranchSalesInvoices;

namespace Central.Application.Sales.BranchSalesInvoices.Repositories;

/// <summary>Persistence contract for the BranchSalesInvoice aggregate root; invoices are found by their identity in the branch.</summary>
public interface IBranchSalesInvoiceRepository
{
    /// <summary>The invoice without its lines and payments.</summary>
    Task<BranchSalesInvoice?> FindByInvoiceIdAsync(Guid salesInvoiceId, CancellationToken cancellationToken);

    /// <summary>The stored invoices that have one of these identities, or one of these numbers in this branch.</summary>
    Task<IReadOnlyList<StoredInvoiceNumber>> GetStoredNumbersAsync(
        Guid branchId, IReadOnlyCollection<Guid> salesInvoiceIds, IReadOnlyCollection<string> invoiceNumbers, CancellationToken cancellationToken);

    /// <summary>The products of these units, by unit; a unit that Central does not know is missing.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> GetProductsByUnitAsync(IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken);
    void Add(BranchSalesInvoice invoice);
}
