using Central.Application.Abstractions;
using Central.Application.Procurement.BranchPurchaseReceipts.Repositories;
using Central.Application.Procurement.PurchaseOrders.Repositories;
using Central.Domain.Procurement.BranchPurchaseReceipts;
using Central.Domain.Procurement.PurchaseOrders;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Services;

/// <summary>
/// يحفظ استلامات الفرع المتصل ويحدّث حالة أوامر الشراء؛ الاستلام المكرر لا يغيّر شيئاً، وغير السليم يُرفض وحده (TD-05 وTD-63).
/// </summary>
public sealed class BranchPurchaseReceiptUploadService(
    IBranchPurchaseReceiptRepository receipts, IPurchaseOrderRepository orders, ICentralUnitOfWork unitOfWork, ICurrentActor actor)
{
    public async Task<Result<UploadResponse>> StoreReceiptsAsync(
        UploadRequest<PurchaseReceiptContent> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var branchId = actor.RequireBranchId();
        var known = await receipts.GetByReceiptIdsAsync([.. request.Items.Select(x => x.PurchaseReceiptId)], cancellationToken);
        var orderIds = request.Items.Select(x => x.PurchaseOrderId).Distinct().ToArray();
        var ordersById = await orders.GetWithLinesAndRevisionsAsync(orderIds, cancellationToken);
        var received = (await receipts.GetReceivedQuantitiesAsync(orderIds, cancellationToken))
            .GroupBy(x => x.PurchaseOrderId)
            .ToDictionary(x => x.Key, x => x.ToDictionary(l => l.PurchaseOrderLineId, l => l.Quantity));

        var refused = new List<RefusedRecord>();
        foreach (var item in request.Items)
        {
            try
            {
                if (known.TryGetValue(item.PurchaseReceiptId, out var receipt))
                {
                    if (receipt.BranchId != branchId)
                        throw new ArgumentException("The receipt belongs to another branch.");
                    receipt.RecordExcessReturn(item.ExcessReturnedAtUtc);
                }
                else
                {
                    if (!ordersById.TryGetValue(item.PurchaseOrderId, out var order) || order.BranchId != branchId)
                        throw new ArgumentException("The purchase order does not exist for this branch.");
                    received.TryAdd(order.Id, []);
                    receipts.Add(CreateReceiptAndUpdateOrder(item, order, branchId, received[order.Id]));
                }
            }
            // Only this record is wrong, so the others of the page are stored.
            catch (ArgumentException exception)
            {
                refused.Add(new RefusedRecord(item.PurchaseReceiptId, exception.Message));
            }
        }

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<UploadResponse>.Success(new UploadResponse(refused))
            : Result<UploadResponse>.Failure(commit.Errors);
    }

    private static BranchPurchaseReceipt CreateReceiptAndUpdateOrder(
        PurchaseReceiptContent item, PurchaseOrder order, Guid branchId, Dictionary<Guid, decimal> receivedByLine)
    {
        // Every approved revision is kept, so a receipt for an earlier one can still be checked.
        var ordered = order.Revisions.SingleOrDefault(x => x.RevisionNumber == item.PurchaseOrderRevisionNumber)?.Lines
            .ToDictionary(x => x.PurchaseOrderLineId)
            ?? throw new ArgumentException("The order has no such revision.");
        if (item.Lines.Any(x => !ordered.TryGetValue(x.PurchaseOrderLineId, out var line)
            || line.ProductId != x.ProductId || line.ProductUnitId != x.ProductUnitId))
            throw new ArgumentException("A line does not match the order.");

        var total = new Dictionary<Guid, decimal>(receivedByLine);
        foreach (var line in item.Lines)
            total[line.PurchaseOrderLineId] = total.GetValueOrDefault(line.PurchaseOrderLineId) + line.ReceivedQuantity - line.ExcessQuantity;
        var isCurrent = order.CurrentRevisionNumber == item.PurchaseOrderRevisionNumber
            && order.Status is not PurchaseOrderStatus.Cancelled;
        // The receipt checks its own content first, so a refused one does not change the order.
        var receipt = BranchPurchaseReceipt.CreateFromBranch(item.PurchaseReceiptId, branchId, order.Id, item.PurchaseOrderRevisionNumber,
            item.DeliveryNoteNumber, item.ReceivedAtUtc, item.ReceivedByEmployeeId, !isCurrent,
            [.. item.Lines.Select(x => new BranchPurchaseReceiptItem(x.PurchaseReceiptLineId, x.PurchaseOrderLineId, x.ProductId, x.ProductUnitId,
                x.ReceivedQuantity, x.ExcessQuantity, x.UnitCost, x.ExpiryDate, x.BatchCode))]);
        receipt.RecordExcessReturn(item.ExcessReturnedAtUtc);
        order.UpdateReceivingStatus(item.PurchaseOrderRevisionNumber, total);
        foreach (var (lineId, quantity) in total)
            receivedByLine[lineId] = quantity;
        return receipt;
    }
}
