namespace Central.Application.Organization.EmployeeSessions.Models;

/// <summary>An employee whose password is correct and who may work in the branch; no branch means central administration.</summary>
public sealed record VerifiedSignIn(Guid UserId, Guid EmployeeId, Guid? BranchId, bool MustChangePassword);
