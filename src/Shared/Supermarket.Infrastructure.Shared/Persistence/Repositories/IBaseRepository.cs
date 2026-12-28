using Supermarket.Domain.Shared.Entities;
using System.Linq.Expressions;

namespace Supermarket.Infrastructure.Shared.Persistence.Repositories;

/// <summary>
/// Infrastructure-internal data access contract shared by aggregate repositories.
/// IQueryable is intentionally confined to Infrastructure and must never cross into Application or Domain.
/// </summary>
public interface IBaseRepository<TEntity>
    where TEntity : AggregateRoot
{
    IQueryable<TEntity> Query();

    Task<TEntity?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<TEntity?> GetByIdNoTrackingAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    void Add(TEntity entity);

    void Update(TEntity entity);

    void Remove(TEntity entity);

    Task<bool> ExistsAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default);
}
