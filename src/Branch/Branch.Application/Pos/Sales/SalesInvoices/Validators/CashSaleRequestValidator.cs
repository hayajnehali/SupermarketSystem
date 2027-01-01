using Branch.Application.Pos.Sales.SalesInvoices.Requests;
using FluentValidation;

namespace Branch.Application.Pos.Sales.SalesInvoices.Validators;

/// <summary>
/// يفحص معرّف العملية والبنود والمبلغ المستلم.
/// </summary>
public sealed class CashSaleRequestValidator : AbstractValidator<CashSaleRequest>
{
    public CashSaleRequestValidator(IValidator<CashSaleLineRequest> line)
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).NotNull().SetValidator(line);
        RuleFor(x => x.CashReceivedAmount).GreaterThan(0).IsCashAmount();
    }
}
