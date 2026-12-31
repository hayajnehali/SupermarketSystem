using Central.Application.Pricing.PriceVersions.Requests;
using Central.Domain.Pricing.PriceVersions;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Pricing.PriceVersions.Validators;

/// <summary>
/// يفحص فترة قائمة الأسعار وعدد أسعارها مبكراً؛ يبقى تكرار الوحدة وحالة القائمة في Domain.
/// </summary>
public sealed class PriceVersionRequestValidator : AbstractValidator<PriceVersionRequest>
{
    public PriceVersionRequestValidator(IValidator<ProductPriceRequest> priceValidator)
    {
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc).GreaterThan(x => x.EffectiveFromUtc)
            .WithMessageKey(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.");
        RuleFor(x => x.Prices).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count > 0).WithMessageKey("PriceVersion.PricesRequired", "A price list requires at least one price.")
            .Must(x => x.Count <= PriceVersion.MaxPrices).WithMessageKey(
                "PriceVersion.TooManyPrices", $"A price list cannot have more than {PriceVersion.MaxPrices} prices.", PriceVersion.MaxPrices);
        RuleForEach(x => x.Prices).NotNull().SetValidator(priceValidator).When(x => x.Prices?.Count <= PriceVersion.MaxPrices);
    }
}
