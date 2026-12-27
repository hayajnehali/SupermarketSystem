using Central.Domain.Organization.EmployeeSessions;

namespace Central.Application.Organization.Security;

/// <summary>
/// Records sign-in and session events. They go to the application log until the audit store is designed (TD-56).
/// </summary>
public interface ISecurityEventLog
{
    void SignedIn(Guid userId, Guid sessionId);
    void SignInRejected(Guid? userId, string reason);
    void SignedOut(Guid userId, Guid sessionId);
    void PasswordChanged(Guid userId);
    void ActiveBranchChanged(Guid sessionId, EmployeeSessionBranchChange change);
}
