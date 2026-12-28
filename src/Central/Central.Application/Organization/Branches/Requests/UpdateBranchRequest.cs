using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.Branches.Requests;

/// <summary>Replaces the descriptive fields of a branch.</summary>
public sealed record UpdateBranchRequest(
    LocalizedString Name, string TimeZoneId, string? Phone = null, string? Email = null, string? Address = null);
