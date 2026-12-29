using Branch.Domain.Inventory.InventoryMovements;

namespace Branch.Application.Inventory.InventoryMovements.DTOs;

/// <summary>حركة في قائمة البحث.</summary>
public sealed record InventoryMovementSummaryResponse(
    Guid Id, string MovementNumber, InventoryMovementType Type, DateTime OccurredAtUtc, Guid ActorEmployeeId,
    string? Reason, int LineCount);
