using Central.Application.ProductCatalog.Validators;
using Central.Domain.ProductCatalog.Products;
using Central.Application.ProductCatalog.Products.Requests;
using Supermarket.BuildingBlocks.Results;
using FluentValidation;
using Central.Application.Validation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص بيانات وحدة المنتج مبكراً، سواء عند إنشاء المنتج أو إضافة وحدة إليه.
/// </summary>
public sealed class ProductUnitRequestValidator : AbstractValidator<ProductUnitRequest>
{
    public ProductUnitRequestValidator()
    {
        RuleFor(x => x.Code).Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(x => x.Trim().Length <= 30).WithMessageKey(ValidationMessageKeys.TooLong, "Product unit code cannot exceed 30 characters.", 30);
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(80);
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.QuantityPrecision).LessThanOrEqualTo((byte)3);
        RuleFor(x => x.IsOpenPackAllowed).Equal(false).When(x => x.Kind != ProductUnitKind.Package)
            .WithMessageKey("Product.OpenPackNeedsPackageUnit", "Open-pack behavior can only be enabled for Package units.");
        RuleFor(x => x.IsWeightBased).Equal(false).When(x => x.Kind != ProductUnitKind.Weight)
            .WithMessageKey("Product.WeightBasedNeedsWeightUnit", "Weight-based behavior can only be enabled for Weight units.");
    }
}
