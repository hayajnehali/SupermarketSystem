using Central.Application.Organization.EmployeeSessions.Requests;
using Central.Application.Organization.Validators;
using FluentValidation;

namespace Central.Application.Organization.EmployeeSessions.Validators;

/// <summary>
/// يفحص وجود بيانات الدخول وأطوالها قبل أي عمل على قاعدة البيانات.
/// </summary>
public sealed class SignInRequestValidator : AbstractValidator<SignInRequest>
{
    public SignInRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).IsPasswordInput();
    }
}
