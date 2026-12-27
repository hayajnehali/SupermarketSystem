using Central.Application.Organization.InitialSetup.Requests;
using Central.Application.Organization.Validators;
using FluentValidation;

namespace Central.Application.Organization.InitialSetup.Validators;

/// <summary>
/// يفحص مدخلات الإعداد الأول وفق حدود Domain قبل إنشاء أي سجل.
/// </summary>
public sealed class InitialSetupRequestValidator : AbstractValidator<InitialSetupRequest>
{
    public InitialSetupRequestValidator()
    {
        RuleFor(x => x.EmployeeNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).IsPasswordInput();
    }
}
