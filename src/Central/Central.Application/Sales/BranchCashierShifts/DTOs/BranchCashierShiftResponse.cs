using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchCashierShifts.DTOs;

/// <summary>وردية فرع كاملة مع ما وصل من فواتيرها، ليظهر إن كان بعضها لم يصل بعد.</summary>
/// <param name="ReceivedSalesCount">How many invoices of the shift Central has; fewer than the sales count means that some are missing.</param>
/// <param name="IsExpectedCashProven">False when the expected cash does not follow from the opening cash, the sales and the movements.</param>
public sealed record BranchCashierShiftResponse(
    BranchCashierShiftSummaryResponse Shift, Guid PosDeviceId, string? DeviceCode, decimal OpeningCashAmount, int SalesCount, decimal CashSalesAmount,
    int ReceivedSalesCount, decimal ReceivedSalesAmount, bool IsExpectedCashProven, Guid CountedByEmployeeId, string? CountedByName,
    DateTime? ClosedAtUtc, Guid? ClosedByEmployeeId, string? ClosedByName, IReadOnlyList<BranchCashMovementResponse> CashMovements,
    IReadOnlyList<CashReviewStepResponse> ReviewSteps);
