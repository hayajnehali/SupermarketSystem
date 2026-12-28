namespace Central.Domain.Procurement.Enums;

/// <summary>
/// سبب إرجاع بضاعة إلى المورد؛ يستخدمه طلب الإرجاع وشروط الإرجاع المسجلة للمورد.
/// </summary>
public enum SupplierReturnReason : byte { Damaged = 1, Expired = 2, IncorrectItem = 3, ExcessQuantity = 4, QualityIssue = 5, Recall = 6, Other = 7 }
