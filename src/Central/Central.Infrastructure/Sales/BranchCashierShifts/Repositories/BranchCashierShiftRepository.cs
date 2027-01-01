using Central.Application.Sales.BranchCashierShifts.Repositories;
using Central.Domain.Sales.BranchCashierShifts;
using Microsoft.EntityFrameworkCore;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Sales.BranchCashierShifts.Repositories;

/// <summary>
/// يحمّل ورديات الصفحة دفعة واحدة ويفوّض التخزين للمستودع العام دون تنفيذ الحفظ.
/// </summary>
public sealed class BranchCashierShiftRepository(IBaseRepository<BranchCashierShift> repository) : IBranchCashierShiftRepository
{
    public async Task<IReadOnlyDictionary<Guid, BranchCashierShift>> GetByShiftIdsAsync(
        IReadOnlyCollection<Guid> cashierShiftIds, CancellationToken cancellationToken)
        => await repository.Query()
            .Where(x => cashierShiftIds.Contains(x.CashierShiftId))
            .ToDictionaryAsync(x => x.CashierShiftId, cancellationToken);

    public void Add(BranchCashierShift shift) => repository.Add(shift);
}
