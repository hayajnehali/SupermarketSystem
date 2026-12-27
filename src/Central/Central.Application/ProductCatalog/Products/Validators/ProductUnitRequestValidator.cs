using Central.Application.ProductCatalog.Products.Requests;
using Central.Application.ProductCatalog.Validators;
using Central.Domain.ProductCatalog.Products;
using FluentValidation;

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
            .Must(x => x.Trim().Length <= 30).WithMessage("Product unit code cannot exceed 30 characters.");
        RuleFor(x => x.Name).NotNull().MaxLengthPerLanguage(80);
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.QuantityPrecision).LessThanOrEqualTo((byte)3);
        RuleFor(x => x.IsOpenPackAllowed).Equal(false).When(x => x.Kind != ProductUnitKind.Package)
            .WithMessage("Open-pack behavior can only be enabled for Package units.");
        RuleFor(x => x.IsWeightBased).Equal(false).When(x => x.Kind != ProductUnitKind.Weight)
            .WithMessage("Weight-based behavior can only be enabled for Weight units.");
    }
}
