using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Shifts.CashierShifts.Validators;

/// <summary>
/// يفحص وجود المبلغ المعدود، لأن العدّ لا يُصحَّح بعد إرساله.
/// </summary>
public sealed class CashCountRequestValidator : AbstractValidator<CashCountRequest>
{
    public CashCountRequestValidator() => RuleFor(x => x.CountedCashAmount).GreaterThanOrEqualTo(0).IsCashAmount();
}
