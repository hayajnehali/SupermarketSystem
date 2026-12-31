using Central.Application.Pricing.PriceVersions.Requests;
using Central.Domain.Pricing.PriceVersions;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Pricing.PriceVersions.Validators;

/// <summary>
/// يفحص سعر الوحدة مبكراً؛ يبقى وجود المنتج ووحدته في الخدمة.
/// </summary>
public sealed class ProductPriceRequestValidator : AbstractValidator<ProductPriceRequest>
{
    public ProductPriceRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ProductUnitId).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0).LessThanOrEqualTo(ProductPrice.MaxPrice)
            .Must(x => decimal.Round(x, 3) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The price cannot exceed three decimal places.", 3);
    }
}
