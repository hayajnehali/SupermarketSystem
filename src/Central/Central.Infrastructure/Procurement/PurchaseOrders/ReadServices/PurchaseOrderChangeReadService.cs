using Central.Application.Procurement.PurchaseOrders.ReadServices;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.Suppliers;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchReferenceData;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Procurement.PurchaseOrders.ReadServices;

/// <summary>
/// يقرأ أوامر الشراء المعتمدة لفرع واحد التي تغيّرت، لإرسالها إليه.
/// </summary>
public sealed class PurchaseOrderChangeReadService(
    IBaseRepository<PurchaseOrder> orders, IBaseRepository<Supplier> suppliers) : IPurchaseOrderChangeReadService
{
    public async Task<Result<ChangesResponse<PurchaseOrderContent>>> GetChangedPurchaseOrdersAsync(
        Guid branchId, ChangesRequest request, CancellationToken cancellationToken)
    {
        // Only an approval creates a revision, so this leaves out drafts and drafts that were cancelled.
        var approved = orders.Query().AsNoTracking().Where(x => x.BranchId == branchId && x.CurrentRevisionNumber != null);
        // Approval, amendment and cancellation all change the row of the order itself.
        var changes = approved.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) });
        var page = await ChangeFeed.ReadChangedPageAsync(approved, changes, request.KnownSequence, cancellationToken);

        // The lines of an order that is no longer a draft are those of its last approved revision.
        var items = page.AggregateIds.Count == 0 ? [] : await approved
            .Where(x => page.AggregateIds.Contains(x.Id))
            .Join(suppliers.Query(), x => x.SupplierId, s => s.Id, (x, s) => new { Order = x, s.LegalName })
            .OrderBy(x => x.Order.Id)
            .Select(x => new PurchaseOrderContent(
                x.Order.Id, x.Order.PurchaseOrderNumber, x.Order.SupplierId, x.LegalName, x.Order.OrderDate,
                x.Order.ExpectedDeliveryDate, (byte)x.Order.Status, x.Order.CurrentRevisionNumber!.Value, x.Order.CurrencyCode,
                x.Order.Lines.Select(l => new PurchaseOrderLineContent(
                    l.Id, l.ProductId, l.ProductUnitId, l.SupplierProductCodeSnapshot, l.OrderedQuantity, l.UnitPurchasePrice)).ToList()))
            .ToListAsync(cancellationToken);
        return Result<ChangesResponse<PurchaseOrderContent>>.Success(new(branchId, page.Sequence, page.HasMore, items));
    }
}
