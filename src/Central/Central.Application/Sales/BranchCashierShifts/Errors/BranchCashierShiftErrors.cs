using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Sales.BranchCashierShifts.Errors;

/// <summary>
/// أخطاء ورديات الفروع في المركز.
/// </summary>
public static class BranchCashierShiftErrors
{
    public const string RuleViolation = "CashierShift.RuleViolation";

    public static Error NotFound(Guid cashierShiftId) => Error.NotFound(
        "CashierShift.NotFound", $"Cashier shift '{cashierShiftId}' does not exist.");
}
