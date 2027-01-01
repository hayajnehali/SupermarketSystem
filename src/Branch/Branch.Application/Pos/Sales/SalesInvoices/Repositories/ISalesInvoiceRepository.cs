using Branch.Domain.Pos.Sales.SalesInvoices;

namespace Branch.Application.Pos.Sales.SalesInvoices.Repositories;

/// <summary>Persistence contract for the SalesInvoice aggregate root.</summary>
public interface ISalesInvoiceRepository
{
    /// <summary>The invoice that this operation made, without its lines; null when the operation is new.</summary>
    Task<SalesInvoice?> FindByOperationAsync(Guid operationId, CancellationToken cancellationToken);
    void Add(SalesInvoice invoice);
}
