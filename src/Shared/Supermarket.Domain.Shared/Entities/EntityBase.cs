namespace Supermarket.Domain.Shared.Entities;

/// <summary>
/// الكلاس الأساسي المشترك لجميع كيانات Central وBranch؛ ينشئ هوية Guid v4 تلقائياً ويطبق المساواة حسب النوع الفعلي والمعرّف غير الفارغ.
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
