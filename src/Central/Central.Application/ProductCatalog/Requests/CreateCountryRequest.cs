namespace Central.Application.ProductCatalog.Requests;

/// <summary>Application input for creating a Country; this is not a CQRS command.</summary>
public sealed record CreateCountryRequest(string CountryCode, string Name);
