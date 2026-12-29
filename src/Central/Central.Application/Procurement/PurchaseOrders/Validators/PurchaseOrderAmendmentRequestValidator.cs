using Central.Application.Procurement.PurchaseOrders.Requests;
using Supermarket.Application.Shared.Validation;
using FluentValidation;

namespace Central.Application.Procurement.PurchaseOrders.Validators;

/// <summary>
/// يفحص بنود تعديل الأمر المعتمد مبكراً؛ تبقى حالة الأمر في Domain.
/// </summary>
public sealed class PurchaseOrderAmendmentRequestValidator : AbstractValidator<PurchaseOrderAmendmentRequest>
{
    public PurchaseOrderAmendmentRequestValidator(IValidator<PurchaseOrderLineRequest> lineValidator)
    {
        RuleFor(x => x.Lines).Cascade(CascadeMode.Stop).NotNull()
            .Must(x => x.Count > 0).WithMessageKey("PurchaseOrder.LinesRequired", "A purchase order requires at least one line.");
        RuleForEach(x => x.Lines).NotNull().SetValidator(lineValidator);
    }
}
