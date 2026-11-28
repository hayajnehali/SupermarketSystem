namespace Central.Domain.Common;

/// <summary>
/// يمثّل جذر Aggregate وحدّ الاتساق في النطاق؛ تُحمّل المستودعات جذور التجميع فقط وتُدار الكيانات التابعة من خلاله.
/// </summary>
public abstract class AggregateRoot : EntityBase
{
    protected AggregateRoot()
    {
    }
}
