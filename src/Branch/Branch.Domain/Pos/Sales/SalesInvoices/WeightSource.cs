namespace Branch.Domain.Pos.Sales.SalesInvoices;

/// <summary>
/// مصدر وزن بند يباع بالوزن: قراءة الميزان، أو إدخال يدوي عند تعطّله فقط (POS-20).
/// </summary>
public enum WeightSource : byte { Scale = 1, Manual = 2 }
