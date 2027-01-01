namespace Branch.Application.Pos.Sales.SalesInvoices.DTOs;

/// <summary>نتيجة البيع: رقم الفاتورة والإجمالي والباقي للزبون.</summary>
public sealed record CompletedSaleResponse(
    Guid SalesInvoiceId, string InvoiceNumber, DateTime CompletedAtUtc, decimal TotalAmount, decimal CashReceivedAmount, decimal ChangeAmount);
