using Supermarket.BuildingBlocks.Results;

namespace Central.Application.Sales.BranchSalesInvoices.Errors;

/// <summary>
/// أخطاء فواتير الفروع في المركز.
/// </summary>
public static class BranchSalesInvoiceErrors
{
    public const string RuleViolation = "SalesInvoice.RuleViolation";

    public static Error NotFound(Guid salesInvoiceId) => Error.NotFound(
        "SalesInvoice.NotFound", $"Sales invoice '{salesInvoiceId}' does not exist.");
}
