namespace Branch.Api.Security.Permissions;

/// <summary>
/// صلاحيات البيع وورديات الكاشير في الفرع.
/// </summary>
public static partial class BranchPermissions
{
    private static readonly string[] Pos =
    [
        CashierShifts.Work, CashierShifts.View, CashierShifts.CloseForOthers, CashierShifts.MoveCash,
        SalesInvoices.Create, SalesInvoices.View
    ];

    // Work covers the own shift only. CloseForOthers is for a cashier who left without closing.
    public static class CashierShifts
    {
        public const string Work = Prefix + "cashier-shifts.work";
        public const string View = Prefix + "cashier-shifts.view";
        public const string CloseForOthers = Prefix + "cashier-shifts.close-for-others";
        public const string MoveCash = Prefix + "cashier-shifts.move-cash";
    }

    // View shows what every cashier sold, so a cashier does not need it for selling.
    public static class SalesInvoices
    {
        public const string Create = Prefix + "sales-invoices.create";
        public const string View = Prefix + "sales-invoices.view";
    }
}
