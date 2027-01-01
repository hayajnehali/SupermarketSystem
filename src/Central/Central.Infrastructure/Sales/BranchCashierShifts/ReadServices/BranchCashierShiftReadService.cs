using Central.Application.Sales.BranchCashierShifts.DTOs;
using Central.Application.Sales.BranchCashierShifts.Errors;
using Central.Application.Sales.BranchCashierShifts.Filters;
using Central.Application.Sales.BranchCashierShifts.ReadServices;
using Central.Domain.Organization.Branches;
using Central.Domain.Organization.Employees;
using Central.Domain.Organization.RegisteredDevices;
using Central.Domain.Sales.BranchCashierShifts;
using Central.Domain.Sales.BranchSalesInvoices;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Paging;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Infrastructure.Shared.Persistence;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Sales.BranchCashierShifts.ReadServices;

/// <summary>
/// ينفّذ البحث في ورديات الفروع وقراءتها، ويقارنها بالفواتير التي وصلت منها، دون تتبّع.
/// </summary>
public sealed class BranchCashierShiftReadService(
    IBaseRepository<BranchCashierShift> shifts,
    IBaseRepository<BranchSalesInvoice> invoices,
    IBaseRepository<Branch> branches,
    IBaseRepository<Employee> employees,
    IBaseRepository<RegisteredDevice> devices) : IBranchCashierShiftReadService
{
    public async Task<Result<PagedResult<BranchCashierShiftSummaryResponse>>> SearchAsync(
        BranchCashierShiftFilter filter, CancellationToken cancellationToken)
    {
        var query = shifts.Query().AsNoTracking();
        if (filter.BranchId is { } branchId)
            query = query.Where(x => x.BranchId == branchId);
        if (filter.CashierEmployeeId is { } cashierId)
            query = query.Where(x => x.CashierEmployeeId == cashierId);
        if (filter.ReviewStatus is { } status)
            query = query.Where(x => x.ReviewStatus == status);
        if (filter.CountedFromUtc is { } from)
            query = query.Where(x => x.CountedAtUtc >= from);
        if (filter.CountedToUtc is { } to)
            query = query.Where(x => x.CountedAtUtc < to);

        return Result<PagedResult<BranchCashierShiftSummaryResponse>>.Success(
            await SelectSummaries(query.OrderByDescending(x => x.CountedAtUtc).ThenBy(x => x.Id)).ToPagedResultAsync(filter, cancellationToken));
    }

    public async Task<Result<BranchCashierShiftResponse>> GetAsync(Guid cashierShiftId, CancellationToken cancellationToken)
    {
        var query = shifts.Query().AsNoTracking().Where(x => x.CashierShiftId == cashierShiftId);
        if (await SelectSummaries(query).FirstOrDefaultAsync(cancellationToken) is not { } summary)
            return Result<BranchCashierShiftResponse>.Failure(BranchCashierShiftErrors.NotFound(cashierShiftId));

        var allEmployees = employees.Query();
        var allDevices = devices.Query();
        var received = invoices.Query().Where(x => x.CashierShiftId == cashierShiftId && x.BranchId == summary.BranchId);
        // Split query: one joined query would multiply the movements by the review steps.
        return Result<BranchCashierShiftResponse>.Success(await query
            .Select(x => new BranchCashierShiftResponse(
                summary, x.PosDeviceId, allDevices.Where(d => d.Id == x.PosDeviceId).Select(d => d.DeviceCode).FirstOrDefault(),
                x.OpeningCashAmount, x.SalesCount, x.CashSalesAmount, received.Count(), received.Sum(i => i.TotalAmount), x.IsExpectedCashProven,
                x.CountedByEmployeeId, allEmployees.Where(e => e.Id == x.CountedByEmployeeId).Select(e => e.FullName).FirstOrDefault(),
                x.ClosedAtUtc, x.ClosedByEmployeeId, allEmployees.Where(e => e.Id == x.ClosedByEmployeeId).Select(e => e.FullName).FirstOrDefault(),
                x.CashMovements.OrderBy(m => m.RecordedAtUtc).ThenBy(m => m.Id)
                    .Select(m => new BranchCashMovementResponse(m.IsCashOut, m.Amount, m.Reason, m.RecordedByEmployeeId,
                        allEmployees.Where(e => e.Id == m.RecordedByEmployeeId).Select(e => e.FullName).FirstOrDefault(), m.RecordedAtUtc))
                    .ToList(),
                x.ReviewSteps.OrderBy(r => r.ReviewedAtUtc).ThenBy(r => r.Id)
                    .Select(r => new CashReviewStepResponse(r.ResultingStatus, r.Note, r.ReviewedByEmployeeId,
                        allEmployees.Where(e => e.Id == r.ReviewedByEmployeeId).Select(e => e.FullName).FirstOrDefault(), r.ReviewedAtUtc))
                    .ToList()))
            .AsSplitQuery()
            .FirstAsync(cancellationToken));
    }

    private IQueryable<BranchCashierShiftSummaryResponse> SelectSummaries(IQueryable<BranchCashierShift> query)
    {
        var allEmployees = employees.Query();
        return query.Join(branches.Query(), x => x.BranchId, b => b.Id, (x, b) => new BranchCashierShiftSummaryResponse(
            x.CashierShiftId, b.Id, b.Name, x.CashierEmployeeId,
            allEmployees.Where(e => e.Id == x.CashierEmployeeId).Select(e => e.FullName).FirstOrDefault(),
            x.OpenedAtUtc, x.CountedAtUtc, x.ExpectedCashAmount, x.CountedCashAmount, x.DifferenceAmount, x.DifferenceReason, x.ReviewStatus));
    }
}
