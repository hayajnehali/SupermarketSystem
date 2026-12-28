using Central.Domain.Organization.Branches;
using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.Branches.DTOs;

/// <summary>بيانات الفرع وحالته.</summary>
public sealed record BranchResponse(
    Guid Id,
    string BranchCode,
    LocalizedString Name,
    string TimeZoneId,
    string? Phone,
    string? Email,
    string? Address,
    BranchStatus Status);
