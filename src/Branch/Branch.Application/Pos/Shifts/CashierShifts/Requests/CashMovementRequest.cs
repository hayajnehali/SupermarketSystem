namespace Branch.Application.Pos.Shifts.CashierShifts.Requests;

/// <summary>Puts cash into the drawer of an open shift or takes it out, apart from sales.</summary>
/// <param name="OperationId">Chosen by the client for one movement and repeated with every retry, so that it happens once.</param>
public sealed record CashMovementRequest(Guid OperationId, CashMovementDirection Direction, decimal? Amount, string Reason);
