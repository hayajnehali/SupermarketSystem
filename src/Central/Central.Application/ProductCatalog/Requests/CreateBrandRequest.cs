namespace Central.Application.ProductCatalog.Requests;

/// <summary>Application input for creating a Brand; this is not a CQRS command.</summary>
public sealed record CreateBrandRequest(string BrandCode, string Name);
