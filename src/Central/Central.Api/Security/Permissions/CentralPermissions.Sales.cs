namespace Central.Api.Security.Permissions;

/// <summary>
/// صلاحيات متابعة مبيعات الفروع وورديات الكاشير.
/// </summary>
public static partial class CentralPermissions
{
    private static readonly string[] Sales =
    [
        SalesInvoices.View, SalesInvoices.ViewCosts, SalesInvoices.ResolveIssues,
        CashierShifts.View, CashierShifts.ReviewDifferences
    ];

    // Sales are made in the branches. ViewCosts only adds the costs to an invoice; opening it needs View.
    public static class SalesInvoices
    {
        public const string View = Prefix + "sales-invoices.view";
        public const string ViewCosts = Prefix + "sales-invoices.view-costs";
        public const string ResolveIssues = Prefix + "sales-invoices.resolve-issues";
    }

    // ReviewDifferences covers the investigation and the approval.
    public static class CashierShifts
    {
        public const string View = Prefix + "cashier-shifts.view";
        public const string ReviewDifferences = Prefix + "cashier-shifts.review-differences";
    }
}
