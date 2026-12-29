using Branch.Domain.Inventory.InventoryMovements;
using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Inventory.InventoryMovements.Filters;

/// <summary>Search criteria for movements; the end of the period is exclusive.</summary>
public sealed class InventoryMovementFilter : BaseFilter
{
    public Guid? ProductId { get; init; }
    public InventoryMovementType? Type { get; init; }
    public DateTime? OccurredFromUtc { get; init; }
    public DateTime? OccurredToUtc { get; init; }
}
