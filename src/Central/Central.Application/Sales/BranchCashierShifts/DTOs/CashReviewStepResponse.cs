using Central.Domain.Sales.BranchCashierShifts;

namespace Central.Application.Sales.BranchCashierShifts.DTOs;

/// <summary>خطوة في المراجعة ومن قام بها.</summary>
public sealed record CashReviewStepResponse(
    CashReviewStatus ResultingStatus, string? Note, Guid ReviewedByEmployeeId, string? ReviewedByName, DateTime ReviewedAtUtc);
