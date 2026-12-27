using Central.Application.Organization.EmployeeSessions.Requests;
using FluentValidation;

namespace Central.Application.Organization.EmployeeSessions.Validators;

/// <summary>
/// يفحص وجود معرّف الفرع؛ يبقى فحص تعيين الموظف عليه في الخدمة.
/// </summary>
public sealed class ActiveBranchRequestValidator : AbstractValidator<ActiveBranchRequest>
{
    public ActiveBranchRequestValidator() => RuleFor(x => x.BranchId).NotEmpty();
}
