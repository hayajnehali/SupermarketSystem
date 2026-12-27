using Central.Application.ProductCatalog.ProductCategories.Requests;
using Central.Application.ProductCatalog.Validators;
using FluentValidation;

namespace Central.Application.ProductCatalog.ProductCategories.Validators;

/// <summary>
/// يفحص مدخلات تعديل التصنيف مبكراً وفق حدود Domain.
/// </summary>
public sealed class UpdateProductCategoryRequestValidator : AbstractValidator<UpdateProductCategoryRequest>
{
    public UpdateProductCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.Description).MaxLengthPerLanguage(500);
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}
