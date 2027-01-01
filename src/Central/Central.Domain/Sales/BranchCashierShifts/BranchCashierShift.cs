using Supermarket.BuildingBlocks.Results;
using Supermarket.Domain.Shared.Entities;
using Supermarket.Domain.Shared.Exceptions;

namespace Central.Domain.Sales.BranchCashierShifts;

/// <summary>
/// نقد دخل درج الوردية أو خرج منه بغير البيع، في نسخة المركز.
/// </summary>
public sealed class BranchCashMovement : EntityBase
{
    private BranchCashMovement() { }
    public Guid BranchCashierShiftId { get; private set; }
    /// <summary>The identity of the movement in the branch.</summary>
    public Guid CashMovementId { get; private set; }
    public bool IsCashOut { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public Guid RecordedByEmployeeId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }

    internal static BranchCashMovement Create(Guid shiftId, BranchCashMovementItem item)
    {
        InputChecks.EnsureIdentity(item.CashMovementId, nameof(item.CashMovementId)); InputChecks.EnsureIdentity(item.RecordedByEmployeeId, nameof(item.RecordedByEmployeeId));
        InputChecks.EnsureRequiredText(item.Reason, 500, nameof(item.Reason)); InputChecks.EnsureUtc(item.RecordedAtUtc, nameof(item.RecordedAtUtc));
        if (item.Amount <= 0) throw new ArgumentException("A cash movement must be positive.", nameof(item));
        return new() { BranchCashierShiftId = shiftId, CashMovementId = item.CashMovementId, IsCashOut = item.IsCashOut, Amount = item.Amount,
            Reason = item.Reason, RecordedByEmployeeId = item.RecordedByEmployeeId, RecordedAtUtc = item.RecordedAtUtc };
    }
}

/// <summary>
/// خطوة في مراجعة فرق النقد: من قام بها ومتى وملاحظته؛ لا تُعدَّل ولا تُحذف.
/// </summary>
public sealed class CashDifferenceReviewStep : EntityBase
{
    private CashDifferenceReviewStep() { }
    public Guid BranchCashierShiftId { get; private set; }
    /// <summary>The status that this step gave to the review.</summary>
    public CashReviewStatus ResultingStatus { get; private set; }
    public string? Note { get; private set; }
    public Guid ReviewedByEmployeeId { get; private set; }
    public DateTime ReviewedAtUtc { get; private set; }

    internal static CashDifferenceReviewStep Create(Guid shiftId, CashReviewStatus status, string? note, Guid employeeId, DateTime atUtc)
        => new() { BranchCashierShiftId = shiftId, ResultingStatus = status, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ReviewedByEmployeeId = employeeId, ReviewedAtUtc = atUtc };
}

/// <summary>
/// جذر نسخة المركز من وردية كاشير؛ أرقامها واقعة لا يغيّرها المركز، ويراجع فقط الفرق بين المتوقع والمعدود (TD-66).
/// </summary>
public sealed class BranchCashierShift : AggregateRoot
{
    private readonly List<BranchCashMovement> _cashMovements = [];
    private readonly List<CashDifferenceReviewStep> _reviewSteps = [];
    private BranchCashierShift() { }

