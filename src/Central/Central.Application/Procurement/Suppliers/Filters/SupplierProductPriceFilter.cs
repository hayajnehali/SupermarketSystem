using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Procurement.Suppliers.Filters;

/// <summary>Search criteria for purchase prices, of one supplier or of one product across its suppliers.</summary>
public sealed class SupplierProductPriceFilter : BaseFilter
{
    public Guid? SupplierId { get; init; }
    public Guid? ProductId { get; init; }

    /// <summary>True for the prices that apply now; false for ended, future and cancelled ones.</summary>
    public bool? IsCurrent { get; init; }
}
