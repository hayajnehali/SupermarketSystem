using Central.Application.Organization.Employees.Requests;
using FluentValidation;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص بيانات تواصل الموظف مبكراً وفق حدود Domain.
/// </summary>
public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).MaximumLength(254);
    }
}
