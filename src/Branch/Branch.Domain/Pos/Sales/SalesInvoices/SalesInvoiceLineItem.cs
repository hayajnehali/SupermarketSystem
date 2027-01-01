using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// ما يُباع في بند واحد كما كان وقت البيع؛ تحسب الفاتورة المبالغ والكمية الأساسية منه بنفسها.
/// </summary>
/// <param name="ConversionFactor">How many inventory base units one sold unit holds.</param>
/// <param name="ManualWeightEnteredByEmployeeId">Required exactly when the weight was typed in by hand.</param>
public sealed record SalesInvoiceLineItem(
    Guid ProductId, Guid ProductUnitId, string Sku, LocalizedString ProductName, LocalizedString UnitName, string UnitCode,
    decimal Quantity, decimal ConversionFactor, decimal UnitPrice, WeightSource? WeightSource = null,
    Guid? ManualWeightEnteredByEmployeeId = null, decimal DiscountAmount = 0m);
