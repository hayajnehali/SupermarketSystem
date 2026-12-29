using Central.Application.Organization.Security;
using Central.Domain.Organization.EmployeeSessions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Central.Infrastructure.Identity;

/// <summary>
/// يكتب أحداث الدخول والجلسة في سجل التطبيق دون اسم المستخدم المُدخل، لأن المستخدم قد يكتب كلمة السر مكانه.
/// </summary>
public sealed class SecurityEventLog(
    ILogger<SecurityEventLog> logger, IHttpContextAccessor httpContextAccessor) : ISecurityEventLog
{
    private string? Address => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public void SignedIn(Guid userId, Guid sessionId)
        => logger.LogInformation("Signed in. User {UserId}, session {SessionId}, address {Address}.", userId, sessionId, Address);

    public void VerifiedForBranch(Guid userId, Guid branchId)
        => logger.LogInformation("Verified for a branch. User {UserId}, branch {BranchId}, address {Address}.", userId, branchId, Address);

    public void SignInRejected(Guid? userId, string reason)
        => logger.LogWarning("Sign-in rejected: {Reason}. User {UserId}, address {Address}.", reason, userId, Address);

    public void SignedOut(Guid userId, Guid sessionId)
        => logger.LogInformation("Signed out. User {UserId}, session {SessionId}.", userId, sessionId);

    public void PasswordChanged(Guid userId)
        => logger.LogInformation("Password changed. User {UserId}, address {Address}.", userId, Address);

    public void ActiveBranchChanged(Guid sessionId, EmployeeSessionBranchChange change)
        => logger.LogInformation(
            "Active branch changed. User {UserId}, session {SessionId}, from {PreviousBranchId} to {NewBranchId}.",
            change.ActorUserId, sessionId, change.PreviousBranchId, change.NewBranchId);
}
