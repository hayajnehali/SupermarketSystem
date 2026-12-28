using Supermarket.Domain.Shared.ValueObjects;

namespace Central.Application.Organization.Employees.DTOs;

/// <summary>تعيين الموظف على فرع خلال فترة.</summary>
public sealed record BranchAssignmentResponse(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    LocalizedString BranchName,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string? Reason,
    Guid AssignedByUserId);
