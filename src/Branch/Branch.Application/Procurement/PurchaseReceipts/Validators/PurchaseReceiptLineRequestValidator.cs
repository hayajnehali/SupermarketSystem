using Branch.Application.Inventory;
using Branch.Application.Procurement.PurchaseReceipts.Requests;
using FluentValidation;

namespace Branch.Application.Procurement.PurchaseReceipts.Validators;

/// <summary>
/// يفحص بند الأمر والموقع والكمية؛ عدد المنازل والصلاحية يعتمدان على المنتج فتفحصهما الخدمة.
/// </summary>
public sealed class PurchaseReceiptLineRequestValidator : AbstractValidator<PurchaseReceiptLineRequest>
{
    public PurchaseReceiptLineRequestValidator()
    {
        RuleFor(x => x.PurchaseOrderLineId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(InventoryLimits.MaxQuantity);
        RuleFor(x => x.WarehouseLocationId).NotEmpty();
        RuleFor(x => x.BatchCode).MaximumLength(80);
    }
}
