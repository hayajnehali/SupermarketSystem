using Central.Application.Organization.Branches.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Organization.Branches.Validators;

/// <summary>
/// يفحص مدخلات إنشاء الفرع مبكراً وفق حدود Domain.
/// </summary>
public sealed class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.BranchCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Branch code cannot contain leading or trailing whitespace.")
            .MaximumLength(10);
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.TimeZoneId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Email).MaximumLength(254);
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
