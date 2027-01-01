namespace Branch.Application.Pos.Shifts.CashierShifts.DTOs;

/// <summary>نتيجة عدّ النقد؛ تظهر بعد تثبيت المعدود فقط. الفرق السالب نقص في الدرج.</summary>
public sealed record CashCountResponse(
    decimal ExpectedCashAmount, decimal CountedCashAmount, decimal DifferenceAmount, string? DifferenceReason,
    Guid CountedByEmployeeId, DateTime CountedAtUtc);
