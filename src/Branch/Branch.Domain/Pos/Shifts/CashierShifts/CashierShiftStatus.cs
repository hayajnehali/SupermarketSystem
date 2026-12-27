namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يحدد حالة وردية الكاشير من الفتح وحتى بدء الإغلاق ثم إتمام التسوية والإغلاق النهائي.
/// </summary>
public enum CashierShiftStatus : byte
{
    Open = 1,
    Closing = 2,
    Closed = 3
}
