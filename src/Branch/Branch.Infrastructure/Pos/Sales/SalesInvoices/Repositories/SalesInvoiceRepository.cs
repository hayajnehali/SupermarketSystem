using Branch.Application.Pos.Sales.SalesInvoices.Repositories;
using Branch.Domain.Pos.Sales.SalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Sales.SalesInvoices.Repositories;

/// <summary>
/// يجد فاتورة العملية ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class SalesInvoiceRepository(IBaseRepository<SalesInvoice> repository) : ISalesInvoiceRepository
{
    public Task<SalesInvoice?> FindByOperationAsync(Guid operationId, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.OperationId == operationId, cancellationToken);

    public void Add(SalesInvoice invoice) => repository.Add(invoice);
}
