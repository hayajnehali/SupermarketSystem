using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص معامل التحويل وفترته مبكراً؛ تبقى ملكية الوحدات وتداخل الفترات في Domain.
/// </summary>
public sealed class ProductUnitConversionRequestValidator : AbstractValidator<ProductUnitConversionRequest>
{
    public ProductUnitConversionRequestValidator()
    {
        RuleFor(x => x.ConversionFactor).GreaterThan(0)
            .Must(x => decimal.Round(x, 6) == x).WithMessage("The conversion factor cannot exceed six decimal places.");
        RuleFor(x => x.EffectiveFromUtc).MustBeUtc();
        RuleFor(x => x.EffectiveToUtc).MustBeUtc().GreaterThan(x => x.EffectiveFromUtc);
    }
}
