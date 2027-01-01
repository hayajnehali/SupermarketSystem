namespace Branch.Application.Pos.Shifts.CashierShifts.Repositories;

/// <summary>The parts of a shift that a use case needs; a part that is not loaded looks empty to Domain.</summary>
[Flags]
public enum CashierShiftParts { None = 0, CashDrawerTransactions = 1, Reconciliation = 2 }
