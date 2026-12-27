using Central.Application.ProductCatalog.Brands.Requests;
using Central.Application.ProductCatalog.Validators;
using FluentValidation;

namespace Central.Application.ProductCatalog.Brands.Validators;

/// <summary>
/// يفحص مدخلات تعديل العلامة التجارية مبكراً وفق حدود Domain.
/// </summary>
public sealed class UpdateBrandRequestValidator : AbstractValidator<UpdateBrandRequest>
{
    public UpdateBrandRequestValidator()
    {
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.Description).MaxLengthPerLanguage(500);
    }
}
