namespace Central.Application.Sales.BranchCashierShifts.DTOs;

/// <summary>نقد دخل الدرج أو خرج منه بغير البيع.</summary>
public sealed record BranchCashMovementResponse(
    bool IsCashOut, decimal Amount, string Reason, Guid RecordedByEmployeeId, string? RecordedByName, DateTime RecordedAtUtc);
