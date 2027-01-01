using Central.Application.Sales.BranchSalesInvoices.Requests;
using FluentValidation;

namespace Central.Application.Sales.BranchSalesInvoices.Validators;

/// <summary>
/// يفحص وجود الملاحظة وطولها.
/// </summary>
public sealed class InvoiceIssueResolutionRequestValidator : AbstractValidator<InvoiceIssueResolutionRequest>
{
    public InvoiceIssueResolutionRequestValidator() => RuleFor(x => x.Note).NotEmpty().MaximumLength(1000);
}
