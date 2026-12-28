# TD-33 — Owner-Approved Base Repository and Query Encapsulation Policy

**Status:** Approved by owner (2026-11-28)  
**Scope:** Central and Branch Infrastructure persistence implementations  
**Supersedes:** Any earlier default prohibition on an Infrastructure-internal generic BaseRepository  
**Does not authorize:** New aggregates, physical schema changes, migrations, or unapproved business behavior

## 1. Decision

The project shall use a generic BaseRepository for shared persistence operations, with focused repositories for each Aggregate Root.

The generic base is an Infrastructure implementation detail. Application Services must depend only on focused aggregate repository interfaces defined in Application. They must never depend on the generic base contract, EF Core, DbContext, IQueryable, or Infrastructure.

## 2. Required structure

Shared by both hosts, once (owner decision, 2026-12-29):

- `Supermarket.Infrastructure.Shared/Persistence/Repositories/IBaseRepository.cs`
- `Supermarket.Infrastructure.Shared/Persistence/Repositories/BaseRepository.cs`

For each persistence boundary (Central and Branch):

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

- Only `BaseRepository<TEntity>` may receive a context as its repository dependency: the `DbContext` that its host registers. `UserStore`, the ASP.NET Core Identity store, is the one approved exception (`AGENTS.md` section 3).
- A specialized repository must receive `IBaseRepository<ItsAggregateRoot>` via constructor injection. It must never inject a DbContext.
- Specialized repositories write aggregate-specific queries using `repository.Query()`, then execute/materialize them inside Infrastructure (for example `AnyAsync`, `FirstOrDefaultAsync`, `ToListAsync`).
- No `IQueryable`, `DbSet`, EF Core entity/query type, or Infrastructure repository contract may cross into Application or Domain.
- Do not pass query expressions from Application into repositories as a substitute for feature-specific repository methods.

## 5. Aggregate and repository boundaries

- Create a specialized repository only for an Aggregate Root.
- Child entities and owned entities are loaded and changed through their aggregate root. In particular, `ProductUnit` has no independent repository; it is managed through `Product`.
- Application repository interfaces expose intention-revealing, use-case-relevant methods and domain results, not generic EF operations.
- Business invariants remain in Domain. Application Services coordinate use cases, call focused repositories, and commit through Unit of Work.

### Read services

- Read-only lists and details use a feature read service: the interface is in the aggregate's `ReadServices` folder in Application, and the implementation is in the feature's `ReadServices` folder in Infrastructure. Product Catalog has one service per aggregate: `IProductReadService`, `IProductCategoryReadService`, `IBrandReadService` and `ICountryReadService`. The controller calls that interface directly, and it returns `Result<T>`; there is no read Application Service in between. Write services do not depend on read services. Checks for a new product belong to `IProductRepository`, which reads the category, brand and country in one query; an omitted brand or country counts as available.
- It composes queries from `IBaseRepository<T>.Query()`, projects directly to response models without tracking, and never saves.
- Aggregate repositories keep loading for mutation and the checks that writes need. They load only the parts that the use case names, in one query (`AGENTS.md` section 4).
- `ToPagedResultAsync` reads the page first and counts only when the page is full or lies beyond the end, because a page that is not full already gives the total.

## 6. Unit of Work and lifetime

- Register each open generic BaseRepository as Scoped.
- Register `DbContext` as the scoped context of the host, so that the shared BaseRepository receives the same instance as the Unit of Work.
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

## 9. Application Service Interface policy

This section defines the complementary contract policy for Application Services. It does not alter the repository, DbContext-isolation, or Unit of Work rules above.

- An Application Service does not require an interface by default. Avoid creating an interface for every service as boilerplate.
- A concrete feature service (for example, `ProductService`) may be injected directly into its API/host consumer through Dependency Injection when there is one implementation and no meaningful architectural boundary requires a separate contract.
- Create a service interface (for example, `IProductService`) only when there is a concrete architectural need for an independent application contract, such as multiple implementations, a genuine consumer boundary, or a test/design seam that cannot be addressed cleanly without it.
- When justified, define the service interface together with its implementation in the owning aggregate's Application `Services` folder. Never place an Application Service interface in Infrastructure.
- Repository interfaces remain required at the Application persistence boundary. Service interfaces and repository interfaces serve different purposes; this policy does not make repository interfaces optional.
- Application Services continue to depend on focused repository interfaces and the matching Unit of Work. They must not depend on DbContext, EF Core, Infrastructure repositories, or IQueryable.
- This policy does not change business logic, feature boundaries, repository contracts, Unit of Work behavior, or the established feature-first organization.

## 10. Relationship to other approved architecture guidance

For Application Service interface decisions, this section is read together with the mandatory project-wide rules in `AGENTS.md`. If an interface is not justified by a concrete architectural need, use the concrete service class; do not add an interface solely to achieve naming symmetry.

## 11. Domain Enum placement

This section defines where Domain Enums belong within the feature-first Domain structure. It does not authorize new domain concepts or change business behavior.

- Keep Enums that represent Domain concepts in the Domain layer. Do not place a Domain Enum in Application or Infrastructure merely because those layers consume it.
- An Enum that belongs exclusively to one Entity or one tightly scoped Domain type may be placed beside that type. Do not create an `Enums` folder solely to hold one closely related Enum.
- Enums shared by multiple types within the same Feature belong in an `Enums` folder at that Feature's level.
- Enums genuinely shared across multiple Domain Features belong in a Domain-level `Enums` folder.
- Always choose the narrowest scope that accurately represents the concept. Do not create a project-wide collection of unrelated Enums, duplicate an Enum across Features, or create empty/speculative folders.
- This rule applies to Domain Enums. API/transport and persistence-specific representations stay with their owning boundary; they must not be moved into Domain unless they represent a genuine Domain concept.
- This is a placement convention only. It does not authorize new domain concepts, business rules, schema changes, migrations, or unrelated file moves.

## 12. Domain identity generation

- All entity and aggregate-root identities use `Guid` values generated as UUID v4 with `Guid.NewGuid()`.
- `EntityBase` generates the identity in its protected parameterless constructor. Normal Domain factories do not accept an ID parameter.
- Child entities inherit the same automatic identity behavior. They are created through their aggregate root and do not receive IDs from Application requests or Frontend payloads.
- Application Services return the generated IDs after successful persistence; clients do not choose or submit IDs when creating Domain entities.
- For persistence records that are not Domain entities (for example, Outbox/Inbox infrastructure rows), the owning Application/Infrastructure factory generates a UUID v4 before persistence, where required for relationships and correlation.
- EF Core mappings must treat these IDs as already generated by the application/domain; do not configure SQL Server sequential GUID generation or database-only `NEWSEQUENTIALID()`.
- This policy accepts the random clustered-GUID index trade-off in favor of consistent, immediately available identities. Changing to sequential generation requires a separate owner-approved decision.