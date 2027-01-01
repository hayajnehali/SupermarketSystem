namespace Central.Domain.Sales.BranchCashierShifts;

/// <summary>
/// وردية بعد عدّ نقدها كما وصلت من الفرع.
/// </summary>
public sealed record BranchCashierShiftDetails(
    Guid CashierShiftId, Guid CashierEmployeeId, Guid PosDeviceId, DateTime OpenedAtUtc, decimal OpeningCashAmount, int SalesCount,
    decimal CashSalesAmount, decimal ExpectedCashAmount, decimal CountedCashAmount, Guid CountedByEmployeeId, DateTime CountedAtUtc);

/// <summary>
/// سبب الفرق وإغلاق الوردية؛ قد يصلان بعد العدّ.
/// </summary>
public sealed record BranchShiftClosing(string? DifferenceReason, DateTime ClosedAtUtc, Guid ClosedByEmployeeId);

/// <summary>
/// حركة نقد بغير البيع كما وصلت من الفرع.
/// </summary>
public sealed record BranchCashMovementItem(
    Guid CashMovementId, bool IsCashOut, decimal Amount, string Reason, Guid RecordedByEmployeeId, DateTime RecordedAtUtc);
