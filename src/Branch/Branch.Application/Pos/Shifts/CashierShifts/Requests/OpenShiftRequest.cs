namespace Branch.Application.Pos.Shifts.CashierShifts.Requests;

/// <summary>Opens the shift of the signed-in cashier on the device of the request.</summary>
/// <param name="OperationId">Chosen by the client for one opening and repeated with every retry, so that it happens once.</param>
/// <param name="OpeningCashAmount">The cash that is in the drawer before the first sale; zero is allowed.</param>
public sealed record OpenShiftRequest(Guid OperationId, decimal? OpeningCashAmount);
