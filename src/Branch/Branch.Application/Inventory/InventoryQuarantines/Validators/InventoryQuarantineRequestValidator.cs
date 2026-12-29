using Branch.Application.Inventory.InventoryQuarantines.Requests;
using Branch.Domain.Inventory.InventoryQuarantines;
using FluentValidation;

namespace Branch.Application.Inventory.InventoryQuarantines.Validators;

/// <summary>
/// يفحص المعرّفات والكمية والسبب؛ السبب «آخر» يحتاج وصفاً كما في Domain.
/// </summary>
public sealed class InventoryQuarantineRequestValidator : AbstractValidator<InventoryQuarantineRequest>
{
    public InventoryQuarantineRequestValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.InventoryBatchId).NotEmpty();
        RuleFor(x => x.WarehouseLocationId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(InventoryLimits.MaxQuantity);
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().When(x => x.Reason == InventoryQuarantineReason.Other);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
