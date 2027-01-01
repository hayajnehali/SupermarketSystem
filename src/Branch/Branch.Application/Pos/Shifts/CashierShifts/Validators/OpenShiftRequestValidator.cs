using Branch.Application.Pos.Shifts.CashierShifts.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Shifts.CashierShifts.Validators;

/// <summary>
/// يفحص معرّف العملية ووجود رصيد الافتتاح.
/// </summary>
public sealed class OpenShiftRequestValidator : AbstractValidator<OpenShiftRequest>
{
    public OpenShiftRequestValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.OpeningCashAmount).GreaterThanOrEqualTo(0).IsCashAmount();
    }
}
