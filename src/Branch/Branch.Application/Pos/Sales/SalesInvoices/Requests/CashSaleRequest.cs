namespace Branch.Application.Pos.Sales.SalesInvoices.Requests;

/// <summary>A whole sale that the customer paid in cash.</summary>
/// <param name="OperationId">Chosen by the client for one sale and repeated with every retry; a repeated sale returns the same invoice.</param>
/// <param name="CashReceivedAmount">What the customer handed over; the answer says how much to give back.</param>
public sealed record CashSaleRequest(Guid OperationId, IReadOnlyList<CashSaleLineRequest> Lines, decimal? CashReceivedAmount);
