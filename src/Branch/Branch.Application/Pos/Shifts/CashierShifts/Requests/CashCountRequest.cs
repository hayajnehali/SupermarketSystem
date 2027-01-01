namespace Branch.Application.Pos.Shifts.CashierShifts.Requests;

/// <summary>The cash that the employee counted in the drawer; it cannot be changed after it is sent.</summary>
public sealed record CashCountRequest(decimal? CountedCashAmount);