    /// <summary>The identity of the shift in the branch.</summary>
    public Guid CashierShiftId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CashierEmployeeId { get; private set; }
    public Guid PosDeviceId { get; private set; }
    public DateTime OpenedAtUtc { get; private set; }
    public decimal OpeningCashAmount { get; private set; }
    public int SalesCount { get; private set; }
    public decimal CashSalesAmount { get; private set; }
    public decimal ExpectedCashAmount { get; private set; }
    public decimal CountedCashAmount { get; private set; }
    /// <summary>Counted minus expected: negative when cash is missing.</summary>
    public decimal DifferenceAmount { get; private set; }
    public Guid CountedByEmployeeId { get; private set; }
    public DateTime CountedAtUtc { get; private set; }
    public string? DifferenceReason { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public Guid? ClosedByEmployeeId { get; private set; }
    /// <summary>False when the expected cash does not follow from the opening cash, the sales and the movements.</summary>
    public bool IsExpectedCashProven { get; private set; }
    public CashReviewStatus ReviewStatus { get; private set; }
    public IReadOnlyCollection<BranchCashMovement> CashMovements => _cashMovements.AsReadOnly();
    public IReadOnlyCollection<CashDifferenceReviewStep> ReviewSteps => _reviewSteps.AsReadOnly();

    public static BranchCashierShift CreateFromBranch(
        Guid branchId, BranchCashierShiftDetails details, IReadOnlyCollection<BranchCashMovementItem> movements)
    {
        ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(movements);
        InputChecks.EnsureIdentity(branchId, nameof(branchId)); InputChecks.EnsureIdentity(details.CashierShiftId, nameof(details.CashierShiftId));
        InputChecks.EnsureIdentity(details.CashierEmployeeId, nameof(details.CashierEmployeeId)); InputChecks.EnsureIdentity(details.PosDeviceId, nameof(details.PosDeviceId));
        InputChecks.EnsureIdentity(details.CountedByEmployeeId, nameof(details.CountedByEmployeeId));
        InputChecks.EnsureUtc(details.OpenedAtUtc, nameof(details.OpenedAtUtc)); InputChecks.EnsureUtc(details.CountedAtUtc, nameof(details.CountedAtUtc));
        InputChecks.EnsureValidAmount(details.OpeningCashAmount, nameof(details.OpeningCashAmount)); InputChecks.EnsureValidAmount(details.CashSalesAmount, nameof(details.CashSalesAmount));
        InputChecks.EnsureValidAmount(details.ExpectedCashAmount, nameof(details.ExpectedCashAmount)); InputChecks.EnsureValidAmount(details.CountedCashAmount, nameof(details.CountedCashAmount));

        var shift = new BranchCashierShift { CashierShiftId = details.CashierShiftId, BranchId = branchId, CashierEmployeeId = details.CashierEmployeeId,
            PosDeviceId = details.PosDeviceId, OpenedAtUtc = details.OpenedAtUtc, OpeningCashAmount = details.OpeningCashAmount, SalesCount = details.SalesCount,
            CashSalesAmount = details.CashSalesAmount, ExpectedCashAmount = details.ExpectedCashAmount, CountedCashAmount = details.CountedCashAmount,
            DifferenceAmount = details.CountedCashAmount - details.ExpectedCashAmount, CountedByEmployeeId = details.CountedByEmployeeId,
            CountedAtUtc = details.CountedAtUtc, ReviewStatus = CashReviewStatus.AwaitsReason };
        shift._cashMovements.AddRange(movements.Select(x => BranchCashMovement.Create(shift.Id, x)));
        shift.IsExpectedCashProven = details.OpeningCashAmount + details.CashSalesAmount
            + movements.Sum(x => x.IsCashOut ? -x.Amount : x.Amount) == details.ExpectedCashAmount;
        return shift;
    }

    /// <summary>
    /// The branch closed the shift. Cash that matched needs no review. Receiving the same closing again changes nothing.
    /// </summary>
    public void RecordClosing(BranchShiftClosing closing)
    {
        ArgumentNullException.ThrowIfNull(closing);
        if (ClosedAtUtc is not null) return;
        InputChecks.EnsureMaxLength(closing.DifferenceReason, 1000, nameof(closing.DifferenceReason)); InputChecks.EnsureUtc(closing.ClosedAtUtc, nameof(closing.ClosedAtUtc));
        InputChecks.EnsureIdentity(closing.ClosedByEmployeeId, nameof(closing.ClosedByEmployeeId));
        DifferenceReason = closing.DifferenceReason; ClosedAtUtc = closing.ClosedAtUtc; ClosedByEmployeeId = closing.ClosedByEmployeeId;
        ReviewStatus = DifferenceAmount == 0 && IsExpectedCashProven ? CashReviewStatus.NotNeeded : CashReviewStatus.AwaitsReview;
    }

    /// <summary>Somebody has to look into the difference before it can be approved; the note says what.</summary>
    public void StartInvestigation(Guid reviewerEmployeeId, string? note, DateTime atUtc)
        => MoveReview(CashReviewStatus.UnderInvestigation, [CashReviewStatus.AwaitsReview], isNoteRequired: true, reviewerEmployeeId, note, atUtc);

    /// <summary>Ends the review. After an investigation the note must say what was found.</summary>
    public void ApproveDifference(Guid reviewerEmployeeId, string? note, DateTime atUtc)
        => MoveReview(CashReviewStatus.Approved, [CashReviewStatus.AwaitsReview, CashReviewStatus.UnderInvestigation],
            isNoteRequired: ReviewStatus == CashReviewStatus.UnderInvestigation, reviewerEmployeeId, note, atUtc);

    private void MoveReview(CashReviewStatus next, CashReviewStatus[] allowedFrom, bool isNoteRequired, Guid reviewerEmployeeId, string? note, DateTime atUtc)
    {
        InputChecks.EnsureIdentity(reviewerEmployeeId, nameof(reviewerEmployeeId)); InputChecks.EnsureUtc(atUtc, nameof(atUtc));
        InputChecks.EnsureMaxLength(note, 1000, nameof(note));
        if (!allowedFrom.Contains(ReviewStatus))
            throw new RuleViolationException("CashierShift.ReviewNotPossible", $"The review is {ReviewStatus}.");
        // Nobody approves the cash that was in the own hands.
        if (reviewerEmployeeId == CashierEmployeeId || reviewerEmployeeId == CountedByEmployeeId || reviewerEmployeeId == ClosedByEmployeeId)
            throw new RuleViolationException("CashierShift.OwnShift", "The reviewer worked, counted or closed this shift.");
        if (isNoteRequired && string.IsNullOrWhiteSpace(note))
            throw new InvalidInputException(ValidationMessageKeys.Required, "The note is required.", nameof(note));
        ReviewStatus = next;
        _reviewSteps.Add(CashDifferenceReviewStep.Create(Id, next, note, reviewerEmployeeId, atUtc));
    }
}
