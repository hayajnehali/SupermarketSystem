using Central.Application.Procurement.BranchPurchaseReceipts.Requests;
using FluentValidation;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Validators;

/// <summary>
/// يفحص هوية البند والكمية المعتمدة وطول السبب.
/// </summary>
public sealed class ExcessDecisionLineRequestValidator : AbstractValidator<ExcessDecisionLineRequest>
{
    public ExcessDecisionLineRequestValidator()
    {
        RuleFor(x => x.PurchaseReceiptLineId).NotEmpty();
        RuleFor(x => x.ApprovedQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
