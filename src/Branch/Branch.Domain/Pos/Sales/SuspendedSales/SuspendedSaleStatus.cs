namespace Branch.Domain.Pos.Sales.SuspendedSales;

/// <summary>
/// يحدد حالة سلة البيع المعلّقة في نقطة البيع.
/// </summary>
public enum SuspendedSaleStatus : byte
{
    /// <summary>السلة محفوظة مؤقتاً ويمكن استكمال تعديلها أو استئنافها.</summary>
    Suspended = 1,

    /// <summary>تم استئناف السلة وتحويلها إلى مسار البيع النشط.</summary>
    Resumed = 2,

    /// <summary>ألغيت السلة المعلّقة ولم تعد قابلة للاستئناف.</summary>
    Cancelled = 3
}
