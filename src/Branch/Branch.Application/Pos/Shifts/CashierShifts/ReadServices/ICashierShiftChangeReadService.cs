using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Branch.Application.Pos.Shifts.CashierShifts.ReadServices;

/// <summary>The counted shifts that changed since Central last confirmed them.</summary>
public interface ICashierShiftChangeReadService
{
    Task<BranchChangesPage<CashierShiftContent>> GetCountedShiftsAsync(long knownSequence, CancellationToken cancellationToken);
}
