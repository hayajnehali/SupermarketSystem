using Central.Domain.ProductCatalog.Products;
using Supermarket.BuildingBlocks.Paging;

namespace Central.Application.ProductCatalog.Products.Filters;

/// <summary>Search criteria for products; the text matches SKU or either localized name.</summary>
public sealed class ProductFilter : BaseFilter
{
    public string? Search { get; init; }
    public Guid? CategoryId { get; init; }
    public ProductStatus? Status { get; init; }
}
