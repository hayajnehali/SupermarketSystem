using Branch.Domain.Pos.Shifts.CashierShifts;

namespace Branch.Application.Pos.Shifts.CashierShifts.DTOs;

/// <summary>وردية كاشير؛ لا يظهر النقد المتوقع لأحد قبل العدّ، حتى يعدّ الكاشير ما في الدرج فعلاً.</summary>
public sealed record CashierShiftResponse(
    Guid Id, Guid CashierEmployeeId, Guid PosDeviceId, CashierShiftStatus Status, DateTime OpenedAtUtc, decimal OpeningCashAmount,
    DateTime? ClosedAtUtc, Guid? ClosedByEmployeeId, CashCountResponse? CashCount);
