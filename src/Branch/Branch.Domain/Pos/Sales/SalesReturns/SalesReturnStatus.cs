namespace Branch.Domain.Pos.Sales.SalesReturns;

/// <summary>
/// يحدد دورة حياة سجل مرتجع نقطة البيع وفق القيم الرقمية المعتمدة في المخطط الفيزيائي.
/// </summary>
public enum SalesReturnStatus : byte
{
    /// <summary>تم تسجيل المرتجع ولم يُرسل بعد للفحص.</summary>
    Requested = 1,

    /// <summary>أُرسل المرتجع للفحص وتنتظر بنوده تسجيل نتائج الفحص.</summary>
    PendingInspection = 2,

    /// <summary>اكتمل فحص البنود وتنتظر تحديد التصرف المخزني.</summary>
    Inspected = 3,

    /// <summary>تنتظر البنود تنفيذ التصرف المخزني المعتمد.</summary>
    DispositionPending = 4,

    /// <summary>اكتملت معالجة المرتجع وفق مسار الفحص والتصرف.</summary>
    Completed = 5,

    /// <summary>رُفض المرتجع.</summary>
    Rejected = 6
}
