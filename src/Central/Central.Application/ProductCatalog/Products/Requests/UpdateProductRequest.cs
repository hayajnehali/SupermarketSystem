using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Products.Requests;

/// <summary>Replaces the descriptive fields of a product; the SKU never changes.</summary>
public sealed record UpdateProductRequest(LocalizedString Name, LocalizedString? Description, Guid CategoryId);
