using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Requests;

/// <summary>Application input for creating a Brand.</summary>
public sealed record CreateBrandRequest(string BrandCode, LocalizedString Name);