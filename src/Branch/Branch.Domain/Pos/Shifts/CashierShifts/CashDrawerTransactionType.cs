namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// يحدد نوع الحركة المالية المسجلة في درج الوردية، ويحدد نوع الحركة أثرها على النقد المتوقع.
/// </summary>
public enum CashDrawerTransactionType : byte
{
    OpeningFloat = 1,
    CashSale = 2,
    CashRefund = 3,
    CashIn = 4,
    CashOut = 5,
    ApprovedAdjustment = 6
}
