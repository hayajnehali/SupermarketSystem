using Branch.Application.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Application.Synchronization.SyncCheckpoints.Models;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Contracts.Integration.BranchOperations;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Shifts.CashierShifts.ReadServices;

/// <summary>
/// يقرأ الورديات التي عُدّ نقدها لإرسالها إلى المركز؛ صف الوردية يتغير مرة أخرى عندما يُكتب سبب الفرق وتُغلق.
/// </summary>
public sealed class CashierShiftChangeReadService(IBaseRepository<CashierShift> shifts) : ICashierShiftChangeReadService
{
    public async Task<BranchChangesPage<CashierShiftContent>> GetCountedShiftsAsync(long knownSequence, CancellationToken cancellationToken)
    {
        var counted = shifts.Query().AsNoTracking().Where(x => x.Status != CashierShiftStatus.Open);
        var page = await ChangeFeed.ReadChangedPageAsync(counted,
            counted.Select(x => new ChangedRow { AggregateId = x.Id, Sequence = RowVersions.ToNumber(x.RowVersion) }), knownSequence, cancellationToken);
        var items = page.AggregateIds.Count == 0 ? [] : await counted
            .Where(x => page.AggregateIds.Contains(x.Id))
            .OrderBy(x => x.OpenedAtUtc).ThenBy(x => x.Id)
            .Select(x => new CashierShiftContent(
                x.Id, x.CashierEmployeeId, x.PosDeviceId, x.OpenedAtUtc, x.OpeningCashAmount,
                x.CashDrawerTransactions.Count(t => t.TransactionType == CashDrawerTransactionType.CashSale),
                x.CashDrawerTransactions.Where(t => t.TransactionType == CashDrawerTransactionType.CashSale).Sum(t => t.Amount),
                x.Reconciliation!.ExpectedCashAmount, x.Reconciliation.CountedCashAmount, x.Reconciliation.ReconciledByEmployeeId,
                x.Reconciliation.ReconciledAtUtc, x.Reconciliation.DifferenceReason, x.ClosedAtUtc, x.ClosedByEmployeeId,
                x.CashDrawerTransactions
                    .Where(t => t.TransactionType == CashDrawerTransactionType.CashIn || t.TransactionType == CashDrawerTransactionType.CashOut)
                    .OrderBy(t => t.RecordedAtUtc).ThenBy(t => t.Id)
                    .Select(t => new CashMovementContent(
                        t.Id, t.TransactionType == CashDrawerTransactionType.CashOut, t.Amount, t.Reason!, t.RecordedByEmployeeId, t.RecordedAtUtc))
                    .ToList()))
            .ToListAsync(cancellationToken);
        return new BranchChangesPage<CashierShiftContent>(items, page.Sequence, page.HasMore);
    }
}
