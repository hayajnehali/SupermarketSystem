using Central.Application.Abstractions;
using Central.Application.Sales.BranchCashierShifts.Errors;
using Central.Application.Sales.BranchCashierShifts.Repositories;
using Central.Application.Sales.BranchCashierShifts.Requests;
using Central.Domain.Sales.BranchCashierShifts;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Central.Application.Sales.BranchCashierShifts.Services;

/// <summary>
/// يراجع موظف المركز فرق نقد الوردية: يعتمده، أو يضعه قيد التحقيق ثم يعتمده بملاحظة؛ المبلغ المعدود لا يتغير (BRC-47).
/// </summary>
public sealed class CashDifferenceReviewService(
    IBranchCashierShiftRepository shifts, ICentralUnitOfWork unitOfWork, IClock clock, ICurrentActor actor, RequestValidator validator)
{
    public Task<Result> StartInvestigationAsync(Guid cashierShiftId, CashReviewNoteRequest request, CancellationToken cancellationToken = default)
        => ReviewShiftAsync(cashierShiftId, request, (shift, employeeId, now) => shift.StartInvestigation(employeeId, request.Note, now), cancellationToken);

    public Task<Result> ApproveDifferenceAsync(Guid cashierShiftId, CashReviewNoteRequest request, CancellationToken cancellationToken = default)
        => ReviewShiftAsync(cashierShiftId, request, (shift, employeeId, now) => shift.ApproveDifference(employeeId, request.Note, now), cancellationToken);

    private async Task<Result> ReviewShiftAsync(Guid cashierShiftId, CashReviewNoteRequest request,
        Action<BranchCashierShift, Guid, DateTime> review, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        var found = await shifts.GetByShiftIdsAsync([cashierShiftId], cancellationToken);
        if (!found.TryGetValue(cashierShiftId, out var shift))
            return Result.Failure(BranchCashierShiftErrors.NotFound(cashierShiftId));

        var reviewed = ApplicationResults.RunDomainAction(BranchCashierShiftErrors.RuleViolation,
            () => review(shift, actor.RequireEmployeeId(), clock.UtcNow.UtcDateTime));
        return reviewed.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : reviewed;
    }
}
