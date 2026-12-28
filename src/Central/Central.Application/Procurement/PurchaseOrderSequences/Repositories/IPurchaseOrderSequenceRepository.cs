using Central.Domain.Procurement.PurchaseOrderSequences;

namespace Central.Application.Procurement.PurchaseOrderSequences.Repositories;

/// <summary>Persistence contract for the PurchaseOrderSequence aggregate root.</summary>
public interface IPurchaseOrderSequenceRepository
{
    Task<PurchaseOrderSequence?> GetByYearAsync(int year, CancellationToken cancellationToken);
    void Add(PurchaseOrderSequence sequence);
}
