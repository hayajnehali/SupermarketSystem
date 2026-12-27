using Supermarket.BuildingBlocks.Results;
using FluentValidation;
using Central.Application.Validation;
using Central.Application.ProductCatalog.Products.Requests;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص كمية المكوّن وفترته مبكراً؛ يبقى وجود المنتج المكوّن ووحدته في الخدمة، وتداخل الفترات في Domain.
/// </summary>
public sealed class ProductComponentRequestValidator : AbstractValidator<ProductComponentRequest>
{
    public ProductComponentRequestValidator()
    {
        RuleFor(x => x.ComponentQuantity).GreaterThan(0)
            .Must(x => decimal.Round(x, 3) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The component quantity cannot exceed three decimal places.", 3);
        RuleFor(x => x.EffectiveFromUtc).MustBeUtc();
        RuleFor(x => x.EffectiveToUtc).MustBeUtc().GreaterThan(x => x.EffectiveFromUtc)
            .WithMessageKey(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.");
    }
}
