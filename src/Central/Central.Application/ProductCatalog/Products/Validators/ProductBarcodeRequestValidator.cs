using Supermarket.Application.Shared.Validation;
using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص شكل الباركود مبكراً؛ تبقى أطوال الأنواع ورقم التحقق والتفرّد في Domain والخدمة.
/// </summary>
public sealed class ProductBarcodeRequestValidator : AbstractValidator<ProductBarcodeRequest>
{
    public ProductBarcodeRequestValidator()
    {
        RuleFor(x => x.Value).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x.Trim().Length <= 64).WithMessageKey(ValidationMessageKeys.TooLong, "The barcode cannot exceed 64 characters.", 64)
            .Must(x => !x.Trim().Any(char.IsWhiteSpace)).WithMessageKey("Product.BarcodeHasWhitespace", "Only surrounding barcode whitespace may be trimmed.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ProductUnitId).NotEqual(Guid.Empty);
    }
}
