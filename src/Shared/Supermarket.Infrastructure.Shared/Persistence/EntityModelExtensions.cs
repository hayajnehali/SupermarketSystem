using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Supermarket.Infrastructure.Shared.Persistence;

/// <summary>
/// يطبّق قواعد النموذج المشتركة بين المركز والفرع على كل الكيانات: المعرّف من Domain، ومنع الحذف التلقائي، والتزامن المتفائل.
/// </summary>
public static class EntityModelExtensions
{
    /// <summary>
    /// Applies the configurations of an assembly, but leaves out the entities of features that have no services yet, so that
    /// they get no tables. Their configurations wait in the code for the stage that builds the feature.
    /// </summary>
    public static void ApplyConfigurationsExceptFor(this ModelBuilder modelBuilder, Assembly assembly, IReadOnlyCollection<Type> withoutServices)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(assembly, configuration => !configuration.GetInterfaces().Any(x =>
            x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>) && withoutServices.Contains(x.GenericTypeArguments[0])));
        foreach (var entity in withoutServices)
            modelBuilder.Ignore(entity);
    }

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

            // Historical records are never removed implicitly through a relationship. A configuration may still choose
            // another behavior explicitly, for a child whose approved policy is Hard Delete (TD-55).
            foreach (var foreignKey in entityType.GetForeignKeys()
                         .Where(x => ((IConventionForeignKey)x).GetDeleteBehaviorConfigurationSource() != ConfigurationSource.Explicit))
                foreignKey.DeleteBehavior = DeleteBehavior.NoAction;

            modelBuilder.Entity(entityType.ClrType).Property<byte[]>(rowVersionName).IsRowVersion();
        }
    }
}
