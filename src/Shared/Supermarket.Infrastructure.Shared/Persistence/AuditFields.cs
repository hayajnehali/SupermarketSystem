using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Supermarket.BuildingBlocks.Identity;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يملأ حقول التدقيق قبل الحفظ بالقاعدة نفسها في المركز والفرع؛ يمرّر كل DbContext حقول كيانه الأساسي لأن هذا المشروع لا يعتمد على Domain.
/// </summary>
public sealed record AuditFields<TEntityBase>(
    Expression<Func<TEntityBase, DateTime>> CreatedAtUtc,
    Expression<Func<TEntityBase, Guid?>> CreatedByUserId,
    Expression<Func<TEntityBase, DateTime?>> UpdatedAtUtc,
    Expression<Func<TEntityBase, Guid?>> UpdatedByUserId)
    where TEntityBase : class
{
    public void Apply(ChangeTracker changeTracker, ICurrentActor actor, DateTime now)
    {
        foreach (var entry in changeTracker.Entries<TEntityBase>())
        {
            // Values already set by Domain behavior take precedence over the save-time defaults.
            if (entry.State == EntityState.Added)
            {
                var createdAt = entry.Property(CreatedAtUtc);
                if (createdAt.CurrentValue == default)
                    createdAt.CurrentValue = now;
                entry.Property(CreatedByUserId).CurrentValue ??= actor.RequireUserId();
            }
            else if (entry.State == EntityState.Modified)
            {
                var updatedAt = entry.Property(UpdatedAtUtc);
                if (updatedAt.CurrentValue == updatedAt.OriginalValue)
                    updatedAt.CurrentValue = now;
                var updatedBy = entry.Property(UpdatedByUserId);
                if (updatedBy.CurrentValue == updatedBy.OriginalValue)
                    updatedBy.CurrentValue = actor.RequireUserId();
            }
        }
    }
}

/// <summary>
/// يفرض وجود مستخدم موثّق لكل عملية حفظ مدققة.
/// </summary>
public static class CurrentActorExtensions
{
    public static Guid RequireUserId(this ICurrentActor actor)
        => actor is { IsAuthenticated: true, UserId: { } userId } && userId != Guid.Empty
            ? userId
            : throw new InvalidOperationException(
                "An authenticated actor with a valid UserId is required for audited writes. " +
                "System-initiated writes must use an explicitly configured service actor.");
}
