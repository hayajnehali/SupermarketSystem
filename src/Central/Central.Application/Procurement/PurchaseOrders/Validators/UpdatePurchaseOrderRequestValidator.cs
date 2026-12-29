using Central.Application.Procurement.PurchaseOrders.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;

namespace Central.Application.Procurement.PurchaseOrders.Validators;

/// <summary>
/// يفحص مدخلات تعديل المسودة مبكراً؛ تبقى حالة الأمر ومقارنة تاريخ التسليم في Domain.
/// </summary>
public sealed class UpdatePurchaseOrderRequestValidator : AbstractValidator<UpdatePurchaseOrderRequest>
{
    public UpdatePurchaseOrderRequestValidator(IValidator<PurchaseOrderLineRequest> lineValidator)
    {
        RuleFor(x => x.Terms).MaximumLength(1000);
        RuleFor(x => x.Lines).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count > 0).WithMessageKey("PurchaseOrder.LinesRequired", "A purchase order requires at least one line.");
        RuleForEach(x => x.Lines).NotNull().SetValidator(lineValidator);
    }
}
