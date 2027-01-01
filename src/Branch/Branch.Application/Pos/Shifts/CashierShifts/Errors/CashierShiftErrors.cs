using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Pos.Shifts.CashierShifts.Errors;

/// <summary>
/// أخطاء وردية الكاشير ودرج النقد.
/// </summary>
public static class CashierShiftErrors
{
    public const string RuleViolation = "CashierShift.RuleViolation";

    public static readonly Error NoOpenShift = Error.Conflict(
        "CashierShift.NoOpenShift", "The employee has no open shift.");

    /// <summary>The same state as NoOpenShift, for a query.</summary>
    public static readonly Error NoUnclosedShift = Error.NotFound(
        "CashierShift.NoUnclosedShift", "The employee has no shift that is not closed.");

    public static readonly Error OpenOnAnotherDevice = Error.Conflict(
        "CashierShift.OpenOnAnotherDevice", "The shift of the employee is open on another device.");

    public static readonly Error AlreadyOpen = Error.Conflict(
        "CashierShift.AlreadyOpen", "The employee already has a shift that is not closed.");

    public static readonly Error DeviceInUse = Error.Conflict(
        "CashierShift.DeviceInUse", "Another employee has a shift on this device that is not closed.");

    public static readonly Error NotPointOfSale = Error.Conflict(
        "CashierShift.NotPointOfSale", "A shift can only be opened on a point of sale.");

    public static readonly Error MovementAlreadyRecorded = Error.Conflict(
        "CashierShift.MovementAlreadyRecorded", "This cash movement is already recorded.");

    public static Error NotFound(Guid cashierShiftId) => Error.NotFound(
        "CashierShift.NotFound", $"Cashier shift '{cashierShiftId}' does not exist.");
}
