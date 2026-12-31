using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Procurement.PurchaseReceipts.DTOs;

/// <summary>بند مستلم بوحدة أمر الشراء؛ المقبول هو ما يجوز بيعه، والتكلفة فارغة لمن لا يملك صلاحية رؤيتها.</summary>
public sealed record PurchaseReceiptLineResponse(
    Guid Id, Guid? PurchaseOrderLineId, Guid ProductId, string? Sku, LocalizedString? ProductName, string? UnitCode, decimal? OrderedQuantity,
    decimal ReceivedQuantity, decimal ExcessQuantity, decimal AcceptedQuantity, DateOnly? ExpiryDate, string? BatchCode,
    string LocationCode, decimal? UnitCost);
