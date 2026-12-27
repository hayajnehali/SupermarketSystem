namespace Central.Application.Organization.EmployeeSessions.Requests;

/// <summary>The branch that becomes the session's only active branch.</summary>
public sealed record ActiveBranchRequest(Guid BranchId);
