namespace Branch.Domain.Common;

/// <summary>
/// يمثّل جذر Aggregate في نطاق الفرع وحدّ الاتساق الذي تُدار الكيانات التابعة من خلاله.
/// </summary>
public abstract class AggregateRoot : EntityBase
{
    protected AggregateRoot()
    {
    }
}
