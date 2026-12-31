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
    ICentralConnection central, IBranchPurchaseOrderRepository orders, CentralToBranchSync centralToBranch)
{
    /// <summary>Copies one page from Central to the branch.</summary>
    public Task<Result<SyncPageResult>> CopyPurchaseOrdersFromCentralAsync(CancellationToken cancellationToken = default)
        => centralToBranch.CopyPageAsync(new CentralToBranchInstructions<PurchaseOrderContent, BranchPurchaseOrder>(
            StreamName: ContractNames.PurchaseOrderApproved,
            AskCentral: central.GetPurchaseOrderChangesAsync,
            GetRecordId: fromCentral => fromCentral.PurchaseOrderId,
            FindInBranch: orders.GetByPurchaseOrderIdsAsync,
            CreateForBranch: fromCentral => BranchPurchaseOrder.CreateFromCentral(
                fromCentral.PurchaseOrderId, ToDetails(fromCentral), ToItems(fromCentral)),
            UpdateInBranch: (inBranch, fromCentral) => inBranch.Update(ToDetails(fromCentral), ToItems(fromCentral)),
            AddToBranch: orders.Add), cancellationToken);

    private static BranchPurchaseOrderDetails ToDetails(PurchaseOrderContent item) => new(
        item.PurchaseOrderNumber, item.SupplierId, item.SupplierName, item.OrderDate, item.ExpectedDeliveryDate,
        (BranchPurchaseOrderStatus)item.Status, item.RevisionNumber, item.CurrencyCode);

    private static BranchPurchaseOrderItem[] ToItems(PurchaseOrderContent item) =>
        [.. item.Lines.Select(x => new BranchPurchaseOrderItem(
            x.PurchaseOrderLineId, x.ProductId, x.ProductUnitId, x.SupplierProductCode, x.OrderedQuantity, x.UnitPurchasePrice))];
}
