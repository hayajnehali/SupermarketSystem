using Central.Application.Procurement.Suppliers.Requests;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Procurement.Suppliers;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.Suppliers.Validators;

/// <summary>
/// يفحص سعر الشراء وفترته مبكراً؛ يبقى تداخل الفترات في Domain، ووجود المنتج ووحدته في الخدمة.
/// </summary>
public sealed class SupplierProductPriceRequestValidator : AbstractValidator<SupplierProductPriceRequest>
{
    public SupplierProductPriceRequestValidator()
    {
        RuleFor(x => x.ProductUnitId).NotEmpty();
        RuleFor(x => x.UnitPurchasePrice).GreaterThanOrEqualTo(0).LessThanOrEqualTo(SupplierProductPrice.MaxPrice)
            .Must(x => decimal.Round(x, 3) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The price cannot exceed three decimal places.", 3);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc).GreaterThan(x => x.EffectiveFromUtc)
            .WithMessageKey(ValidationMessageKeys.EndBeforeStart, "The end of the period must be after its start.");
    }
}
