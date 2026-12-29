namespace Central.Application.Organization.EmployeeSessions.Models;

/// <summary>
/// What sign-in needs to know about the employee; branches are the current, active assignments by code.
/// A central administrator may work without a branch.
/// </summary>
public sealed record SignInProfile(Guid EmployeeId, bool IsActive, bool IsCentralAdmin, bool MustChangePassword, IReadOnlyList<Guid> BranchIds);
