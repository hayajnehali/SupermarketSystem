using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Central.Application.ProductCatalog.Products.Requests;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص معامل التحويل وفترته مبكراً؛ تبقى ملكية الوحدات وتداخل الفترات في Domain.
/// </summary>
public sealed class ProductUnitConversionRequestValidator : AbstractValidator<ProductUnitConversionRequest>
{
    public ProductUnitConversionRequestValidator()
    {
        RuleFor(x => x.FromProductUnitId).NotEmpty();
        RuleFor(x => x.ToProductUnitId).NotEmpty();
        RuleFor(x => x.ConversionFactor).GreaterThan(0)
            .Must(x => decimal.Round(x, 6) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The conversion factor cannot exceed six decimal places.", 6);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc).GreaterThan(x => x.EffectiveFromUtc)
            .WithMessageKey(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.");
    }
}
