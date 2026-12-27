using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يطبّق قواعد النموذج المشتركة بين المركز والفرع على كل الكيانات: المعرّف من Domain، ومنع الحذف التلقائي، والتزامن المتفائل.
/// </summary>
public static class EntityModelExtensions
{
    public static void ApplyEntityConventions<TEntityBase>(
        this ModelBuilder modelBuilder, Expression<Func<TEntityBase, byte[]>> rowVersion)
        where TEntityBase : class
    {
        var rowVersionName = ((MemberExpression)rowVersion.Body).Member.Name;
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(x => typeof(TEntityBase).IsAssignableFrom(x.ClrType))
                     .ToList())
        {
            // Domain creates every identity, so EF Core must treat new children of tracked aggregates as inserts.
            foreach (var keyProperty in entityType.FindPrimaryKey()!.Properties)
                keyProperty.ValueGenerated = ValueGenerated.Never;

            // Historical records are never removed implicitly through a relationship.
            foreach (var foreignKey in entityType.GetForeignKeys())
                foreignKey.DeleteBehavior = DeleteBehavior.NoAction;

            modelBuilder.Entity(entityType.ClrType).Property<byte[]>(rowVersionName).IsRowVersion();
        }
    }
}
