using Central.Application.Procurement.PurchaseOrders.DTOs;
using Central.Application.Procurement.PurchaseOrders.Errors;
using Central.Application.Procurement.PurchaseOrders.Filters;
using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.PurchaseOrders.ReadServices;

/// <summary>
/// ينفّذ استعلامات قراءة أوامر الشراء ونسخها المعتمدة بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class PurchaseOrderReadService(
    IBaseRepository<PurchaseOrder> orders,
    IBaseRepository<Supplier> suppliers,
    IBaseRepository<Branch> branches,
    IBaseRepository<Product> products,
    IBaseRepository<BranchPurchaseReceipt> receipts) : IPurchaseOrderReadService
{
    public async Task<Result<PagedResult<PurchaseOrderSummaryResponse>>> SearchAsync(
        PurchaseOrderFilter filter, CancellationToken cancellationToken)
    {
        var query = orders.Query().AsNoTracking();
        if (filter.SupplierId is { } supplierId)
            query = query.Where(x => x.SupplierId == supplierId);
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.BranchId == branchId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.OrderedFrom is { } from)
            query = query.Where(x => x.OrderDate >= from);
        if (filter.OrderedTo is { } to)
            query = query.Where(x => x.OrderDate <= to);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.PurchaseOrderNumber.Contains(term));

        var page = await query
            .OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.PurchaseOrderNumber)
            .Join(suppliers.Query(), x => x.SupplierId, s => s.Id, (x, s) => new { Order = x, Supplier = s })
            .Join(branches.Query(), x => x.Order.BranchId, b => b.Id, (x, b) => new PurchaseOrderSummaryResponse(
                x.Order.Id, x.Order.PurchaseOrderNumber, x.Supplier.Id, x.Supplier.LegalName, b.Id, b.Name,
                x.Order.OrderDate, x.Order.ExpectedDeliveryDate, x.Order.Status, x.Order.CurrencyCode, x.Order.Subtotal))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<PurchaseOrderSummaryResponse>>.Success(page);
    }

    public async Task<Result<PurchaseOrderResponse>> GetAsync(Guid purchaseOrderId, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var receivedLines = receipts.Query().SelectMany(x => x.Lines);
        return await orders.Query().AsNoTracking()
            .Where(x => x.Id == purchaseOrderId)
            .Join(suppliers.Query(), x => x.SupplierId, s => s.Id, (x, s) => new { Order = x, Supplier = s })
            .Join(branches.Query(), x => x.Order.BranchId, b => b.Id, (x, b) => new { x.Order, x.Supplier, Branch = b })
            .Select(x => new PurchaseOrderResponse(
                x.Order.Id, x.Order.PurchaseOrderNumber, x.Supplier.Id, x.Supplier.SupplierCode, x.Supplier.LegalName,
                x.Branch.Id, x.Branch.BranchCode, x.Branch.Name, x.Order.OrderDate, x.Order.ExpectedDeliveryDate,
                x.Order.Terms, x.Order.Status, x.Order.CurrencyCode, x.Order.Subtotal, x.Order.CurrentRevisionNumber,
                x.Order.CreatedByUserId, x.Order.CreatedAtUtc, x.Order.ApprovedByUserId, x.Order.ApprovedAtUtc,
                x.Order.CancelledByUserId, x.Order.CancelledAtUtc, x.Order.CancellationReason,
                x.Order.Lines
                    .Join(allProducts, l => l.ProductId, p => p.Id, (l, p) => new { Line = l, Product = p })
                    .OrderBy(l => l.Product.Sku).ThenBy(l => l.Line.Id)
                    .Select(l => new PurchaseOrderLineResponse(
                        l.Line.Id, l.Product.Id, l.Product.Sku, l.Product.Name, l.Line.ProductUnitId,
                        l.Product.Units.Where(u => u.Id == l.Line.ProductUnitId).Select(u => u.Code).First(),
                        l.Line.SupplierProductCodeSnapshot, l.Line.OrderedQuantity,
                        receivedLines.Where(r => r.PurchaseOrderLineId == l.Line.Id).Sum(r => r.ReceivedQuantity - r.ExcessQuantity),
                        l.Line.UnitPurchasePrice, l.Line.LineTotal))
                    .ToList(),
                x.Order.Revisions.OrderByDescending(r => r.RevisionNumber)
                    .Select(r => new PurchaseOrderRevisionSummaryResponse(
                        r.RevisionNumber, r.Subtotal, r.ApprovedByUserId, r.ApprovedAtUtc))
                    .ToList()))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<PurchaseOrderResponse>.Success(found)
            : Result<PurchaseOrderResponse>.Failure(PurchaseOrderErrors.NotFound(purchaseOrderId));
    }

    public async Task<Result<PurchaseOrderRevisionResponse>> GetRevisionAsync(
        Guid purchaseOrderId, int revisionNumber, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var receivedLines = receipts.Query().SelectMany(x => x.Lines);
        return await orders.Query().AsNoTracking()
            .Where(x => x.Id == purchaseOrderId)
            .SelectMany(x => x.Revisions)
            .Where(x => x.RevisionNumber == revisionNumber)
            .Select(x => new PurchaseOrderRevisionResponse(
                x.RevisionNumber, x.Subtotal, x.ApprovedByUserId, x.ApprovedAtUtc,
                x.Lines
                    .Join(allProducts, l => l.ProductId, p => p.Id, (l, p) => new { Line = l, Product = p })
                    .OrderBy(l => l.Product.Sku).ThenBy(l => l.Line.PurchaseOrderLineId)
                    .Select(l => new PurchaseOrderLineResponse(
                        l.Line.PurchaseOrderLineId, l.Product.Id, l.Product.Sku, l.Product.Name, l.Line.ProductUnitId,
                        l.Product.Units.Where(u => u.Id == l.Line.ProductUnitId).Select(u => u.Code).First(),
                        l.Line.SupplierProductCodeSnapshot, l.Line.OrderedQuantity,
                        receivedLines.Where(r => r.PurchaseOrderLineId == l.Line.PurchaseOrderLineId).Sum(r => r.ReceivedQuantity - r.ExcessQuantity),
                        l.Line.UnitPurchasePrice, l.Line.LineTotal))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<PurchaseOrderRevisionResponse>.Success(found)
            : Result<PurchaseOrderRevisionResponse>.Failure(PurchaseOrderErrors.RevisionNotFound(revisionNumber));
    }
}
