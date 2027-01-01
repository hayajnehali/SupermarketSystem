using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Shifts.CashierShifts.Validators;

/// <summary>
/// يفحص معرّف العملية والاتجاه والمبلغ والسبب.
/// </summary>
public sealed class CashMovementRequestValidator : AbstractValidator<CashMovementRequest>
{
    public CashMovementRequestValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Amount).GreaterThan(0).IsCashAmount();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
