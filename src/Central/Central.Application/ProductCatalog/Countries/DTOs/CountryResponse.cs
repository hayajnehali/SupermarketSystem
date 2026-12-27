using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.ProductCatalog.Countries.DTOs;

/// <summary>بيانات الدولة المعروضة خارج طبقة Application.</summary>
public sealed record CountryResponse(Guid Id, string CountryCode, LocalizedString Name, bool IsActive);
