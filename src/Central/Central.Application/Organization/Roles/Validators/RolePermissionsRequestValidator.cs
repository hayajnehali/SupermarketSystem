using Central.Application.Organization.Roles.Requests;
using FluentValidation;

namespace Central.Application.Organization.Roles.Validators;

/// <summary>
/// يفحص وجود قائمة الصلاحيات؛ القائمة الفارغة مسموحة وتعني دوراً دون صلاحيات.
/// </summary>
public sealed class RolePermissionsRequestValidator : AbstractValidator<RolePermissionsRequest>
{
    public RolePermissionsRequestValidator() => RuleFor(x => x.PermissionIds).NotNull();
}
