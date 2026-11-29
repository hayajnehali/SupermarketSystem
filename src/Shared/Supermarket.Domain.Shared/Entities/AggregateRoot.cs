namespace Supermarket.Domain.Shared.Entities;

/// <summary>
/// الأساس المشترك لجذور التجميع في Central وBranch؛ يميز Aggregate Root عن الكيانات التابعة دون فرض أي قواعد أعمال خاصة بمضيف معين.
/// </summary>
public abstract class AggregateRoot : EntityBase
{
    /// <summary>
    /// ينشئ جذر التجميع بهوية UUID v4 من EntityBase.
    /// </summary>
    protected AggregateRoot()
    {
    }
}
