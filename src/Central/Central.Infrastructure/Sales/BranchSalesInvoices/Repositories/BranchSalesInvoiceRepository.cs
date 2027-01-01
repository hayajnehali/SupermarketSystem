using Central.Application.Sales.BranchSalesInvoices.Models;
using Central.Application.Sales.BranchSalesInvoices.Repositories;
using Central.Domain.ProductCatalog.Products;
using Central.Domain.Sales.BranchSalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Sales.BranchSalesInvoices.Repositories;

/// <summary>
/// يجد فواتير الفروع وأرقامها المستخدمة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchSalesInvoiceRepository(
    IBaseRepository<BranchSalesInvoice> repository, IBaseRepository<Product> products) : IBranchSalesInvoiceRepository
{
    public Task<BranchSalesInvoice?> FindByInvoiceIdAsync(Guid salesInvoiceId, CancellationToken cancellationToken)
        => repository.Query().FirstOrDefaultAsync(x => x.SalesInvoiceId == salesInvoiceId, cancellationToken);

    public async Task<IReadOnlyList<StoredInvoiceNumber>> GetStoredNumbersAsync(
        Guid branchId, IReadOnlyCollection<Guid> salesInvoiceIds, IReadOnlyCollection<string> invoiceNumbers, CancellationToken cancellationToken)
        => await repository.Query().AsNoTracking()
            .Where(x => salesInvoiceIds.Contains(x.SalesInvoiceId) || (x.BranchId == branchId && invoiceNumbers.Contains(x.InvoiceNumber)))
            .Select(x => new StoredInvoiceNumber(x.SalesInvoiceId, x.BranchId, x.InvoiceNumber))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetProductsByUnitAsync(
        IReadOnlyCollection<Guid> productUnitIds, CancellationToken cancellationToken)
        => await products.Query().AsNoTracking()
            .SelectMany(x => x.Units)
            .Where(x => productUnitIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.ProductId, cancellationToken);

    public void Add(BranchSalesInvoice invoice) => repository.Add(invoice);
}
