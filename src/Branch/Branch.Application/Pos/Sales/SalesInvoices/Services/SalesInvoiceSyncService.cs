using Branch.Application.CentralConnection;
using Branch.Application.Pos.Sales.SalesInvoices.ReadServices;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Pos.Sales.SalesInvoices.Services;

/// <summary>
/// يرسل فواتير الفرع المكتملة إلى المركز.
/// </summary>
public sealed class SalesInvoiceSyncService(
    ICentralConnection central, ISalesInvoiceChangeReadService changes, BranchToCentralSync branchToCentral)
{
    /// <summary>Sends one page of new invoices from the branch to Central.</summary>
    public Task<Result<SyncPageResult>> SendInvoicesToCentralAsync(CancellationToken cancellationToken = default)
        => branchToCentral.CopyPageAsync<SalesInvoiceContent>(
            streamName: ContractNames.SalesInvoiceCompleted,
            readFromBranch: changes.GetCompletedInvoicesAsync,
            getRecordId: fromBranch => fromBranch.SalesInvoiceId,
            sendToCentral: central.SendSalesInvoicesAsync,
            cancellationToken);
}
