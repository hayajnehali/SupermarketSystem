using Branch.Application.CentralConnection;
using Branch.Application.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Application.Synchronization.SyncCheckpoints.Services;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Pos.Shifts.CashierShifts.Services;

/// <summary>
/// يرسل ورديات الفرع التي عُدّ نقدها إلى المركز ليراجع فروقها.
/// </summary>
public sealed class CashierShiftSyncService(
    ICentralConnection central, ICashierShiftChangeReadService changes, BranchToCentralSync branchToCentral)
{
    /// <summary>Sends one page of counted or closed shifts from the branch to Central.</summary>
    public Task<Result<SyncPageResult>> SendShiftsToCentralAsync(CancellationToken cancellationToken = default)
        => branchToCentral.CopyPageAsync<CashierShiftContent>(
            streamName: ContractNames.CashierShiftCounted,
            readFromBranch: changes.GetCountedShiftsAsync,
            getRecordId: fromBranch => fromBranch.CashierShiftId,
            sendToCentral: central.SendCashierShiftsAsync,
            cancellationToken);
}
