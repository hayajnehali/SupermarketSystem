using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Countries.Requests;

/// <summary>Application input for creating a Country.</summary>
public sealed record CreateCountryRequest(string CountryCode, LocalizedString Name);