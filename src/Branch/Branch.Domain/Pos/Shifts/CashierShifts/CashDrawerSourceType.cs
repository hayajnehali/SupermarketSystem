namespace Branch.Domain.Pos.Shifts.CashierShifts;

/// <summary>
/// نوع السجل الذي سبّب حركة الدرج.
/// </summary>
public enum CashDrawerSourceType : byte { Invoice = 1, Refund = 2, Other = 3 }
