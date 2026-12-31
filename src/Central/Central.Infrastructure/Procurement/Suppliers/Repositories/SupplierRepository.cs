using Central.Application.Procurement.Suppliers.Models;
using Central.Application.Procurement.Suppliers.Repositories;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.Suppliers.Repositories;

/// <summary>
/// يحمّل من المورد الجزء الذي تحتاجه العملية فقط، وينفّذ فحوص الكتابة، ويفوّض التخزين للمستودع العام.
/// </summary>
public sealed class SupplierRepository(
    IBaseRepository<Supplier> repository, IBaseRepository<Product> products) : ISupplierRepository
{
    public Task<Supplier?> GetByIdAsync(Guid supplierId, SupplierParts parts, CancellationToken cancellationToken)
        => FindSupplierAsync(parts switch
        {
            SupplierParts.Contacts => repository.Query().Include(x => x.Contacts),
            SupplierParts.ReturnTerms => repository.Query().Include(x => x.ReturnTerms),
            _ => repository.Query()
        }, supplierId, cancellationToken);

    public Task<Supplier?> GetWithPricesAsync(Guid supplierId, Guid productId, CancellationToken cancellationToken)
        => FindSupplierAsync(
            repository.Query().Include(x => x.ProductPrices.Where(p => p.ProductId == productId)), supplierId, cancellationToken);

    public Task<Supplier?> GetWithIdentifiersAsync(Guid supplierId, Guid productId, CancellationToken cancellationToken)
        => FindSupplierAsync(
            repository.Query().Include(x => x.ProductIdentifiers.Where(i => i.ProductId == productId)), supplierId, cancellationToken);

    public Task<bool> ExistsByCodeAsync(string supplierCode, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.SupplierCode == supplierCode, cancellationToken);

    public Task<NewProductIdentifierChecks?> CheckNewIdentifierAsync(
        Guid supplierId, Guid productId, Guid? productUnitId, string? supplierProductCode, string? supplierBarcode,
        CancellationToken cancellationToken)
    {
        var used = repository.Query().Where(x => x.Id == supplierId).SelectMany(x => x.ProductIdentifiers);
        return products.Query().AsNoTracking()
            .Where(x => x.Id == productId && (productUnitId == null || x.Units.Any(u => u.Id == productUnitId)))
            .Select(x => new NewProductIdentifierChecks(
                supplierProductCode != null && used.Any(i => i.SupplierProductCode == supplierProductCode),
                supplierBarcode != null && used.Any(i => i.SupplierBarcode == supplierBarcode)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public void Add(Supplier supplier) => repository.Add(supplier);

    private static Task<Supplier?> FindSupplierAsync(IQueryable<Supplier> query, Guid supplierId, CancellationToken cancellationToken)
        => query.FirstOrDefaultAsync(x => x.Id == supplierId, cancellationToken);
}
