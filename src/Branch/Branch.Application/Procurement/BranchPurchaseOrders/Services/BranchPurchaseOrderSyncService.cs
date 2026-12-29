using Branch.Application.CentralConnection;
using Branch.Application.Procurement.BranchPurchaseOrders.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Branch.Domain.Procurement.BranchPurchaseOrders;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchReferenceData;

namespace Branch.Application.Procurement.BranchPurchaseOrders.Services;

/// <summary>
/// يستلم من المركز أوامر الشراء المعتمدة للفرع عند اعتمادها أو تعديلها أو إلغائها.
/// </summary>
public sealed class BranchPurchaseOrderSyncService(
    ICentralConnection central, IBranchPurchaseOrderRepository orders, ChangeReceiver receiver)
{
    /// <summary>Receives one page.</summary>
    public Task<Result<ReceivedChanges>> SynchronizeAsync(CancellationToken cancellationToken = default)
        => receiver.ReceiveAsync(new ChangeStream<PurchaseOrderContent, BranchPurchaseOrder>(
            ContractNames.PurchaseOrderApproved,
            central.GetPurchaseOrderChangesAsync,
            item => item.PurchaseOrderId,
            orders.GetByPurchaseOrderIdsAsync,
            item => BranchPurchaseOrder.Receive(item.PurchaseOrderId, ToDetails(item), ToItems(item)),
            (order, item) => order.Update(ToDetails(item), ToItems(item)),
            orders.Add), cancellationToken);

    private static BranchPurchaseOrderDetails ToDetails(PurchaseOrderContent item) => new(
        item.PurchaseOrderNumber, item.SupplierId, item.SupplierName, item.OrderDate, item.ExpectedDeliveryDate,
        (BranchPurchaseOrderStatus)item.Status, item.RevisionNumber, item.CurrencyCode);

    private static BranchPurchaseOrderItem[] ToItems(PurchaseOrderContent item) =>
        [.. item.Lines.Select(x => new BranchPurchaseOrderItem(
            x.PurchaseOrderLineId, x.ProductId, x.ProductUnitId, x.SupplierProductCode, x.OrderedQuantity, x.UnitPurchasePrice))];
}
