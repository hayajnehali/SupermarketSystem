using Branch.Application.Procurement.PurchaseReceipts.Requests;
using FluentValidation;

namespace Branch.Application.Procurement.PurchaseReceipts.Validators;

/// <summary>
/// يفحص معرّف العملية والأمر ووجود البنود.
/// </summary>
public sealed class PurchaseReceiptRequestValidator : AbstractValidator<PurchaseReceiptRequest>
{
    public PurchaseReceiptRequestValidator(IValidator<PurchaseReceiptLineRequest> line)
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
        RuleFor(x => x.DeliveryNoteNumber).MaximumLength(80);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).NotNull().SetValidator(line);
    }
}
