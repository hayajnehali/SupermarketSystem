using Branch.Domain.Inventory.InventoryQuarantines;
using Supermarket.Domain.Shared.ValueObjects;

namespace Branch.Application.Inventory.InventoryQuarantines.DTOs;

/// <summary>كمية معزولة مع سببها ومن عزلها ومتى (BRS-INV-035).</summary>
public sealed record InventoryQuarantineResponse(
    Guid Id, Guid ProductId, string? Sku, LocalizedString? ProductName, Guid InventoryBatchId, string? BatchCode, DateOnly? ExpiryDate,
    Guid WarehouseLocationId, string LocationCode, decimal Quantity, InventoryQuarantineReason Reason, string? Description,
    InventoryQuarantineStatus Status, Guid RecordedByEmployeeId, DateTime RecordedAtUtc);
