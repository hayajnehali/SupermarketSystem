using Branch.Domain.Pos.Sales.InvoiceSequences;

namespace Branch.Application.Pos.Sales.InvoiceSequences.Repositories;

/// <summary>Persistence contract for the InvoiceSequence aggregate root.</summary>
public interface IInvoiceSequenceRepository
{
    /// <summary>Null before the first invoice of the year.</summary>
    Task<InvoiceSequence?> FindByYearAsync(int year, CancellationToken cancellationToken);
    void Add(InvoiceSequence sequence);
}
