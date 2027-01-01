namespace Branch.Application.Pos.Shifts.CashierShifts.DTOs;

/// <summary>وردية مع حركات نقدها؛ مجموع المبيعات فارغ قبل العدّ، لأنه يكشف النقد المتوقع.</summary>
public sealed record CashierShiftDetailsResponse(
    CashierShiftResponse Shift, decimal? CashSalesAmount, IReadOnlyList<CashMovementResponse> CashMovements);
