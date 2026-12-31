using Central.Application.Procurement.BranchPurchaseReceipts.Requests;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Procurement.BranchPurchaseReceipts.Validators;

/// <summary>
/// يفحص سبب القرار وبنوده وعدم تكرار البند؛ حدود الكمية يفحصها Domain.
/// </summary>
public sealed class ExcessDecisionRequestValidator : AbstractValidator<ExcessDecisionRequest>
{
    public ExcessDecisionRequestValidator(IValidator<ExcessDecisionLineRequest> line)
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).NotNull().SetValidator(line);
        RuleFor(x => x.Lines).Must(x => x.Select(l => l.PurchaseReceiptLineId).Distinct().Count() == x.Count)
            .WithMessageKey(ValidationMessageKeys.InvalidValue, "A line appears twice.")
            .When(x => x.Lines is not null && x.Lines.All(l => l is not null));
    }
}
