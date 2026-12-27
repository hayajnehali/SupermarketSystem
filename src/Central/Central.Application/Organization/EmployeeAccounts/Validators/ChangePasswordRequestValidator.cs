using Central.Application.Organization.EmployeeAccounts.Requests;
using Central.Application.Organization.Validators;
using FluentValidation;

namespace Central.Application.Organization.EmployeeAccounts.Validators;

/// <summary>
/// يفحص وجود كلمتي السر وطولهما الأقصى؛ تبقى سياسة كلمة السر في مخزن الهوية.
/// </summary>
public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).IsPasswordInput();
        RuleFor(x => x.NewPassword).IsPasswordInput();
    }
}
