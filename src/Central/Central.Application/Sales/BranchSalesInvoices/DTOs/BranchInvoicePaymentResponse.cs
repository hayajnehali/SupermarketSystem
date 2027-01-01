namespace Central.Application.Sales.BranchSalesInvoices.DTOs;

/// <summary>دفعة على الفاتورة؛ المستلم والباقي للنقد فقط.</summary>
public sealed record BranchInvoicePaymentResponse(Guid PaymentMethodId, decimal Amount, decimal? CashReceivedAmount, decimal? ChangeAmount);
