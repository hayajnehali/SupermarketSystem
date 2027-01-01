using Branch.Domain.Pos.Sales.SalesInvoices;

namespace Branch.Application.Pos.Sales.SalesInvoices.Requests;

/// <summary>One product unit in the basket.</summary>
/// <param name="DisplayedUnitPrice">
/// The price that the cashier and the customer saw. It never sets the price: a sale with another price than the current one
/// is refused, so that the new price is shown and confirmed first (PRC-12).
/// </param>
/// <param name="WeightSource">Required for a unit that is sold by weight, and only for it.</param>
public sealed record CashSaleLineRequest(
    Guid ProductId, Guid ProductUnitId, decimal Quantity, decimal? DisplayedUnitPrice, WeightSource? WeightSource = null);
