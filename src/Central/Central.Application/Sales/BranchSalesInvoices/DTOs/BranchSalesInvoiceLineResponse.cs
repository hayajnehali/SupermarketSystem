using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Sales.BranchSalesInvoices.DTOs;

/// <summary>بند كما كان وقت البيع؛ التكلفة فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record BranchSalesInvoiceLineResponse(
    int LineNumber, Guid ProductId, string Sku, LocalizedString ProductName, LocalizedString UnitName, string UnitCode, decimal Quantity,
    decimal UnitPrice, decimal DiscountAmount, decimal NetLineAmount, bool IsWeightTypedIn, decimal? CostAmount);
