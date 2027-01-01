using Branch.Domain.Pos.Shifts.CashierShifts;

namespace Branch.Application.Pos.Shifts.CashierShifts.Repositories;

/// <summary>Persistence contract for the CashierShift aggregate root.</summary>
public interface ICashierShiftRepository
{
    Task<CashierShift?> GetByIdAsync(Guid cashierShiftId, CashierShiftParts parts, CancellationToken cancellationToken);

    /// <summary>The one shift of the cashier that is not closed yet.</summary>
    Task<CashierShift?> FindUnclosedByCashierAsync(Guid cashierEmployeeId, CashierShiftParts parts, CancellationToken cancellationToken);

    /// <summary>The unclosed shifts that prevent a new one: that of the cashier and that of the device.</summary>
    Task<IReadOnlyList<CashierShift>> GetUnclosedByCashierOrDeviceAsync(
        Guid cashierEmployeeId, Guid posDeviceId, CancellationToken cancellationToken);
    Task<bool> CashOperationExistsAsync(Guid operationId, CancellationToken cancellationToken);
    void Add(CashierShift shift);
}
