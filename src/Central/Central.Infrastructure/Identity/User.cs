using Microsoft.AspNetCore.Identity;

namespace Central.Infrastructure.Identity;

/// <summary>
/// نوع الحساب؛ الحساب لموظف أو لعميل، ولا يكون للاثنين معاً (TD-29).
/// </summary>
public enum AccountType : byte { Employee = 1, Customer = 2 }

/// <summary>
/// حساب الدخول الموحّد في ASP.NET Core Identity؛ يحمل بيانات الاعتماد فقط، وتبقى بيانات العمل في Employee.
/// </summary>
public sealed class User : IdentityUser<Guid>
{
    private User() { }

    public User(string userName, AccountType accountType) : base(userName)
    {
        Id = Guid.NewGuid();
        AccountType = accountType;
    }

    public AccountType AccountType { get; private set; }

    /// <summary>The password is temporary: until it is replaced, the account can do nothing else.</summary>
    public bool MustChangePassword { get; set; }

    /// <summary>Branches refuse an offline sign-in that Central checked before this time (TD-65).</summary>
    public DateTime? PasswordChangedAtUtc { get; set; }
}
