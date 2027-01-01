using Central.Application.Sales.BranchCashierShifts.DTOs;
using Central.Application.Sales.BranchCashierShifts.Filters;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Sales.BranchCashierShifts.ReadServices;

/// <summary>Read-only queries on the counted shifts of all branches.</summary>
public interface IBranchCashierShiftReadService
{
    Task<Result<PagedResult<BranchCashierShiftSummaryResponse>>> SearchAsync(BranchCashierShiftFilter filter, CancellationToken cancellationToken);
    Task<Result<BranchCashierShiftResponse>> GetAsync(Guid cashierShiftId, CancellationToken cancellationToken);
}
