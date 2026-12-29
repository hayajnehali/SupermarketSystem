using Central.Application.Organization.Branches.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;

namespace Central.Application.Organization.Branches.Validators;

/// <summary>
/// يفحص مدخلات تعديل الفرع مبكراً وفق حدود Domain.
/// </summary>
public sealed class UpdateBranchRequestValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchRequestValidator()
    {
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.TimeZoneId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).MaximumLength(254);
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
