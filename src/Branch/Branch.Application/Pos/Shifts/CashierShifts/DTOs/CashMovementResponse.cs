using Branch.Domain.Pos.Shifts.CashierShifts;

namespace Branch.Application.Pos.Shifts.CashierShifts.DTOs;

/// <summary>نقد دخل الدرج أو خرج منه بغير البيع.</summary>
public sealed record CashMovementResponse(
    CashDrawerTransactionType Type, decimal Amount, string? Reason, Guid RecordedByEmployeeId, DateTime RecordedAtUtc);
