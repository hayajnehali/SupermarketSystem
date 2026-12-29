using Branch.Application.Inventory.OpeningStock.Requests;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.OpeningStock.Validators;

/// <summary>
/// يفحص موقع البند وكميته وتكلفته؛ عدد منازل الكمية يعتمد على وحدة المنتج فتفحصه الخدمة.
/// </summary>
public sealed class OpeningStockLineRequestValidator : AbstractValidator<OpeningStockLineRequest>
{
    public OpeningStockLineRequestValidator()
    {
        RuleFor(x => x.WarehouseLocationId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(InventoryLimits.MaxQuantity);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0).LessThanOrEqualTo(InventoryLimits.MaxUnitCost)
            .Must(x => decimal.Round(x, InventoryLimits.UnitCostDecimals) == x)
            .WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The cost has too many decimals.", InventoryLimits.UnitCostDecimals);
        RuleFor(x => x.BatchCode).MaximumLength(80);
    }
}
