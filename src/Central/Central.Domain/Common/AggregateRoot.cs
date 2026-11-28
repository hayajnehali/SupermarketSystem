namespace Central.Domain.Common;

/// <summary>
/// يمثل الأساس المشترك لجذر التجميعة في Domain، ويحدد حدود الاتساق التي تُدار من خلالها الكيانات التابعة ويُنشأ لها Repository.
/// </summary>
public abstract class AggregateRoot : EntityBase
{
    protected AggregateRoot()
    {
    }
}
