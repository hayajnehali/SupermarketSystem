namespace Supermarket.Domain.Shared.Entities;

/// <summary>
/// الكلاس الأساسي المشترك لجميع كيانات Central وBranch؛ ينشئ هوية Guid v4 تلقائياً ويحمل حقول التدقيق المشتركة ويطبق المساواة حسب النوع الفعلي والمعرّف غير الفارغ.
/// </summary>
public abstract class EntityBase : IEquatable<EntityBase>
{
    /// <summary>
    /// ينشئ هوية الكيان تلقائياً وفق سياسة UUID v4 المعتمدة للمشروع.
    /// </summary>
    protected EntityBase()
    {
        Id = Guid.NewGuid();
    }

    /// <summary>
    /// الهوية الثابتة للكيان، ولا يمكن تغييرها من خارج الكلاس.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// وقت إنشاء الكيان بتوقيت UTC؛ يحدده الكيان نفسه عند الحاجة، وإلا تملؤه طبقة الحفظ.
    /// </summary>
    public DateTime CreatedAtUtc { get; protected set; }

    /// <summary>
    /// المستخدم الذي أنشأ الكيان؛ يحدده الكيان نفسه عند الحاجة، وإلا تملؤه طبقة الحفظ من المستخدم الحالي.
    /// </summary>
    public Guid? CreatedByUserId { get; protected set; }

    /// <summary>
    /// وقت آخر تعديل بتوقيت UTC، أو فارغ إذا لم يُعدّل الكيان.
    /// </summary>
    public DateTime? UpdatedAtUtc { get; protected set; }

    /// <summary>
    /// المستخدم الذي أجرى آخر تعديل، أو فارغ إذا لم يُعدّل الكيان.
    /// </summary>
    public Guid? UpdatedByUserId { get; protected set; }

    /// <summary>
    /// رقم إصدار الصف الذي تولّده قاعدة البيانات لكشف التعديل المتزامن.
    /// </summary>
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>
    /// يقارن كيانين من النوع الفعلي نفسه عندما تكون هويتهما صالحة وغير فارغة.
    /// </summary>
    public bool Equals(EntityBase? other)
    {
        if (ReferenceEquals(this, other))
            return true;

        if (other is null || GetType() != other.GetType())
            return false;

        return Id != Guid.Empty && other.Id != Guid.Empty && Id == other.Id;
    }

    public override bool Equals(object? obj)
        => obj is EntityBase other && Equals(other);

    // Keep the hash stable while EF Core materializes private-set identifiers.
    public override int GetHashCode() => GetType().GetHashCode();
}
