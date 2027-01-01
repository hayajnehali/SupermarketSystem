namespace Branch.Application.Pos.Shifts.CashierShifts.Requests;

/// <summary>Why the counted cash differs from the expected cash; it closes the shift.</summary>
public sealed record CashDifferenceReasonRequest(string Reason);
