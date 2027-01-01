using Branch.Application.Pos.Shifts.CashierShifts.DTOs;
using Branch.Application.Pos.Shifts.CashierShifts.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Pos.Shifts.CashierShifts.ReadServices;

/// <summary>Read-only queries on cashier shifts.</summary>
public interface ICashierShiftReadService
{
    /// <summary>The shift of the signed-in employee that is not closed yet.</summary>
    Task<Result<CashierShiftResponse>> GetOwnUnclosedAsync(CancellationToken cancellationToken);
    Task<Result<CashierShiftDetailsResponse>> GetAsync(Guid cashierShiftId, CancellationToken cancellationToken);
    Task<Result<PagedResult<CashierShiftResponse>>> SearchAsync(CashierShiftFilter filter, CancellationToken cancellationToken);
}
