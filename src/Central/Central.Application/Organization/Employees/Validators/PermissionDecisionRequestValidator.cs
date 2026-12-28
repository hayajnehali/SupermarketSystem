using Central.Application.Organization.Employees.Requests;
using FluentValidation;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص نوع القرار وسببه؛ يبقى فحص الصلاحية نفسها في الخدمة.
/// </summary>
public sealed class PermissionDecisionRequestValidator : AbstractValidator<PermissionDecisionRequest>
{
    public PermissionDecisionRequestValidator()
    {
        RuleFor(x => x.PermissionId).NotEmpty();
        RuleFor(x => x.Effect).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
