using Branch.Application.CentralConnection;
using Branch.Application.Inventory.InventoryBalances.Repositories;
using Branch.Application.Inventory.InventoryBatches.Repositories;
using Branch.Application.Procurement.PurchaseReceipts.Models;
using Branch.Application.Procurement.PurchaseReceipts.ReadServices;
using Branch.Application.Procurement.PurchaseReceipts.Repositories;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Procurement.PurchaseReceipts.Services;

/// <summary>
/// يرسل استلامات الفرع إلى المركز، ويطبّق قرار المركز في الكميات الزائدة على المخزون.
/// </summary>
public sealed class PurchaseReceiptSyncService(
    ICentralConnection central,
    IPurchaseReceiptChangeReadService changes,
    IPurchaseReceiptRepository receipts,
    IInventoryBatchRepository batches,
    IInventoryBalanceRepository balances,
    BranchToCentralSync branchToCentral,
    CentralToBranchSync centralToBranch,
    IClock clock)
{
    /// <summary>Sends one page of new or changed receipts from the branch to Central.</summary>
    public Task<Result<SyncPageResult>> SendReceiptsToCentralAsync(CancellationToken cancellationToken = default)
        => branchToCentral.CopyPageAsync<PurchaseReceiptContent>(
            streamName: ContractNames.PurchaseReceiptSubmitted,
            readFromBranch: changes.GetChangedReceiptsAsync,
            getRecordId: fromBranch => fromBranch.PurchaseReceiptId,
            sendToCentral: central.SendPurchaseReceiptsAsync,
            cancellationToken);

    /// <summary>Copies one page of decisions from Central to the branch.</summary>
    public Task<Result<SyncPageResult>> CopyExcessDecisionsFromCentralAsync(CancellationToken cancellationToken = default)
        => centralToBranch.CopyPageAsync(new CentralToBranchInstructions<PurchaseReceiptDecisionContent, ReceiptDecisionTarget>(
            StreamName: ContractNames.PurchaseReceiptDecisionIssued,
            AskCentral: central.GetPurchaseReceiptDecisionChangesAsync,
            GetRecordId: fromCentral => fromCentral.PurchaseReceiptId,
            FindInBranch: LoadReceiptsWithExcessBalancesAsync,
            // A decision always belongs to a receipt that the branch made, so nothing is ever created here.
            CreateForBranch: fromCentral => throw new ArgumentException($"Purchase receipt '{fromCentral.PurchaseReceiptId}' does not exist in this branch."),
            UpdateInBranch: ApplyExcessDecision,
            AddToBranch: _ => { }), cancellationToken);

    private async Task<IReadOnlyDictionary<Guid, ReceiptDecisionTarget>> LoadReceiptsWithExcessBalancesAsync(
        IReadOnlyCollection<Guid> receiptIds, CancellationToken cancellationToken)
    {
        var found = await receipts.GetByIdsAsync(receiptIds, cancellationToken);
        var lines = found.SelectMany(x => x.Lines).Where(x => x.ExcessQuantity > 0).ToArray();
        var sources = await batches.GetByReceiptLineIdsAsync([.. lines.Select(x => x.Id)], cancellationToken);
        var stock = (await balances.GetByBatchesAsync([.. sources.Values.Select(x => x.Id)], cancellationToken)).ToLookup(x => x.InventoryBatchId);
        return found.ToDictionary(x => x.Id, x => new ReceiptDecisionTarget(x, x.Lines.Where(l => l.ExcessQuantity > 0)
            .ToDictionary(l => l.Id, l => stock[sources[l.Id].Id].Single(b => b.WarehouseLocationId == l.WarehouseLocationId))));
    }

    private void ApplyExcessDecision(ReceiptDecisionTarget target, PurchaseReceiptDecisionContent decision)
    {
        var approved = target.Receipt.ApplyExcessDecision(
            decision.Lines.ToDictionary(x => x.PurchaseReceiptLineId, x => x.ApprovedExcessQuantity), decision.DecidedAtUtc);
        foreach (var (line, quantity) in approved)
            target.Balances[line.Id].RestoreOtherAvailable(line.ToBaseUnits(quantity), clock.UtcNow.UtcDateTime);
    }
}
