using Branch.Application.Pos.Sales.InvoiceSequences.Repositories;
using Branch.Domain.Pos.Sales.InvoiceSequences;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Sales.InvoiceSequences.Repositories;

/// <summary>
/// يحمّل عدّاد السنة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class InvoiceSequenceRepository(IBaseRepository<InvoiceSequence> repository) : IInvoiceSequenceRepository
{
    public Task<InvoiceSequence?> FindByYearAsync(int year, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.SequenceYear == year, cancellationToken);

    public void Add(InvoiceSequence sequence) => repository.Add(sequence);
}
