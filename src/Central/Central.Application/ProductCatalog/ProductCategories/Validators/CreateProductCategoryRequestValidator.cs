using Central.Application.Validation;
using Supermarket.BuildingBlocks.Results;
using FluentValidation;
using Central.Application.ProductCatalog.ProductCategories.Requests;
using Central.Application.ProductCatalog.Validators;

namespace Central.Application.ProductCatalog.ProductCategories.Validators;

/// <summary>
/// يفحص مدخلات إنشاء التصنيف مبكراً؛ يبقى فحص التصنيف الأب في الخدمة لأنه يحتاج قاعدة البيانات.
/// </summary>
public sealed class CreateProductCategoryRequestValidator : AbstractValidator<CreateProductCategoryRequest>
{
    public CreateProductCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryCode).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "Category code cannot contain leading or trailing whitespace.")
            .MaximumLength(50);
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(150);
        RuleFor(x => x.Description).MaxLengthPerLanguage(500);
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}
