using Branch.Application.Procurement.BranchPurchaseOrders.DTOs;
using Branch.Application.Procurement.BranchPurchaseOrders.Errors;
using Branch.Application.Procurement.BranchPurchaseOrders.Filters;
using Branch.Application.Procurement.BranchPurchaseOrders.ReadServices;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Branch.Domain.Procurement.PurchaseReceipts;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Procurement.BranchPurchaseOrders.ReadServices;

/// <summary>
/// ينفّذ البحث عن أوامر شراء الفرع وقراءتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class BranchPurchaseOrderReadService(
    IBaseRepository<BranchPurchaseOrder> orders, IBaseRepository<BranchProduct> products,
    IBaseRepository<PurchaseReceipt> receipts) : IBranchPurchaseOrderReadService
{
    public async Task<Result<PagedResult<BranchPurchaseOrderSummaryResponse>>> SearchAsync(
        BranchPurchaseOrderFilter filter, CancellationToken cancellationToken)
    {
        var query = orders.Query().AsNoTracking();
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (SearchTerm.Normalize(filter.Search) is { } term)
            query = query.Where(x => x.PurchaseOrderNumber.Contains(term) || x.SupplierName.Contains(term));

        var page = await query.OrderByDescending(x => x.OrderDate).ThenByDescending(x => x.PurchaseOrderNumber)
            .Select(x => new BranchPurchaseOrderSummaryResponse(
                x.PurchaseOrderId, x.PurchaseOrderNumber, x.SupplierName, x.OrderDate, x.ExpectedDeliveryDate, x.Status))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchPurchaseOrderSummaryResponse>>.Success(page);
    }

    public async Task<Result<BranchPurchaseOrderResponse>> GetAsync(
        Guid purchaseOrderId, bool includePrices, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var receivedLines = receipts.Query().SelectMany(x => x.Lines);
        return await orders.Query().AsNoTracking()
            .Where(x => x.PurchaseOrderId == purchaseOrderId)
            .Select(x => new BranchPurchaseOrderResponse(
                x.PurchaseOrderId, x.PurchaseOrderNumber, x.SupplierId, x.SupplierName, x.OrderDate, x.ExpectedDeliveryDate,
                x.Status, x.RevisionNumber, x.CurrencyCode,
                x.Lines
                    .LeftJoin(allProducts, l => l.ProductId, p => p.ProductId, (l, p) => new
                    {
                        Line = l, Product = p,
                        Received = receivedLines.Where(r => r.PurchaseOrderLineId == l.PurchaseOrderLineId)
                            .Sum(r => r.ReceivedQuantity - r.ExcessQuantity)
                    })
                    .OrderBy(l => l.Product!.Sku).ThenBy(l => l.Line.Id)
                    .Select(l => new BranchPurchaseOrderLineResponse(
                        l.Line.PurchaseOrderLineId, l.Line.ProductId, l.Product!.Sku, l.Product!.Name, l.Line.ProductUnitId,
                        l.Product!.Units.Where(u => u.ProductUnitId == l.Line.ProductUnitId).Select(u => u.Code).FirstOrDefault(),
                        l.Line.SupplierProductCode, l.Line.OrderedQuantity, l.Received, l.Line.OrderedQuantity - l.Received,
                        includePrices ? l.Line.UnitPurchasePrice : null))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BranchPurchaseOrderResponse>.Success(found)
            : Result<BranchPurchaseOrderResponse>.Failure(BranchPurchaseOrderErrors.NotFound(purchaseOrderId));
    }
}
