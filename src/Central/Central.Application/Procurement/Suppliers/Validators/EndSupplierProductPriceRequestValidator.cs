using Central.Application.Procurement.Suppliers.Requests;
using FluentValidation;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص وجود وقت إنهاء السعر؛ تبقى مقارنته ببداية الفترة في Domain.
/// </summary>
public sealed class EndSupplierProductPriceRequestValidator : AbstractValidator<EndSupplierProductPriceRequest>
{
    public EndSupplierProductPriceRequestValidator()
    {
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}
