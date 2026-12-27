using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Security;
using Central.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;

namespace Central.Infrastructure.Identity;

/// <summary>
/// يطبّق بيانات دخول الموظف عبر ASP.NET Core Identity؛ يحسب المحاولات الفاشلة والقفل المؤقت ولا يحفظ بنفسه.
/// </summary>
public sealed class EmployeeCredentials(
    UserManager<User> users, IBaseRepository<UserRole> userRoles, ISecurityEventLog securityEvents) : IEmployeeCredentials
{
    private static readonly User Nobody = new("nobody", AccountType.Employee);
    private static readonly string NobodyHash = new PasswordHasher<User>().HashPassword(Nobody, Guid.NewGuid().ToString());

    public async Task<Guid?> VerifyAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is not { AccountType: AccountType.Employee })
            return Reject(null, "UnknownUser", password);
        if (await users.IsLockedOutAsync(user))
            return Reject(user.Id, "LockedOut", password);

        if (!await users.CheckPasswordAsync(user, password))
        {
            await CountFailureAsync(user);
            securityEvents.SignInRejected(user.Id, "WrongPassword");
            return null;
        }

        EnsureUpdated(await users.ResetAccessFailedCountAsync(user));
        return user.Id;
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("The signed-in account does not exist.");
        if (await users.IsLockedOutAsync(user))
            return Result.Failure(WrongCurrentPassword);

        var changed = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (changed.Succeeded)
            return Result.Success();
        if (changed.Errors.All(x => x.Code != nameof(IdentityErrorDescriber.PasswordMismatch)))
            return Result.Failure(ToErrors(changed, "NewPassword"));

        await CountFailureAsync(user);
        return Result.Failure(WrongCurrentPassword);
    }

    public Task<bool> AnyAccountExistsAsync(CancellationToken cancellationToken)
        => users.Users.AnyAsync(cancellationToken);

    public async Task<Result<Guid>> CreateAsync(string userName, string password)
    {
        var user = new User(userName, AccountType.Employee);
        var created = await users.CreateAsync(user, password);
        return created.Succeeded
            ? Result<Guid>.Success(user.Id)
            : Result<Guid>.Failure(ToErrors(created, field: null));
    }

    public void AssignRole(Guid userId, Guid roleId) => userRoles.Add(new UserRole(userId, roleId));

    private static Error WrongCurrentPassword => Error.Validation(
        "EmployeeAccount.WrongCurrentPassword", "The current password is incorrect.", "CurrentPassword");

    // Hashing anyway keeps the response time from telling which accounts exist or are locked.
    private Guid? Reject(Guid? userId, string reason, string password)
    {
        users.PasswordHasher.VerifyHashedPassword(Nobody, NobodyHash, password);
        securityEvents.SignInRejected(userId, reason);
        return null;
    }

    private async Task CountFailureAsync(User user) => EnsureUpdated(await users.AccessFailedAsync(user));

    private static void EnsureUpdated(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"The account could not be updated: {string.Join(", ", result.Errors.Select(x => x.Code))}.");
    }

    // The codes come from ASP.NET Core Identity. The minimum length is the only limit that its messages show.
    private Error[] ToErrors(IdentityResult result, string? field)
        => [.. result.Errors.Select(x => Error.Validation(
            $"EmployeeAccount.{x.Code}", x.Description, field, users.Options.Password.RequiredLength))];
}
