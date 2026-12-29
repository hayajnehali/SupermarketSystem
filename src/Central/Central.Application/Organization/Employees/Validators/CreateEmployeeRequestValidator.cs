using Central.Application.Organization.Employees.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص مدخلات الموظف الجديد مبكراً؛ يبقى فحص الدور والفرع والتفرّد في الخدمة.
/// </summary>
public sealed class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator()
    {
        RuleFor(x => x.EmployeeNumber).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Employee number cannot contain leading or trailing whitespace.")
            .MaximumLength(30);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).MaximumLength(254);
    }
}
