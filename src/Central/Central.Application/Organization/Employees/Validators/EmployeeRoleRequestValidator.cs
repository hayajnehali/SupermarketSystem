using Central.Application.Organization.Employees.Requests;
using FluentValidation;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص وجود الدور في الطلب؛ تبقى حالة الدور نفسه في الخدمة.
/// </summary>
public sealed class EmployeeRoleRequestValidator : AbstractValidator<EmployeeRoleRequest>
{
    public EmployeeRoleRequestValidator() => RuleFor(x => x.RoleId).NotEmpty();
}
