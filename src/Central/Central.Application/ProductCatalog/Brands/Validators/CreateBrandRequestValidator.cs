using Central.Application.Validation;
using Supermarket.BuildingBlocks.Results;
using FluentValidation;
using Central.Application.ProductCatalog.Brands.Requests;
using Central.Application.ProductCatalog.Validators;

namespace Central.Application.ProductCatalog.Brands.Validators;

/// <summary>
/// يفحص مدخلات إنشاء العلامة التجارية مبكراً وفق حدود Domain.
/// </summary>
public sealed class CreateBrandRequestValidator : AbstractValidator<CreateBrandRequest>
{
    public CreateBrandRequestValidator()
    {
        RuleFor(x => x.BrandCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Brand code cannot contain leading or trailing whitespace.")
            .MaximumLength(50);
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.Description).MaxLengthPerLanguage(500);
    }
}
