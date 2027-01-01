using Central.Application.Sales.BranchCashierShifts.Requests;
using FluentValidation;

namespace Central.Application.Sales.BranchCashierShifts.Validators;

/// <summary>
/// يفحص طول الملاحظة؛ وجوبها يعتمد على حالة المراجعة فيفحصه Domain.
/// </summary>
public sealed class CashReviewNoteRequestValidator : AbstractValidator<CashReviewNoteRequest>
{
    public CashReviewNoteRequestValidator() => RuleFor(x => x.Note).MaximumLength(1000);
}
