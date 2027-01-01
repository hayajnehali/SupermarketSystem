using Central.Application.Abstractions;
using Central.Application.Sales.BranchCashierShifts.Repositories;
using Central.Domain.Sales.BranchCashierShifts;
using Supermarket.Application.Shared.Results;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.BuildingBlocks.Results;
using Supermarket.Contracts.Integration.BranchOperations;

namespace Central.Application.Sales.BranchCashierShifts.Services;

/// <summary>
/// يحفظ ورديات الفرع المتصل بعد عدّ نقدها؛ تصل الوردية مرة ثانية عند إغلاقها، فيُسجل سبب الفرق ولا يتغير غيره.
/// </summary>
public sealed class BranchCashierShiftUploadService(
    IBranchCashierShiftRepository shifts, ICentralUnitOfWork unitOfWork, ICurrentActor actor)
{
    public async Task<Result<UploadResponse>> StoreShiftsAsync(
        UploadRequest<CashierShiftContent> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var branchId = actor.RequireBranchId();
        var known = new Dictionary<Guid, BranchCashierShift>(
            await shifts.GetByShiftIdsAsync([.. request.Items.Select(x => x.CashierShiftId)], cancellationToken));

        var refused = new List<RefusedRecord>();
        foreach (var item in request.Items)
        {
            try
            {
                var isNew = !known.TryGetValue(item.CashierShiftId, out var shift);
                shift ??= CreateShift(branchId, item);
                if (shift.BranchId != branchId)
                    throw new ArgumentException("The shift belongs to another branch.");
                if (item is { ClosedAtUtc: { } closedAtUtc, ClosedByEmployeeId: { } closedByEmployeeId })
                    shift.RecordClosing(new BranchShiftClosing(item.DifferenceReason, closedAtUtc, closedByEmployeeId));
                if (isNew)
                {
                    shifts.Add(shift);
                    known.Add(item.CashierShiftId, shift);
                }
            }
            // Only this record is wrong, so the others of the page are stored.
            catch (ArgumentException exception)
            {
                refused.Add(new RefusedRecord(item.CashierShiftId, exception.Message));
            }
        }

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess
            ? Result<UploadResponse>.Success(new UploadResponse(refused))
            : Result<UploadResponse>.Failure(commit.Errors);
    }

    private static BranchCashierShift CreateShift(Guid branchId, CashierShiftContent item)
        => BranchCashierShift.CreateFromBranch(branchId,
            new BranchCashierShiftDetails(item.CashierShiftId, item.CashierEmployeeId, item.PosDeviceId, item.OpenedAtUtc, item.OpeningCashAmount,
                item.SalesCount, item.CashSalesAmount, item.ExpectedCashAmount, item.CountedCashAmount, item.CountedByEmployeeId, item.CountedAtUtc),
            [.. item.CashMovements.Select(x => new BranchCashMovementItem(
                x.CashMovementId, x.IsCashOut, x.Amount, x.Reason, x.RecordedByEmployeeId, x.RecordedAtUtc))]);
}
