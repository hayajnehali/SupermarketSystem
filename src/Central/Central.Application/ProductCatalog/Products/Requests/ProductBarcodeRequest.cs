using Central.Domain.ProductCatalog.Products;

namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Input for associating a barcode with a product or one of its units.</summary>
public sealed record ProductBarcodeRequest(
    string Value,
    ProductBarcodeType Type,
    Guid? ProductUnitId = null,
    bool IsPrimary = false);
