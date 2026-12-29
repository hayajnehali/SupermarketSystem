using Branch.Domain.Inventory.InventoryQuarantines;
using Supermarket.BuildingBlocks.Paging;

namespace Branch.Application.Inventory.InventoryQuarantines.Filters;

/// <summary>Search criteria for quarantines.</summary>
public sealed class InventoryQuarantineFilter : BaseFilter
{
    public Guid? ProductId { get; init; }
    public InventoryQuarantineStatus? Status { get; init; }
}
