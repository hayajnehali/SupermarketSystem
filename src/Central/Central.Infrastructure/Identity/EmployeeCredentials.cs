using System.Security.Cryptography;
using Central.Application.Organization.EmployeeAccounts.Credentials;
using Central.Application.Organization.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Supermarket.BuildingBlocks.Results;
using Supermarket.BuildingBlocks.Time;
using Supermarket.Infrastructure.Shared.Persistence.Repositories;

namespace Central.Infrastructure.Identity;

/// <summary>
/// يطبّق بيانات دخول الموظف عبر ASP.NET Core Identity؛ يحسب المحاولات الفاشلة والقفل المؤقت ولا يحفظ بنفسه.
/// </summary>
public sealed class EmployeeCredentials(
    UserManager<User> users, IBaseRepository<UserRole> userRoles, ISecurityEventLog securityEvents, IClock clock) : IEmployeeCredentials
{
    // No characters that people confuse when they read or type them.
    private const string TemporaryPasswordCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
    private const int TemporaryPasswordLength = 16;

    private static readonly User Nobody = new("nobody", AccountType.Employee);
    private static readonly string NobodyHash = new PasswordHasher<User>().HashPassword(Nobody, Guid.NewGuid().ToString());

    public async Task<Guid?> VerifyPasswordAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is not { AccountType: AccountType.Employee })
            return RejectSignIn(null, "UnknownUser", password);
        if (await users.IsLockedOutAsync(user))
            return RejectSignIn(user.Id, "LockedOut", password);

        if (!await users.CheckPasswordAsync(user, password))
        {
            await RecordFailedPasswordAsync(user);
            securityEvents.SignInRejected(user.Id, "WrongPassword");
            return null;
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        return user.Id;
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("The signed-in account does not exist.");
        if (await users.IsLockedOutAsync(user))
            return Result.Failure(WrongCurrentPassword);

        if (currentPassword == newPassword && await users.CheckPasswordAsync(user, currentPassword))
            return Result.Failure(SamePassword);

        var changed = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (changed.Succeeded)
        {
            user.MustChangePassword = false;
            user.PasswordChangedAtUtc = clock.UtcNow.UtcDateTime;
            return Result.Success();
        }

        if (changed.Errors.All(x => x.Code != nameof(IdentityErrorDescriber.PasswordMismatch)))
            return Result.Failure(ToErrors(changed, "NewPassword"));

        await RecordFailedPasswordAsync(user);
        return Result.Failure(WrongCurrentPassword);
    }

    public Task<bool> AnyAccountExistsAsync(CancellationToken cancellationToken)
        => users.Users.AnyAsync(cancellationToken);

    public Task<Result<Guid>> CreateAccountAsync(string userName, string password)
        => CreateAccountAsync(userName, password, mustChangePassword: false);

    public async Task<Result<TemporaryAccount>> CreateAccountWithTemporaryPasswordAsync(string userName)
    {
        var password = GenerateTemporaryPassword();
        var created = await CreateAccountAsync(userName, password, mustChangePassword: true);
        return created.IsSuccess
            ? Result<TemporaryAccount>.Success(new TemporaryAccount(created.Data, password))
            : Result<TemporaryAccount>.Failure(created.Errors);
    }

    public async Task<string> ResetPasswordAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("The employee has no account.");
        var password = GenerateTemporaryPassword();
        user.MustChangePassword = true;
        user.PasswordChangedAtUtc = clock.UtcNow.UtcDateTime;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        // AddPasswordAsync needs an account without a password, and it updates and validates the account once.
        user.PasswordHash = null;
        EnsureSucceeded(await users.AddPasswordAsync(user, password));
        return password;
    }

    public void AssignRole(Guid userId, Guid roleId) => userRoles.Add(new UserRole(userId, roleId));

    public async Task ChangeRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        if (await userRoles.Query().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken) is { } current)
            current.ChangeTo(roleId);
        else
            AssignRole(userId, roleId);
    }

    private async Task<Result<Guid>> CreateAccountAsync(string userName, string password, bool mustChangePassword)
    {
        var user = new User(userName, AccountType.Employee)
        {
            MustChangePassword = mustChangePassword, PasswordChangedAtUtc = clock.UtcNow.UtcDateTime
        };
        var created = await users.CreateAsync(user, password);
        if (created.Succeeded)
            return Result<Guid>.Success(user.Id);
        return created.Errors.Any(x => x.Code == nameof(IdentityErrorDescriber.DuplicateUserName))
            ? Result<Guid>.Failure(Error.Conflict(
                "EmployeeAccount.UserNameInUse", $"User name '{userName}' is already in use.", userName))
            : Result<Guid>.Failure(ToErrors(created, field: null));
    }

    private static string GenerateTemporaryPassword()
        => RandomNumberGenerator.GetString(TemporaryPasswordCharacters, TemporaryPasswordLength);

    private static Error SamePassword => Error.Validation(
        "EmployeeAccount.SamePassword", "The new password must differ from the current one.", "NewPassword");

    private static Error WrongCurrentPassword => Error.Validation(
        "EmployeeAccount.WrongCurrentPassword", "The current password is incorrect.", "CurrentPassword");

    // Hashing anyway keeps the response time from telling which accounts exist or are locked.
    private Guid? RejectSignIn(Guid? userId, string reason, string password)
    {
        users.PasswordHasher.VerifyHashedPassword(Nobody, NobodyHash, password);
        securityEvents.SignInRejected(userId, reason);
        return null;
    }

    private async Task RecordFailedPasswordAsync(User user) => EnsureSucceeded(await users.AccessFailedAsync(user));

    private static void EnsureSucceeded(IdentityResult result)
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
