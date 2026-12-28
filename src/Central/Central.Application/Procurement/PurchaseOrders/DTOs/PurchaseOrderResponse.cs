using Central.Domain.Procurement.PurchaseOrders;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Procurement.PurchaseOrders.DTOs;

/// <summary>A purchase order with its current lines and the list of its approvals.</summary>
public sealed record PurchaseOrderResponse(
    Guid Id,
    string PurchaseOrderNumber,
    Guid SupplierId,
    string SupplierCode,
    string SupplierName,
    Guid BranchId,
    string BranchCode,
    LocalizedString BranchName,
    DateOnly OrderDate,
    DateOnly? ExpectedDeliveryDate,
    string? Terms,
    PurchaseOrderStatus Status,
    string CurrencyCode,
    decimal Subtotal,
    int? CurrentRevisionNumber,
    Guid? CreatedByUserId,
    DateTime CreatedAtUtc,
    Guid? ApprovedByUserId,
    DateTime? ApprovedAtUtc,
    Guid? CancelledByUserId,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    IReadOnlyList<PurchaseOrderLineResponse> Lines,
    IReadOnlyList<PurchaseOrderRevisionSummaryResponse> Revisions);
