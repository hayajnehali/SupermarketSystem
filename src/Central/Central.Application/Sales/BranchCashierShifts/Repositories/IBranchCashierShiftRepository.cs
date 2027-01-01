using Central.Domain.Sales.BranchCashierShifts;

namespace Central.Application.Sales.BranchCashierShifts.Repositories;

/// <summary>Persistence contract for the BranchCashierShift aggregate root; shifts are found by their identity in the branch.</summary>
public interface IBranchCashierShiftRepository
{
    /// <summary>The stored shifts without their movements and review steps, because neither storing nor reviewing reads them.</summary>
    Task<IReadOnlyDictionary<Guid, BranchCashierShift>> GetByShiftIdsAsync(
        IReadOnlyCollection<Guid> cashierShiftIds, CancellationToken cancellationToken);
    void Add(BranchCashierShift shift);
}
