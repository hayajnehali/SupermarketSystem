using Branch.Application.Inventory.LocationTransfers.Requests;
using FluentValidation;

namespace Branch.Application.Inventory.LocationTransfers.Validators;

/// <summary>
/// يفحص وجود المعرّفات واختلاف الموقعين وحدود الكمية.
/// </summary>
public sealed class LocationTransferRequestValidator : AbstractValidator<LocationTransferRequest>
{
    public LocationTransferRequestValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.InventoryBatchId).NotEmpty();
        RuleFor(x => x.SourceLocationId).NotEmpty();
        RuleFor(x => x.DestinationLocationId).NotEmpty().NotEqual(x => x.SourceLocationId);
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(InventoryLimits.MaxQuantity);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
