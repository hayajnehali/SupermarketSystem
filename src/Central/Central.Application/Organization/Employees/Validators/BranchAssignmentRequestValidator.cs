using Central.Application.Organization.Employees.Requests;
using FluentValidation;

namespace Central.Application.Organization.Employees.Validators;

/// <summary>
/// يفحص وجود الفرع في الطلب وطول السبب؛ تبقى حالة الفرع والتداخل في الخدمة وDomain.
/// </summary>
public sealed class BranchAssignmentRequestValidator : AbstractValidator<BranchAssignmentRequest>
{
    public BranchAssignmentRequestValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
