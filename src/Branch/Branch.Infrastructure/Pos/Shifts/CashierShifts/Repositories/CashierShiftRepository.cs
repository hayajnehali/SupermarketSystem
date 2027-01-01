using Branch.Application.Pos.Shifts.CashierShifts.Repositories;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Shifts.CashierShifts.Repositories;

/// <summary>
/// يحمّل الوردية بالأجزاء المطلوبة فقط ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class CashierShiftRepository(IBaseRepository<CashierShift> repository) : ICashierShiftRepository
{
    public Task<CashierShift?> GetByIdAsync(Guid cashierShiftId, CashierShiftParts parts, CancellationToken cancellationToken)
        => QueryWithParts(parts).FirstOrDefaultAsync(x => x.Id == cashierShiftId, cancellationToken);

    public Task<CashierShift?> FindUnclosedByCashierAsync(Guid cashierEmployeeId, CashierShiftParts parts, CancellationToken cancellationToken)
        => QueryWithParts(parts).FirstOrDefaultAsync(
            x => x.CashierEmployeeId == cashierEmployeeId && x.Status != CashierShiftStatus.Closed, cancellationToken);

    public async Task<IReadOnlyList<CashierShift>> GetUnclosedByCashierOrDeviceAsync(
        Guid cashierEmployeeId, Guid posDeviceId, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => x.Status != CashierShiftStatus.Closed && (x.CashierEmployeeId == cashierEmployeeId || x.PosDeviceId == posDeviceId))
            .ToListAsync(cancellationToken);

    public Task<bool> CashOperationExistsAsync(Guid operationId, CancellationToken cancellationToken)
        => repository.ExistsAsync(x => x.CashDrawerTransactions.Any(t => t.OperationId == operationId), cancellationToken);

    public void Add(CashierShift shift) => repository.Add(shift);

    private IQueryable<CashierShift> QueryWithParts(CashierShiftParts parts)
    {
        var query = repository.Query();
        if (parts.HasFlag(CashierShiftParts.CashDrawerTransactions))
            query = query.Include(x => x.CashDrawerTransactions);
        if (parts.HasFlag(CashierShiftParts.Reconciliation))
            query = query.Include(x => x.Reconciliation);
        return query;
    }
}
