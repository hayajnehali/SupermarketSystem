using Central.Application.Procurement.BranchPurchaseReceipts.DTOs;
using Central.Application.Procurement.BranchPurchaseReceipts.Errors;
using Central.Application.Procurement.BranchPurchaseReceipts.Filters;
using Central.Application.Procurement.BranchPurchaseReceipts.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.PurchaseReceiptReviews;
using Central.Domain.Procurement.Suppliers;
using Central.Domain.ProductCatalog.Products;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.BranchPurchaseReceipts.ReadServices;

/// <summary>
/// ينفّذ البحث في استلامات الفروع وقراءتها، ويقرأ قرارات الزيادة لإرسالها إلى الفرع.
/// </summary>
public sealed class BranchPurchaseReceiptReadService(
    IBaseRepository<BranchPurchaseReceipt> receipts,
    IBaseRepository<PurchaseReceiptReview> reviews,
    IBaseRepository<PurchaseOrder> orders,
    IBaseRepository<Supplier> suppliers,
    IBaseRepository<Branch> branches,
    IBaseRepository<Employee> employees,
    IBaseRepository<Product> products) : IBranchPurchaseReceiptReadService
{
    public async Task<Result<PagedResult<BranchPurchaseReceiptSummaryResponse>>> SearchAsync(
        BranchPurchaseReceiptFilter filter, CancellationToken cancellationToken)
    {
        var query = receipts.Query().AsNoTracking();
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.BranchId == branchId);
        if (filter.PurchaseOrderId is { } orderId)
            query = query.Where(x => x.PurchaseOrderId == orderId);
        if (filter.AwaitsDecision is { } awaits)
            query = query.Where(x => (x.ExcessDecidedAtUtc == null && x.Lines.Any(l => l.ExcessQuantity > 0)) == awaits);
        if (filter.HasOrderConflict is { } conflict)
            query = query.Where(x => x.HasOrderConflict == conflict);
        if (filter.ReceivedFromUtc is { } from)
            query = query.Where(x => x.ReceivedAtUtc >= from);
        if (filter.ReceivedToUtc is { } to)
            query = query.Where(x => x.ReceivedAtUtc < to);

        var page = await query.OrderByDescending(x => x.ReceivedAtUtc).ThenBy(x => x.Id)
            .Join(orders.Query(), x => x.PurchaseOrderId, o => o.Id, (x, o) => new { Receipt = x, Order = o })
            .Join(suppliers.Query(), x => x.Order.SupplierId, s => s.Id, (x, s) => new { x.Receipt, x.Order, Supplier = s })
            .Join(branches.Query(), x => x.Receipt.BranchId, b => b.Id, (x, b) => new BranchPurchaseReceiptSummaryResponse(
                x.Receipt.PurchaseReceiptId, b.Id, b.Name, x.Order.Id, x.Order.PurchaseOrderNumber, x.Supplier.LegalName,
                x.Receipt.DeliveryNoteNumber, x.Receipt.ReceivedAtUtc,
                x.Receipt.ExcessDecidedAtUtc == null && x.Receipt.Lines.Any(l => l.ExcessQuantity > 0), x.Receipt.HasOrderConflict))
            .ToPagedResultAsync(filter, cancellationToken);
        return Result<PagedResult<BranchPurchaseReceiptSummaryResponse>>.Success(page);
    }

    public async Task<Result<BranchPurchaseReceiptResponse>> GetAsync(Guid purchaseReceiptId, CancellationToken cancellationToken)
    {
        var allProducts = products.Query();
        var decisions = reviews.Query().Where(x => x.SourcePurchaseReceiptId == purchaseReceiptId).SelectMany(x => x.Decisions);
        var allEmployees = employees.Query();
        return await receipts.Query().AsNoTracking()
            .Where(x => x.PurchaseReceiptId == purchaseReceiptId)
            .Join(orders.Query(), x => x.PurchaseOrderId, o => o.Id, (x, o) => new { Receipt = x, Order = o })
            .Join(suppliers.Query(), x => x.Order.SupplierId, s => s.Id, (x, s) => new { x.Receipt, x.Order, Supplier = s })
            .Join(branches.Query(), x => x.Receipt.BranchId, b => b.Id, (x, b) => new { x.Receipt, x.Order, x.Supplier, Branch = b })
            .Select(x => new BranchPurchaseReceiptResponse(
                x.Receipt.PurchaseReceiptId, x.Branch.Id, x.Branch.Name, x.Order.Id, x.Order.PurchaseOrderNumber,
                x.Receipt.PurchaseOrderRevisionNumber, x.Supplier.LegalName, x.Receipt.DeliveryNoteNumber, x.Receipt.ReceivedAtUtc,
                x.Receipt.ReceivedByEmployeeId,
                allEmployees.Where(e => e.Id == x.Receipt.ReceivedByEmployeeId).Select(e => e.FullName).FirstOrDefault(),
                x.Receipt.ExcessDecidedAtUtc == null && x.Receipt.Lines.Any(l => l.ExcessQuantity > 0), x.Receipt.HasOrderConflict,
                x.Receipt.ExcessDecidedAtUtc,
                decisions.OrderBy(d => d.DecidedAtUtc).Select(d => (Guid?)d.DecidedByUserId).FirstOrDefault(),
                decisions.OrderBy(d => d.DecidedAtUtc).Select(d => d.Reason).FirstOrDefault(),
                x.Receipt.ExcessReturnedAtUtc,
                x.Receipt.Lines
                    .Join(allProducts, l => l.ProductId, p => p.Id, (l, p) => new { Line = l, Product = p })
                    .OrderBy(l => l.Product.Sku).ThenBy(l => l.Line.ExpiryDate).ThenBy(l => l.Line.Id)
                    .Select(l => new BranchPurchaseReceiptLineResponse(
                        l.Line.PurchaseReceiptLineId, l.Line.PurchaseOrderLineId, l.Product.Id, l.Product.Sku, l.Product.Name,
                        l.Product.Units.Where(u => u.Id == l.Line.ProductUnitId).Select(u => u.Code).First(), l.Line.ReceivedQuantity,
                        l.Line.ExcessQuantity, l.Line.ApprovedExcessQuantity, l.Line.UnitCost, l.Line.ExpiryDate, l.Line.BatchCode))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<BranchPurchaseReceiptResponse>.Success(found)
            : Result<BranchPurchaseReceiptResponse>.Failure(BranchPurchaseReceiptErrors.NotFound(purchaseReceiptId));
    }

    public async Task<Result<ChangesResponse<PurchaseReceiptDecisionContent>>> GetDecisionChangesAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken)
    {
        var decided = receipts.Query().AsNoTracking().Where(x => x.BranchId == branchId && x.ExcessDecidedAtUtc != null);
        var page = await ChangeFeed.ReadChangedPageAsync(decided,
            decided.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) }),
            request.KnownSequence, cancellationToken);
        var items = page.AggregateIds.Count == 0 ? [] : await decided
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.Id)
            .Select(x => new PurchaseReceiptDecisionContent(
                x.PurchaseReceiptId, x.ExcessDecidedAtUtc!.Value,
                x.Lines.Where(l => l.ApprovedExcessQuantity != null)
                    .Select(l => new PurchaseReceiptLineDecisionContent(l.PurchaseReceiptLineId, l.ApprovedExcessQuantity!.Value)).ToList()))
            .ToListAsync(cancellationToken);
        return Result<ChangesResponse<PurchaseReceiptDecisionContent>>.Success(new(branchId, page.Sequence, page.HasMore, items));
    }
}
