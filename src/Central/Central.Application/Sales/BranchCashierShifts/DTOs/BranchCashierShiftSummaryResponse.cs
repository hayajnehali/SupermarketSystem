using Central.Domain.Sales.BranchCashierShifts;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchCashierShifts.DTOs;

/// <summary>وردية فرع في قائمة المراجعة؛ الفرق السالب نقص في الدرج.</summary>
public sealed record BranchCashierShiftSummaryResponse(
    Guid CashierShiftId, Guid BranchId, LocalizedString BranchName, Guid CashierEmployeeId, string? CashierName, DateTime OpenedAtUtc,
    DateTime CountedAtUtc, decimal ExpectedCashAmount, decimal CountedCashAmount, decimal DifferenceAmount, string? DifferenceReason,
    CashReviewStatus ReviewStatus);
