using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص كمية المكوّن وفترته مبكراً؛ يبقى وجود المنتج المكوّن ووحدته في الخدمة، وتداخل الفترات في Domain.
/// </summary>
public sealed class ProductComponentRequestValidator : AbstractValidator<ProductComponentRequest>
{
    public ProductComponentRequestValidator()
    {
        RuleFor(x => x.ComponentQuantity).GreaterThan(0)
            .Must(x => decimal.Round(x, 3) == x).WithMessage("The component quantity cannot exceed three decimal places.");
        RuleFor(x => x.EffectiveFromUtc).MustBeUtc();
        RuleFor(x => x.EffectiveToUtc).MustBeUtc().GreaterThan(x => x.EffectiveFromUtc);
    }
}
