using System.Linq.Expressions;
using Branch.Application.Pos.Shifts.CashierShifts.DTOs;
using Branch.Application.Pos.Shifts.CashierShifts.Errors;
using Branch.Application.Pos.Shifts.CashierShifts.Filters;
using Branch.Application.Pos.Shifts.CashierShifts.ReadServices;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Branch.Infrastructure.Pos.Shifts.CashierShifts.ReadServices;

/// <summary>
/// يقرأ الورديات بإسقاط مباشر ودون تتبّع، ولا يُظهر النقد المتوقع ولا مجموع المبيعات قبل العدّ.
/// </summary>
public sealed class CashierShiftReadService(IBaseRepository<CashierShift> shifts, ICurrentActor actor) : ICashierShiftReadService
{
    // The expected cash exists on the shift, but it is only ever read from the count.
    private static readonly Expression<Func<CashierShift, CashierShiftResponse>> ToResponse = x => new CashierShiftResponse(
        x.Id, x.CashierEmployeeId, x.PosDeviceId, x.Status, x.OpenedAtUtc, x.OpeningCashAmount, x.ClosedAtUtc, x.ClosedByEmployeeId,
        x.Reconciliation == null ? null : new CashCountResponse(
            x.Reconciliation.ExpectedCashAmount, x.Reconciliation.CountedCashAmount, x.Reconciliation.DifferenceAmount,
            x.Reconciliation.DifferenceReason, x.Reconciliation.ReconciledByEmployeeId, x.Reconciliation.ReconciledAtUtc));

    public async Task<Result<CashierShiftResponse>> GetOwnUnclosedAsync(CancellationToken cancellationToken)
    {
        var employeeId = actor.RequireEmployeeId();
        return await shifts.Query().AsNoTracking()
            .Where(x => x.CashierEmployeeId == employeeId && x.Status != CashierShiftStatus.Closed)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken) is { } found
            ? Result<CashierShiftResponse>.Success(found)
            : Result<CashierShiftResponse>.Failure(CashierShiftErrors.NoUnclosedShift);
    }

    public async Task<Result<CashierShiftDetailsResponse>> GetAsync(Guid cashierShiftId, CancellationToken cancellationToken)
    {
        var query = shifts.Query().AsNoTracking().Where(x => x.Id == cashierShiftId);
        if (await query.Select(ToResponse).FirstOrDefaultAsync(cancellationToken) is not { } shift)
            return Result<CashierShiftDetailsResponse>.Failure(CashierShiftErrors.NotFound(cashierShiftId));

        var movements = await query.SelectMany(x => x.CashDrawerTransactions)
            .Where(x => x.TransactionType != CashDrawerTransactionType.CashSale && x.TransactionType != CashDrawerTransactionType.OpeningFloat)
            .OrderBy(x => x.RecordedAtUtc).ThenBy(x => x.Id)
            .Select(x => new CashMovementResponse(x.TransactionType, x.Amount, x.Reason, x.RecordedByEmployeeId, x.RecordedAtUtc))
            .ToListAsync(cancellationToken);
        decimal? cashSales = shift.Status == CashierShiftStatus.Open ? null : await query.SelectMany(x => x.CashDrawerTransactions)
            .Where(x => x.TransactionType == CashDrawerTransactionType.CashSale)
            .SumAsync(x => x.Amount, cancellationToken);
        return Result<CashierShiftDetailsResponse>.Success(new CashierShiftDetailsResponse(shift, cashSales, movements));
    }

    public async Task<Result<PagedResult<CashierShiftResponse>>> SearchAsync(CashierShiftFilter filter, CancellationToken cancellationToken)
    {
        var query = shifts.Query().AsNoTracking();
        if (filter.CashierEmployeeId is { } cashierId)
            query = query.Where(x => x.CashierEmployeeId == cashierId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.OpenedFromUtc is { } from)
            query = query.Where(x => x.OpenedAtUtc >= from);
        if (filter.OpenedToUtc is { } to)
            query = query.Where(x => x.OpenedAtUtc < to);
        return Result<PagedResult<CashierShiftResponse>>.Success(
            await query.OrderByDescending(x => x.OpenedAtUtc).ThenBy(x => x.Id).Select(ToResponse).ToPagedResultAsync(filter, cancellationToken));
    }
}
