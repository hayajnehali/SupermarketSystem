using Branch.Application.Inventory.InventoryQuarantines.Requests;
using FluentValidation;

namespace Branch.Application.Inventory.InventoryQuarantines.Validators;

/// <summary>
/// يفحص وجود سبب إعادة الكمية إلى البيع.
/// </summary>
public sealed class QuarantineReleaseRequestValidator : AbstractValidator<QuarantineReleaseRequest>
{
    public QuarantineReleaseRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}
