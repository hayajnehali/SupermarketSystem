namespace Branch.Application.Pos.Sales.SalesInvoices.DTOs;

/// <summary>دفعة على الفاتورة؛ المستلم والباقي للنقد فقط.</summary>
public sealed record InvoicePaymentResponse(Guid PaymentMethodId, decimal Amount, decimal? CashReceivedAmount, decimal? ChangeAmount);
