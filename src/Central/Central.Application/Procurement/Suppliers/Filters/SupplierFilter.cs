using Central.Domain.Procurement.Suppliers;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.Procurement.Suppliers.Filters;

/// <summary>Search criteria for suppliers; the text matches the code or the legal name.</summary>
public sealed class SupplierFilter : BaseFilter
{
    public string? Search { get; init; }
    public SupplierStatus? Status { get; init; }
}
