using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.PurchaseOrders.DTOs;

/// <summary>One ordered item, of the current order or of one revision. The received quantity leaves out any excess.</summary>
public sealed record PurchaseOrderLineResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    LocalizedString ProductName,
    Guid ProductUnitId,
    string UnitCode,
    string? SupplierProductCode,
    decimal OrderedQuantity,
    decimal ReceivedQuantity,
    decimal UnitPurchasePrice,
    decimal LineTotal);
