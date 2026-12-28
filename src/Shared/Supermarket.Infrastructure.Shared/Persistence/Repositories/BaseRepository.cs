using Supermarket.Domain.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace Supermarket.Infrastructure.Shared.Persistence.Repositories;

/// <summary>
/// المستودع العام الداخلي لتنفيذ عمليات EF Core المشتركة على Aggregate Roots؛ هو الوحيد الذي يتعامل مباشرة مع DbContext الخاص بالتطبيق ويجهّز التغييرات دون تنفيذ الحفظ.
/// </summary>
public sealed class BaseRepository<TEntity>(
    DbContext dbContext)
    : IBaseRepository<TEntity>
    where TEntity : AggregateRoot
{
    private DbSet<TEntity> Set => dbContext.Set<TEntity>();

    public IQueryable<TEntity> Query()
        => Set;

    public Task<TEntity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => Query().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<TEntity?> GetByIdNoTrackingAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public void Add(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        Set.Add(entity);
    }

    /// <summary>
    /// Attaches a detached aggregate and marks it modified.
    /// Prefer loading a tracked aggregate and invoking its domain behavior instead.
    /// </summary>
    public void Update(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        Set.Update(entity);
    }

    public void Remove(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        Set.Remove(entity);
    }

    public Task<bool> ExistsAsync(
        System.Linq.Expressions.Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Query().AnyAsync(predicate, cancellationToken);
    }
}
