using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Countries.Requests;

/// <summary>Replaces the localized name of a country.</summary>
public sealed record UpdateCountryRequest(LocalizedString Name);
