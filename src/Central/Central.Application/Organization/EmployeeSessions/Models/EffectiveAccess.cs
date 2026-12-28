namespace Central.Application.Organization.EmployeeSessions.Models;

/// <summary>What the employee may do now. With a temporary password, the permissions stay unused until it is replaced.</summary>
public sealed record EffectiveAccess(bool MustChangePassword, IReadOnlyList<string> Permissions);
