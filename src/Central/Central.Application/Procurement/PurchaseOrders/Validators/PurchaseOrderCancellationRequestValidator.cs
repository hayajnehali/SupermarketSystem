using Central.Application.Procurement.PurchaseOrders.Requests;
using FluentValidation;

namespace Central.Application.Procurement.PurchaseOrders.Validators;

/// <summary>
/// يفحص سبب إلغاء أمر الشراء؛ تبقى حالة الأمر في Domain.
/// </summary>
public sealed class PurchaseOrderCancellationRequestValidator : AbstractValidator<PurchaseOrderCancellationRequest>
{
    public PurchaseOrderCancellationRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
