using Branch.Application.Procurement.PurchaseReceipts.DTOs;
using Branch.Application.Procurement.PurchaseReceipts.Errors;
using Branch.Application.Procurement.PurchaseReceipts.Filters;
using Branch.Application.Procurement.PurchaseReceipts.ReadServices;
using Branch.Domain.Inventory.Warehouses;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Branch.Domain.Procurement.PurchaseReceipts;
using Branch.Domain.ProductCatalog.BranchProducts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Procurement.PurchaseReceipts.ReadServices;

/// <summary>
/// ينفّذ البحث عن استلامات الفرع وقراءتها بإسقاط مباشر ودون تتبّع.
/// </summary>
public sealed class PurchaseReceiptReadService(
    IBaseRepository<PurchaseReceipt> receipts,
    IBaseRepository<BranchPurchaseOrder> orders,
    IBaseRepository<BranchProduct> products,
    IBaseRepository<Warehouse> warehouses) : IPurchaseReceiptReadService
{
    public async Task<Result<PagedResult<PurchaseReceiptSummaryResponse>>> SearchAsync(
        PurchaseReceiptFilter filter, CancellationToken cancellationToken)
    {
        var query = receipts.Query().AsNoTracking().Where(x => x.PurchaseOrderId != null);
        if (filter.PurchaseOrderId is { } orderId)
            query = query.Where(x => x.PurchaseOrderId == orderId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);

        var page = await query.OrderByDescending(x => x.ReceivedAtUtc).ThenBy(x => x.Id)
            .LeftJoin(orders.Query(), x => x.PurchaseOrderId, o => o.PurchaseOrderId, (x, o) => new PurchaseReceiptSummaryResponse(
                x.Id, x.PurchaseOrderId!.Value, o!.PurchaseOrderNumber, o!.SupplierName, x.DeliveryNoteNumber, x.ReceivedAtUtc!.Value, x.Status))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<PurchaseReceiptSummaryResponse>>.Success(page);
    }

    public async Task<Result<PurchaseReceiptResponse>> GetAsync(
        Guid purchaseReceiptId, bool includeCosts, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var locations = warehouses.Query().SelectMany(x => x.Locations);
        return await receipts.Query().AsNoTracking()
            .Where(x => x.Id == purchaseReceiptId && x.PurchaseOrderId != null)
            .LeftJoin(orders.Query(), x => x.PurchaseOrderId, o => o.PurchaseOrderId, (x, o) => new { Receipt = x, Order = o })
            .Select(x => new PurchaseReceiptResponse(
                x.Receipt.Id, x.Receipt.PurchaseOrderId!.Value, x.Order!.PurchaseOrderNumber, x.Receipt.SupplierId, x.Order!.SupplierName,
                x.Receipt.DeliveryNoteNumber, x.Receipt.ReceivedAtUtc!.Value, x.Receipt.ReceivedByEmployeeId!.Value, x.Receipt.Status,
                x.Receipt.ExcessDecidedAtUtc, x.Receipt.ExcessReturnedAtUtc,
                x.Receipt.Lines
                    .LeftJoin(allProducts, l => l.ProductId, p => p.ProductId, (l, p) => new { Line = l, Product = p })
                    .OrderBy(l => l.Product!.Sku).ThenBy(l => l.Line.ExpiryDate).ThenBy(l => l.Line.Id)
                    .Select(l => new PurchaseReceiptLineResponse(
                        l.Line.Id, l.Line.PurchaseOrderLineId, l.Line.ProductId, l.Product!.Sku, l.Product!.Name,
                        l.Product!.Units.Where(u => u.ProductUnitId == l.Line.ProductUnitId).Select(u => u.Code).FirstOrDefault(),
                        l.Line.OrderedQuantitySnapshot, l.Line.ReceivedQuantity, l.Line.ExcessQuantity, l.Line.AcceptedQuantity,
                        l.Line.ExpiryDate, l.Line.BatchCode, locations.Where(w => w.Id == l.Line.WarehouseLocationId).Select(w => w.Code).First(),
                        includeCosts ? l.Line.UnitCost : null))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<PurchaseReceiptResponse>.Success(found)
            : Result<PurchaseReceiptResponse>.Failure(PurchaseReceiptErrors.NotFound(purchaseReceiptId));
    }
}
