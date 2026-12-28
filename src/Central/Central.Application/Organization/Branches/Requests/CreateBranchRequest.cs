using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.Branches.Requests;

/// <summary>Input for creating a branch; the code never changes later.</summary>
public sealed record CreateBranchRequest(
    string BranchCode,
    LocalizedString Name,
    string TimeZoneId,
    string? Phone = null,
    string? Email = null,
    string? Address = null);
