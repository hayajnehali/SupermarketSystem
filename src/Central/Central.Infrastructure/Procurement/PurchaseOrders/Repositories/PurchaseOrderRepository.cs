using Central.Application.Procurement.PurchaseOrders.Models;
using Central.Application.Procurement.PurchaseOrders.Repositories;
using Central.Domain.Organization.Branches;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.PurchaseOrders.Repositories;

/// <summary>
/// يحمّل أمر الشراء للتعديل، ويقرأ ما يشير إليه من مورد وفرع ووحدات وأسعار في استعلام واحد.
/// </summary>
public sealed class PurchaseOrderRepository(
    IBaseRepository<PurchaseOrder> repository,
    IBaseRepository<Supplier> suppliers,
    IBaseRepository<Branch> branches,
    IBaseRepository<Product> products) : IPurchaseOrderRepository
{
    public Task<PurchaseOrder?> GetByIdAsync(Guid purchaseOrderId, CancellationToken cancellationToken)
        => repository.GetByIdAsync(purchaseOrderId, cancellationToken);

    public Task<PurchaseOrder?> GetWithLinesAsync(Guid purchaseOrderId, CancellationToken cancellationToken)
        => repository.Query().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == purchaseOrderId, cancellationToken);

    public Task<PurchaseOrderReferences?> GetReferencesAsync(
        Guid supplierId, Guid branchId, IReadOnlyCollection<Guid> productUnitIds, DateTime atUtc,
        CancellationToken cancellationToken)
    {
        var allBranches = branches.Query();
        var units = products.Query()
            .Where(x => x.Status == ProductStatus.Active)
            .SelectMany(x => x.Units)
            .Where(x => x.IsActive && productUnitIds.Contains(x.Id));
        return suppliers.Query().AsNoTracking()
            .Where(x => x.Id == supplierId)
            .Select(x => new PurchaseOrderReferences(
                x.Status == SupplierStatus.Approved,
                allBranches.Any(b => b.Id == branchId && b.Status == BranchStatus.Active),
                units.Select(u => new PurchasableUnit(
                    u.ProductId,
                    u.Id,
                    u.QuantityPrecision,
                    x.ProductPrices
                        .Where(p => p.ProductUnitId == u.Id && p.IsActive && p.EffectiveFromUtc <= atUtc
                            && (p.EffectiveToUtc == null || p.EffectiveToUtc > atUtc))
                        .Select(p => (decimal?)p.UnitPurchasePrice)
                        .FirstOrDefault(),
                    // A code recorded for this unit comes before one recorded for the whole product.
                    x.ProductIdentifiers
                        .Where(i => i.IsActive && i.SupplierProductCode != null && i.ProductId == u.ProductId
                            && (i.ProductUnitId == u.Id || i.ProductUnitId == null))
                        .OrderByDescending(i => i.ProductUnitId != null).ThenByDescending(i => i.CreatedAtUtc).ThenBy(i => i.Id)
                        .Select(i => i.SupplierProductCode)
                        .FirstOrDefault()))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Split query: the lines and the revisions are independent lists.
    public async Task<IReadOnlyDictionary<Guid, PurchaseOrder>> GetWithLinesAndRevisionsAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Include(x => x.Lines)
            .Include(x => x.Revisions).ThenInclude(x => x.Lines)
            .Where(x => purchaseOrderIds.Contains(x.Id))
            .AsSplitQuery()
            .ToDictionaryAsync(x => x.Id, cancellationToken);

    public void Add(PurchaseOrder order) => repository.Add(order);
}
