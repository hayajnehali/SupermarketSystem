namespace Central.Domain.Sales.BranchSalesInvoices;

/// <summary>
/// مشاكل وجدها المركز في فاتورة فرع؛ تُحفظ الفاتورة رغمها لأن الزبون دفع فعلاً، وينظر فيها موظف.
/// </summary>
[Flags]
public enum SalesInvoiceIssues : byte
{
    None = 0,
    /// <summary>Central does not know a product or its unit.</summary>
    UnknownProduct = 1,
    /// <summary>Another invoice of the branch has the same number.</summary>
    DuplicateNumber = 2,
    /// <summary>The lines, the total and the payments do not fit together.</summary>
    AmountsDoNotMatch = 4
}
