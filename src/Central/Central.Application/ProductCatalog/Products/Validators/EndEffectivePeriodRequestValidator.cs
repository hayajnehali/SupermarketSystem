using Central.Application.ProductCatalog.Products.Requests;
using FluentValidation;

namespace Central.Application.ProductCatalog.Products.Validators;

/// <summary>
/// يفحص أن وقت إنهاء الفترة بتوقيت UTC؛ تبقى مقارنته ببداية الفترة في Domain.
/// </summary>
public sealed class EndEffectivePeriodRequestValidator : AbstractValidator<EndEffectivePeriodRequest>
{
    public EndEffectivePeriodRequestValidator()
        => RuleFor(x => x.EffectiveToUtc).MustBeUtc();
}
