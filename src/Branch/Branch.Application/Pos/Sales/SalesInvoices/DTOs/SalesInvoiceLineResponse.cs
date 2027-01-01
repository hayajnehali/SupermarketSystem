using Branch.Domain.Pos.Sales.SalesInvoices;
using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Pos.Sales.SalesInvoices.DTOs;

/// <summary>بند كما كان وقت البيع؛ المبلغ بدقته الكاملة، والتكلفة فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record SalesInvoiceLineResponse(
    int LineNumber, Guid ProductId, Guid ProductUnitId, string Sku, LocalizedString ProductName, LocalizedString UnitName,
    string UnitCode, decimal Quantity, decimal UnitPrice, decimal NetLineAmount, WeightSource? WeightSource, decimal? CostAmount);
