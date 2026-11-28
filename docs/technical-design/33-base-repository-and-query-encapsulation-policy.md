# TD-33 — Owner-Approved Base Repository and Query Encapsulation Policy

**Status:** Approved by owner (2026-11-28)  
**Scope:** Central and Branch Infrastructure persistence implementations  
**Supersedes:** Any earlier default prohibition on an Infrastructure-internal generic BaseRepository  
**Does not authorize:** New aggregates, physical schema changes, migrations, or unapproved business behavior

## 1. Decision

The project shall use a generic BaseRepository for shared persistence operations, with focused repositories for each Aggregate Root.

The generic base is an Infrastructure implementation detail. Application Services must depend only on focused aggregate repository interfaces defined in Application. They must never depend on the generic base contract, EF Core, DbContext, IQueryable, or Infrastructure.

## 2. Required structure

For each persistence boundary (Central and Branch):

- `Infrastructure/Persistence/Repositories/IBaseRepository<TEntity>.cs`
- `Infrastructure/Persistence/Repositories/BaseRepository<TEntity>.cs`
- Feature/module-specific repository implementations under the owning module's `Repositories` folder.
- Focused repository interfaces under the matching Application module.

The names/folder placement may follow the established project layout, but the dependency and visibility rules in this document are mandatory.

## 3. Base repository contract

`IBaseRepository<TEntity>` and `BaseRepository<TEntity>` are internal-to-Infrastructure architectural contracts (they may be public C# types for DI/assembly use, but must not be referenced by Application or Domain).

The generic parameter must be constrained to `AggregateRoot`, never merely `class` or `EntityBase`.

The common operations are:

- `IQueryable<TEntity> Query()` — compose EF Core queries only inside Infrastructure.
- `GetByIdAsync(Guid id, CancellationToken)`.
- `GetByIdNoTrackingAsync(Guid id, CancellationToken)`.
- `Add(TEntity entity)`.
- `Update(TEntity entity)`.
- `Remove(TEntity entity)`.
- `ExistsAsync(Expression<Func<TEntity, bool>>, CancellationToken)`.

All asynchronous database operations must accept and pass through a CancellationToken. Add/update/remove stage changes only. There is no SaveChanges method on IBaseRepository.

The base repository must not become a home for business rules, feature-specific queries, cross-aggregate orchestration, or transaction decisions.

## 4. DbContext isolation

- Only the matching `BaseRepository<TEntity>` implementation may receive the matching `CentralDbContext` or `BranchDbContext` as its repository dependency.
- A specialized repository must receive `IBaseRepository<ItsAggregateRoot>` via constructor injection. It must never inject a DbContext.
- Specialized repositories write aggregate-specific queries using `repository.Query()`, then execute/materialize them inside Infrastructure (for example `AnyAsync`, `FirstOrDefaultAsync`, `ToListAsync`).
- No `IQueryable`, `DbSet`, EF Core entity/query type, or Infrastructure repository contract may cross into Application or Domain.
- Do not pass query expressions from Application into repositories as a substitute for feature-specific repository methods.

## 5. Aggregate and repository boundaries

- Create a specialized repository only for an Aggregate Root.
- Child entities and owned entities are loaded and changed through their aggregate root. In particular, `ProductUnit` has no independent repository; it is managed through `Product`.
- Application repository interfaces expose intention-revealing, use-case-relevant methods and domain results, not generic EF operations.
- Business invariants remain in Domain. Application Services coordinate use cases, call focused repositories, and commit through Unit of Work.

## 6. Unit of Work and lifetime

- Register each open generic BaseRepository as Scoped.
- Register specialized repositories as Scoped.
- Register the matching Unit of Work as Scoped.
- All repository/base repository instances and Unit of Work resolved within one request/use case must use the exact same scoped DbContext instance.
- Unit of Work is the only commit boundary. Application Services call SaveChangesAsync once after staging all changes for the use case, unless an explicitly approved workflow requires a different transaction boundary.
- No repository begins/commits a transaction or calls SaveChanges.

## 7. Update semantics

`Update` exists as a shared persistence operation for explicitly detached aggregate instances. Prefer retrieving a tracked aggregate through the repository, invoking its domain behavior, and allowing EF Core change tracking to persist the changes. Do not use broad graph updates when they could overwrite child state or concurrency tokens.

## 8. Enforcement

Every PR must preserve this policy. Architecture tests must verify:

1. Application and Domain contain no IQueryable, DbSet, EF Core, or Infrastructure references.
2. Specialized repositories do not depend directly on DbContext.
3. BaseRepository is constrained to AggregateRoot.
4. No repository or BaseRepository calls SaveChanges.
5. Child entities such as ProductUnit do not receive standalone repositories.
6. BaseRepository, specialized repositories, and Unit of Work use the same scoped context registration.

Any proposed exception requires explicit owner approval and an update to this document before implementation.
