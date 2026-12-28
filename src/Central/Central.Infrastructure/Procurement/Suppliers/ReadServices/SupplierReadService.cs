using Central.Application.Procurement.Suppliers.DTOs;
using Central.Application.Procurement.Suppliers.Errors;
using Central.Application.Procurement.Suppliers.Filters;
using Central.Application.Procurement.Suppliers.ReadServices;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Central.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.Suppliers.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة الموردين وأسعارهم ورموز منتجاتهم بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class SupplierReadService(
    IBaseRepository<Supplier> suppliers, IBaseRepository<Product> products, IClock clock) : ISupplierReadService
{
    public async Task<Result<PagedResult<SupplierSummaryResponse>>> SearchAsync(
        SupplierFilter filter, CancellationToken cancellationToken)
    {
        var query = suppliers.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.SupplierCode.Contains(term) || x.LegalName.Contains(term));

        var page = await query.OrderBy(x => x.SupplierCode)
            .Select(x => new SupplierSummaryResponse(x.Id, x.SupplierCode, x.LegalName, x.Status))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SupplierSummaryResponse>>.Success(page);
    }

    public async Task<Result<SupplierResponse>> GetAsync(Guid supplierId, CancellationToken cancellationToken)
        => await suppliers.Query().AsNoTracking()
            .Where(x => x.Id == supplierId)
            .Select(x => new SupplierResponse(
                x.Id, x.SupplierCode, x.LegalName, x.ContactEmail, x.ContactPhone, x.Address, x.Status,
                x.ApprovedAtUtc, x.ApprovedByUserId, x.SuspendedAtUtc, x.SuspendedByUserId, x.SuspensionReason,
                x.Contacts.OrderBy(c => c.ContactName).ThenBy(c => c.Id)
                    .Select(c => new SupplierContactResponse(
                        c.Id, c.ContactName, c.Position, c.Phone, c.Email, c.Id == x.PrimaryContactId, c.IsActive))
                    .ToList(),
                x.ReturnTerms.OrderByDescending(t => t.Version)
                    .Select(t => new SupplierReturnTermsResponse(
                        t.Id, t.Version, SupplierReturnTerms.ReadReasons(t.AcceptedReasons), t.ReturnWindowDays,
                        t.GoodsConditionRequirements, t.PackagingRequirements, t.ExpiryRequirements,
                        t.TransportCostResponsibility, t.CompensationMethod, t.EffectiveFromUtc, t.EffectiveToUtc,
                        t.RecordedAtUtc, t.RecordedByUserId))
                    .ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<SupplierResponse>.Success(found)
            : Result<SupplierResponse>.Failure(SupplierErrors.NotFound(supplierId));

    public async Task<Result<PagedResult<SupplierProductPriceResponse>>> SearchPricesAsync(
        SupplierProductPriceFilter filter, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow.UtcDateTime;
        var query =
            from supplier in suppliers.Query().AsNoTracking()
            from price in supplier.ProductPrices
            join product in products.Query() on price.ProductId equals product.Id
            select new { Supplier = supplier, Price = price, Product = product };
        if (filter.SupplierId is { } supplierId)
            query = query.Where(x => x.Supplier.Id == supplierId);
        if (filter.ProductId is { } productId)
            query = query.Where(x => x.Price.ProductId == productId);
        if (filter.IsCurrent is { } isCurrent)
            query = query.Where(x => (x.Price.IsActive && x.Price.EffectiveFromUtc <= now
                && (x.Price.EffectiveToUtc == null || x.Price.EffectiveToUtc > now)) == isCurrent);

        var page = await query
            .OrderBy(x => x.Product.Sku).ThenBy(x => x.Supplier.SupplierCode)
            .ThenByDescending(x => x.Price.EffectiveFromUtc).ThenBy(x => x.Price.Id)
            .Select(x => new SupplierProductPriceResponse(
                x.Price.Id, x.Supplier.Id, x.Supplier.SupplierCode, x.Supplier.LegalName,
                x.Product.Id, x.Product.Sku, x.Product.Name, x.Price.ProductUnitId,
                x.Product.Units.Where(u => u.Id == x.Price.ProductUnitId).Select(u => u.Code).First(),
                x.Price.CurrencyCode, x.Price.UnitPurchasePrice,
                x.Price.EffectiveFromUtc, x.Price.EffectiveToUtc, x.Price.IsActive))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SupplierProductPriceResponse>>.Success(page);
    }

    public async Task<Result<PagedResult<SupplierProductIdentifierResponse>>> SearchIdentifiersAsync(
        SupplierProductIdentifierFilter filter, CancellationToken cancellationToken)
    {
        var query =
            from supplier in suppliers.Query().AsNoTracking()
            from identifier in supplier.ProductIdentifiers
            join product in products.Query() on identifier.ProductId equals product.Id
            select new { Supplier = supplier, Identifier = identifier, Product = product };
        if (filter.SupplierId is { } supplierId)
            query = query.Where(x => x.Supplier.Id == supplierId);
        if (filter.ProductId is { } productId)
            query = query.Where(x => x.Identifier.ProductId == productId);
        if (filter.IsActive is { } isActive)
            query = query.Where(x => x.Identifier.IsActive == isActive);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.Identifier.SupplierProductCode!.Contains(term) || x.Identifier.SupplierBarcode!.Contains(term));

        var page = await query
            .OrderBy(x => x.Product.Sku).ThenBy(x => x.Supplier.SupplierCode).ThenBy(x => x.Identifier.Id)
            .Select(x => new SupplierProductIdentifierResponse(
                x.Identifier.Id, x.Supplier.Id, x.Supplier.SupplierCode, x.Product.Id, x.Product.Sku, x.Product.Name,
                x.Identifier.ProductUnitId, x.Identifier.SupplierProductCode, x.Identifier.SupplierBarcode,
                x.Identifier.IsActive))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<SupplierProductIdentifierResponse>>.Success(page);
    }
}
