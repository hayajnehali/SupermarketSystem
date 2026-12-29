using Branch.Application.Inventory.Warehouses.Requests;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Warehouses.Validators;

/// <summary>
/// يفحص رمز الموقع واسمه ونوعه وفق حدود Domain.
/// </summary>
public sealed class WarehouseLocationRequestValidator : AbstractValidator<WarehouseLocationRequest>
{
    public WarehouseLocationRequestValidator()
    {
        RuleFor(x => x.Code).Cascade(CascadeMode.Stop).NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "The code cannot contain leading or trailing whitespace.")
            .MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ParentLocationId).NotEqual(Guid.Empty);
    }
}
