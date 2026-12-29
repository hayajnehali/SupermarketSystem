using Central.Application.Procurement.PurchaseOrders.Requests;
using Supermarket.Application.Shared.Validation;
using Central.Domain.Procurement.PurchaseOrders;
using Central.Domain.Procurement.Suppliers;
using FluentValidation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.PurchaseOrders.Validators;

/// <summary>
/// يفحص بند أمر الشراء مبكراً؛ يبقى وجود المنتج ووحدته وسعر المورد في الخدمة.
/// </summary>
public sealed class PurchaseOrderLineRequestValidator : AbstractValidator<PurchaseOrderLineRequest>
{
    public PurchaseOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ProductUnitId).NotEmpty();
        RuleFor(x => x.OrderedQuantity).GreaterThan(0).LessThanOrEqualTo(PurchaseOrderLine.MaxQuantity)
            .Must(x => decimal.Round(x, 3) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The quantity cannot exceed three decimal places.", 3);
        RuleFor(x => x.UnitPurchasePrice).GreaterThanOrEqualTo(0).LessThanOrEqualTo(SupplierProductPrice.MaxPrice)
            .Must(x => x is null || decimal.Round(x.Value, 3) == x).WithMessageKey(ValidationMessageKeys.TooManyDecimals, "The price cannot exceed three decimal places.", 3);
    }
}
