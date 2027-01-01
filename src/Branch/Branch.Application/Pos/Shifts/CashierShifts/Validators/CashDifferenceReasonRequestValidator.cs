using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Shifts.CashierShifts.Validators;

/// <summary>
/// يفحص وجود سبب الفرق وطوله.
/// </summary>
public sealed class CashDifferenceReasonRequestValidator : AbstractValidator<CashDifferenceReasonRequest>
{
    public CashDifferenceReasonRequestValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
}
