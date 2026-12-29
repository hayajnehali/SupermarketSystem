using Branch.Domain.Inventory.InventoryMovements;

namespace Branch.Application.Inventory.InventoryMovements.DTOs;

/// <summary>حركة كاملة مع مصدرها وبنودها.</summary>
public sealed record InventoryMovementResponse(
    Guid Id, string MovementNumber, InventoryMovementType Type, string SourceType, Guid SourceId, DateTime OccurredAtUtc,
    Guid ActorEmployeeId, Guid? DeviceId, string? Reason, IReadOnlyList<InventoryMovementLineResponse> Lines);
