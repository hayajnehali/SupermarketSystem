using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Procurement.Suppliers.Filters;

/// <summary>Search criteria for supplier codes and barcodes; the text matches either of them.</summary>
public sealed class SupplierProductIdentifierFilter : BaseFilter
{
    public Guid? SupplierId { get; init; }
    public Guid? ProductId { get; init; }
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}
