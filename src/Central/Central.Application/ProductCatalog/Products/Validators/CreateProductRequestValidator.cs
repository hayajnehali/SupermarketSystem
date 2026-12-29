using Supermarket.Application.Shared.Validation;
using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص مدخلات إنشاء المنتج ووحداته مبكراً؛ تبقى المراجع وتفرّد SKU وقواعد الوحدات مجتمعة في الخدمة وDomain.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator(IValidator<ProductUnitRequest> unitValidator)
    {
        RuleFor(x => x.Sku).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => !x.Any(char.IsWhiteSpace))
            .WithMessageKey("Product.SkuHasWhitespace", "SKU cannot contain whitespace. The value is never trimmed or normalized.")
            .MaximumLength(60);
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(200);
        RuleFor(x => x.Description).MaxLengthPerLanguage(2000);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Units).NotNull();
        RuleForEach(x => x.Units).NotNull().SetValidator(unitValidator);
    }
}
