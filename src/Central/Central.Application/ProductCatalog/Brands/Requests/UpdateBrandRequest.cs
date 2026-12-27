using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Brands.Requests;

/// <summary>Replaces the descriptive fields of a brand.</summary>
public sealed record UpdateBrandRequest(LocalizedString Name, LocalizedString? Description);
