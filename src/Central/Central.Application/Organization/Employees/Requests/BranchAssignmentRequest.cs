namespace Central.Application.Organization.Employees.Requests;

/// <summary>Assigns a branch, or transfers an assignment to it. Without a time, it applies now.</summary>
public sealed record BranchAssignmentRequest(Guid BranchId, DateTime? EffectiveFromUtc = null, string? Reason = null);
