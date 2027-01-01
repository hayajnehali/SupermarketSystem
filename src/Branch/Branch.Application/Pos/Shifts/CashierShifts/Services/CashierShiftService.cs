using Branch.Application.Abstractions;
using Branch.Application.Organization.AccessSnapshots.Repositories;
using Branch.Application.Pos.Shifts.CashierShifts.DTOs;
using Branch.Application.Pos.Shifts.CashierShifts.Errors;
using Branch.Application.Pos.Shifts.CashierShifts.Repositories;
using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using Branch.Domain.Pos.Shifts.CashierShifts;
using Supermarket.Application.Shared.Results;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;

namespace Branch.Application.Pos.Shifts.CashierShifts.Services;

/// <summary>
/// يفتح وردية الكاشير ويغلقها ويسجل النقد الداخل والخارج؛ يعدّ الموظف النقد أولاً ثم يرى الفرق (TD-66).
/// </summary>
public sealed class CashierShiftService(
    ICashierShiftRepository shifts,
    IBranchAccessSnapshotRepository snapshots,
    IBranchUnitOfWork unitOfWork,
    ICurrentActor actor,
    IClock clock,
    RequestValidator validator)
{
    /// <summary>Opens the shift of the signed-in employee. A repeated operation returns the shift that it opened.</summary>
    public async Task<Result<Guid>> OpenShiftAsync(OpenShiftRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<Guid>.Failure(validation.Errors);

        var (employeeId, deviceId) = (actor.RequireEmployeeId(), actor.RequireDeviceId());
        var unclosed = await shifts.GetUnclosedByCashierOrDeviceAsync(employeeId, deviceId, cancellationToken);
        if (unclosed.SingleOrDefault(x => x.CashierEmployeeId == employeeId) is { } own)
            return own.CreatedOperationId == request.OperationId
                ? Result<Guid>.Success(own.Id)
                : Result<Guid>.Failure(CashierShiftErrors.AlreadyOpen);
        if (unclosed.Count > 0)
            return Result<Guid>.Failure(CashierShiftErrors.DeviceInUse);
        if (await snapshots.GetActiveAsync(BranchAccessParts.Devices, cancellationToken) is not { } access || !access.IsActivePointOfSale(deviceId))
            return Result<Guid>.Failure(CashierShiftErrors.NotPointOfSale);

        var opened = ApplicationResults.RunDomainAction(CashierShiftErrors.RuleViolation, () => CashierShift.Open(
            employeeId, deviceId, clock.UtcNow.UtcDateTime, request.OpeningCashAmount!.Value, request.OperationId));
        if (!opened.IsSuccess)
            return Result<Guid>.Failure(opened.Errors);
        shifts.Add(opened.Data);
        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? Result<Guid>.Success(opened.Data.Id) : Result<Guid>.Failure(commit.Errors);
    }

    /// <summary>Stores what the cashier counted in the own drawer and shows the difference.</summary>
    public async Task<Result<CashCountResponse>> CountOwnCashAsync(CashCountRequest request, CancellationToken cancellationToken = default)
        => await CountCashAsync(await shifts.FindUnclosedByCashierAsync(
            actor.RequireEmployeeId(), CashierShiftParts.CashDrawerTransactions, cancellationToken), CashierShiftErrors.NoOpenShift, request, cancellationToken);

    /// <summary>The same for the shift of a cashier who did not close it.</summary>
    public async Task<Result<CashCountResponse>> CountCashOfShiftAsync(
        Guid cashierShiftId, CashCountRequest request, CancellationToken cancellationToken = default)
        => await CountCashAsync(await shifts.GetByIdAsync(
            cashierShiftId, CashierShiftParts.CashDrawerTransactions, cancellationToken), CashierShiftErrors.NotFound(cashierShiftId), request, cancellationToken);

    /// <summary>Stores why the own cash differs and closes the shift.</summary>
    public async Task<Result> ExplainOwnCashDifferenceAsync(CashDifferenceReasonRequest request, CancellationToken cancellationToken = default)
        => await ExplainCashDifferenceAsync(await shifts.FindUnclosedByCashierAsync(
            actor.RequireEmployeeId(), CashierShiftParts.Reconciliation, cancellationToken), CashierShiftErrors.NoOpenShift, request, cancellationToken);

    /// <summary>The same for the shift of a cashier who did not close it.</summary>
    public async Task<Result> ExplainCashDifferenceOfShiftAsync(
        Guid cashierShiftId, CashDifferenceReasonRequest request, CancellationToken cancellationToken = default)
        => await ExplainCashDifferenceAsync(await shifts.GetByIdAsync(
            cashierShiftId, CashierShiftParts.Reconciliation, cancellationToken), CashierShiftErrors.NotFound(cashierShiftId), request, cancellationToken);

    /// <summary>Records cash that enters or leaves the drawer of an open shift without a sale.</summary>
    public async Task<Result> MoveCashAsync(Guid cashierShiftId, CashMovementRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (await shifts.CashOperationExistsAsync(request.OperationId, cancellationToken))
            return Result.Failure(CashierShiftErrors.MovementAlreadyRecorded);
        if (await shifts.GetByIdAsync(cashierShiftId, CashierShiftParts.None, cancellationToken) is not { } shift)
            return Result.Failure(CashierShiftErrors.NotFound(cashierShiftId));

        var type = request.Direction == CashMovementDirection.In ? CashDrawerTransactionType.CashIn : CashDrawerTransactionType.CashOut;
        var moved = ApplicationResults.RunDomainAction(CashierShiftErrors.RuleViolation, () =>
        {
            shift.RecordCashDrawerTransaction(
                type, request.Amount!.Value, actor.RequireEmployeeId(), clock.UtcNow.UtcDateTime, request.OperationId, reason: request.Reason.Trim());
        });
        return moved.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : moved;
    }

    private async Task<Result<CashCountResponse>> CountCashAsync(
        CashierShift? shift, Error missing, CashCountRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return Result<CashCountResponse>.Failure(validation.Errors);
        if (shift is null)
            return Result<CashCountResponse>.Failure(missing);

        var counted = ApplicationResults.RunDomainAction(CashierShiftErrors.RuleViolation,
            () => shift.CountCash(actor.RequireEmployeeId(), request.CountedCashAmount!.Value, clock.UtcNow.UtcDateTime));
        if (counted.IsSuccess)
            counted = await unitOfWork.CommitAsync(cancellationToken);
        if (!counted.IsSuccess)
            return Result<CashCountResponse>.Failure(counted.Errors);
        var count = shift.Reconciliation!;
        return Result<CashCountResponse>.Success(new CashCountResponse(count.ExpectedCashAmount, count.CountedCashAmount,
            count.DifferenceAmount, count.DifferenceReason, count.ReconciledByEmployeeId, count.ReconciledAtUtc));
    }

    private async Task<Result> ExplainCashDifferenceAsync(
        CashierShift? shift, Error missing, CashDifferenceReasonRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validation = await validator.CheckAsync(request, cancellationToken);
        if (!validation.IsSuccess)
            return validation;
        if (shift is null)
            return Result.Failure(missing);

        var explained = ApplicationResults.RunDomainAction(CashierShiftErrors.RuleViolation,
            () => shift.ExplainCashDifference(actor.RequireEmployeeId(), request.Reason, clock.UtcNow.UtcDateTime));
        return explained.IsSuccess ? await unitOfWork.CommitAsync(cancellationToken) : explained;
    }
}
