using Central.Application.Procurement.PurchaseOrders.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;

namespace Central.Application.Procurement.PurchaseOrders.Validators;

/// <summary>
/// يفحص مدخلات أمر الشراء الجديد مبكراً؛ تبقى حالة المورد والفرع والمنتجات في الخدمة.
/// </summary>
public sealed class CreatePurchaseOrderRequestValidator : AbstractValidator<CreatePurchaseOrderRequest>
{
    public CreatePurchaseOrderRequestValidator(IValidator<PurchaseOrderLineRequest> lineValidator)
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.OrderDate).NotEmpty();
        RuleFor(x => x.ExpectedDeliveryDate).GreaterThanOrEqualTo(x => x.OrderDate)
            .WithMessageKey("PurchaseOrder.DeliveryBeforeOrder", "The expected delivery cannot precede the order date.");
        RuleFor(x => x.Terms).MaximumLength(1000);
        RuleFor(x => x.Lines).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count > 0).WithMessageKey("PurchaseOrder.LinesRequired", "A purchase order requires at least one line.");
        RuleForEach(x => x.Lines).NotNull().SetValidator(lineValidator);
    }
}
