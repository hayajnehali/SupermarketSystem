using Central.Application.Procurement.PurchaseOrderSequences.Repositories;
using Central.Domain.Procurement.PurchaseOrderSequences;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.PurchaseOrderSequences.Repositories;

/// <summary>
/// يحمّل تسلسل السنة للتعديل ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class PurchaseOrderSequenceRepository(
    IBaseRepository<PurchaseOrderSequence> repository) : IPurchaseOrderSequenceRepository
{
    public Task<PurchaseOrderSequence?> GetByYearAsync(int year, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.SequenceYear == year, cancellationToken);

    public void Add(PurchaseOrderSequence sequence) => repository.Add(sequence);
}
