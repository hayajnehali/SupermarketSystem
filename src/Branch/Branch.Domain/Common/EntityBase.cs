namespace Branch.Domain.Common;

/// <summary>
/// الكلاس الأساسي لكيانات نطاق الفرع؛ ينشئ Guid v4 تلقائياً ويعرّف مساواة الكيان حسب نوعه ومعرّفه الثابت.
/// </summary>
public abstract class EntityBase : IEquatable<EntityBase>
{
    protected EntityBase()
    {
        Id = Guid.NewGuid();
    }

    public Guid Id { get; private set; }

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
