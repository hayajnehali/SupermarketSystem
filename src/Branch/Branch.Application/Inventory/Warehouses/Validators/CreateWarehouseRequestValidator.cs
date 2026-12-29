using Branch.Application.Inventory.Warehouses.Requests;
using FluentValidation;
using Supermarket.Application.Shared.Validation;
using Supermarket.BuildingBlocks.Results;

namespace Branch.Application.Inventory.Warehouses.Validators;

/// <summary>
/// يفحص رمز المستودع واسمه وفق حدود Domain.
/// </summary>
public sealed class CreateWarehouseRequestValidator : AbstractValidator<CreateWarehouseRequest>
{
    public CreateWarehouseRequestValidator()
    {
        RuleFor(x => x.Code).Cascade(CascadeMode.Stop).NotEmpty()
            .Must(x => x == x.Trim()).WithMessageKey(ValidationMessageKeys.SurroundingWhitespace, "The code cannot contain leading or trailing whitespace.")
            .MaximumLength(30);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
    }
}
