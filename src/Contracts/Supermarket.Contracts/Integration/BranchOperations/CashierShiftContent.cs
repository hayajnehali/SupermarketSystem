namespace Supermarket.Contracts.Integration.BranchOperations;

/// <summary>
/// وردية كاشير بعد عدّ نقدها؛ لا تُرسل الوردية المفتوحة، فلا يظهر نقدها المتوقع لأحد قبل العدّ.
/// </summary>
/// <param name="CashSalesAmount">What the branch counted as cash sales, so that Central sees whether every invoice arrived.</param>
/// <param name="DifferenceReason">Empty when the cash matched, and while the branch has not explained the difference yet.</param>
/// <param name="ClosedAtUtc">Empty while the branch has not explained the difference yet.</param>
public sealed record CashierShiftContent(
    Guid CashierShiftId,
    Guid CashierEmployeeId,
    Guid PosDeviceId,
    DateTime OpenedAtUtc,
    decimal OpeningCashAmount,
    int SalesCount,
    decimal CashSalesAmount,
    decimal ExpectedCashAmount,
    decimal CountedCashAmount,
    Guid CountedByEmployeeId,
    DateTime CountedAtUtc,
    string? DifferenceReason,
    DateTime? ClosedAtUtc,
    Guid? ClosedByEmployeeId,
    IReadOnlyList<CashMovementContent> CashMovements);

/// <summary>Cash that entered or left the drawer without a sale.</summary>
public sealed record CashMovementContent(
    Guid CashMovementId, bool IsCashOut, decimal Amount, string Reason, Guid RecordedByEmployeeId, DateTime RecordedAtUtc);
