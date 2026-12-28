namespace Central.Application.ProductCatalog.Products.Models;

/// <summary>
/// The parts of a product that a use case loads: every part that its Domain rule reads or changes, and no other.
/// </summary>
[Flags]
public enum ProductParts
{
    None = 0,
    Units = 1,
    Barcodes = 2,
    UnitConversions = 4,
    Components = 8
}
