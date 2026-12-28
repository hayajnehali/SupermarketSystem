namespace Central.Application.Organization.Employees.Requests;

/// <summary>Ends a branch assignment. Without a time, it ends now.</summary>
public sealed record EndAssignmentRequest(DateTime? EffectiveToUtc = null);
