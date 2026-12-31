# AI Coding and Architecture Governance

This file is mandatory project guidance for AI coding agents and human contributors.
Read it before inspecting, planning, generating, or modifying code. If another instruction conflicts with this file, stop and ask the repository owner instead of silently choosing.

## 1. Source of truth and change control
- Treat approved decisions and technical-design documents under `docs/` as authoritative.
- Do not invent, silently reinterpret, or reverse an approved business or architecture decision.
- Before changing an existing design, identify the exact conflicting approved decision and explain why a change is necessary.
- Do not broaden scope, add infrastructure, packages, abstractions, or patterns merely because they are familiar.
- Do not create or apply database migrations until the relevant Domain model and EF Core model are verified, migration SQL is reviewed, database integration tests pass, and the owner approves application.
- Do not merge pull requests. The repository owner alone authorizes merges.

## 2. Required architecture
- Preserve the Modular Monolith and the established Central/Branch separation.
- Preserve Clean Architecture dependency direction:
  - Domain has no dependency on Application, Infrastructure, API, EF Core, or external frameworks.
  - Application depends on Domain and defines persistence/application abstractions.
  - Infrastructure implements Application abstractions and depends inward on Domain/Application.
  - API and Worker are composition/host layers; they must not contain domain business rules.
- Use the conventional Application Service Layer already selected by the owner.
- Do not introduce CQRS, MediatR, command/query handlers, message buses, or a parallel application pattern unless the owner explicitly approves it.
- Keep all primary keys as `Guid`.
- Generate entity identities automatically in the Domain `EntityBase` using `Guid.NewGuid()` (UUID v4); callers and Frontend requests must not supply IDs for new Domain entities or child entities.
- For persistence records that do not have a Domain entity factory, generate UUID v4 values with `Guid.NewGuid()` at the owning application boundary before staging related records/messages. Never use EF Core SQL Server sequential GUID generation or database-only `NEWSEQUENTIALID()` as the project identity policy.
- IDs must be available before persistence so relationships, Outbox/Inbox records and cross-site correlations can be created consistently. Accept the random-GUID clustered-index fragmentation trade-off; do not silently reintroduce sequential generation.

## 3. DDD rules
- Model aggregate roots explicitly by inheriting from `AggregateRoot`; ordinary entities inherit from `EntityBase`.
- A repository is defined for an Aggregate Root, not automatically for every entity or table.
- Child entities and value objects are accessed and changed through their owning aggregate root.
- Do not expose mutable collections from aggregates. Expose read-only views and provide behavior methods that enforce invariants.
- Put business invariants and state transitions in the Domain model, not in controllers, repositories, EF configurations, or application services.
- Application services coordinate use cases, authorization/context, repository calls, and transaction boundaries; they must not become an alternate home for domain rules.
- The owner-approved persistence pattern is mandatory: a generic BaseRepository is used internally by Infrastructure implementations, while Application exposes focused aggregate repository contracts.
- The generic BaseRepository is constrained to AggregateRoot and is registered Scoped. It exists once, with `IBaseRepository`, in `Supermarket.Infrastructure.Shared/Persistence/Repositories`, and receives the `DbContext` that its host registers; do not copy it into a host. It is the only repository implementation allowed to receive the relevant DbContext. The single approved exception is `UserStore` in `Central.Infrastructure/Identity`: the ASP.NET Core Identity store base class requires `CentralDbContext`. It is not an aggregate repository, it only stages changes (`AutoSaveChanges = false`), and the Unit of Work still commits. Do not extend this exception to other types.
- Specialized aggregate repositories receive IBaseRepository<AggregateRootType> through constructor injection. They contain aggregate-specific EF queries via Query() and delegate common persistence operations to the base repository. They must never receive CentralDbContext or BranchDbContext directly.
- Keep IBaseRepository and its IQueryable-returning Query() method inside Infrastructure. Never reference, return, or expose IQueryable/DbSet/EF Core query types from Application or Domain.
- BaseRepository provides common GetByIdAsync, GetByIdNoTrackingAsync, Query, Add, Update, Remove and ExistsAsync operations. Add/remove/update stage changes only; they never save.
- Keep one scoped DbContext instance shared by all BaseRepository instances, specialized repositories and the matching Unit of Work in one use case.
- Unit of Work remains the only commit boundary. Do not add SaveChanges to IBaseRepository or specialized repositories.
- Create specialized repositories only for Aggregate Roots. Child entities such as ProductUnit remain accessible through Product and have no standalone repository.
- Entity equality must use the same concrete entity type and a valid, non-empty identity. Do not use mutable business fields for entity equality.
- Value Objects must be immutable and compare by value. Do not model a value object as an entity merely for EF convenience.
- `Supermarket.BuildingBlocks` is technical-only; never place business concepts or Domain Value Objects there.
- `Supermarket.Domain.Shared` is the only shared Domain kernel. It may contain genuinely common Domain primitives whose meaning, invariants, and behavior are identical in Central and Branch: immutable identity-free Value Objects and foundational `EntityBase` / `AggregateRoot` abstractions. The existing `EntityBase` and `AggregateRoot` here are canonical and must be reused by both Central.Domain and Branch.Domain; do not copy them into host projects. It must have no project/package dependencies and must never reference Central, Branch, EF Core or persistence. Only Central.Domain, Branch.Domain, `Supermarket.Infrastructure.Shared` and `Supermarket.Application.Shared` may reference it. The shared Infrastructure project needs `EntityBase` and `AggregateRoot` for generic persistence code such as `BaseRepository`, and must not add business rules (owner decision, 2026-12-29). The single approved exception is the order of effective prices in `PublishedPriceQueries`: `PublishedPrice` in `Supermarket.Domain.Shared` states the rule, and the query applies it once for both hosts (owner decision, 2026-12-31, TD-64). Do not extend this exception to other rules. The shared Application project needs the Domain exceptions and Value Objects to turn Domain rejections into results and to validate input.
- When Central and Branch need the same implementation, share it once in a project appropriate to its architectural layer; do not duplicate equivalent behavior or place types in a shared project with incompatible dependencies. Keep Domain primitives in `Supermarket.Domain.Shared`. Keep framework-neutral technical contracts in `Supermarket.BuildingBlocks`. Put shared Application helpers, such as `RequestValidator` and `ApplicationResults`, in `Supermarket.Application.Shared`, referenced only by Central.Application and Branch.Application; it holds no business rules, use cases, repositories or host policies (owner decision, 2026-12-29). Put shared ASP.NET/Infrastructure adapters in a shared Infrastructure project referenced by Central.Infrastructure and Branch.Infrastructure, never in `Supermarket.Domain.Shared` or `Supermarket.BuildingBlocks` while Domain projects depend on those projects.
- Technical components genuinely shared by Central and Branch, including generic EF Core extensions, persistence helpers, and reusable infrastructure utilities, must live in the existing appropriate shared Infrastructure project. Central.Infrastructure and Branch.Infrastructure must not maintain duplicate implementations of the same generic technical responsibility. Share only components with identical technical behavior and responsibilities; keep module-specific persistence and business requirements in the owning Infrastructure project. Before adding a generic implementation, inspect and reuse existing shared components where appropriate. Do not create a project, abstraction, dependency, or shared component without a concrete need, and never move Domain business logic into shared Infrastructure.
- Before creating a Domain class in Central or Branch, search `Supermarket.Domain.Shared` and the opposite Domain for an existing equivalent. If the concept and all its rules/behavior are identical in both hosts, implement it once in `Supermarket.Domain.Shared`; otherwise keep it in its owning Domain. Never share concrete business Entities/Aggregates, repositories, business workflows, host policies, or types with differing semantics. Sharing base identity abstractions does not make host-owned business Aggregates shared.
- Cross-aggregate references use identity; do not navigate and mutate another aggregate's internals as if it were one aggregate.

## 4. Repository and Unit of Work
- Repository interfaces belong in Application (or the already approved abstraction location); EF Core implementations belong in Infrastructure.
- Repositories load/add/update/remove aggregate roots and do not call `SaveChanges` themselves.
- Repositories must not own transaction commit decisions.
- Unit of Work is the single persistence commit boundary for one application use case.
- Application services call `SaveChangesAsync` once after all required changes are staged, unless an explicitly approved multi-transaction workflow requires otherwise.
- Use the same scoped DbContext instance for repositories and Unit of Work within a request/use case.
- Do not wrap EF Core in unnecessary abstractions or expose `IQueryable` outside Infrastructure.
- Use asynchronous EF operations for database I/O and pass the CancellationToken through.
- Database unique constraints/indexes remain the final protection against concurrent duplicate writes; pre-checks alone are not sufficient.

### Standardized search filters and pagination

- Every paginated search operation in Central and Branch accepts one dedicated entity/feature Filter object. Do not accept individual search criteria or separate pagination arguments in search method signatures.
- Every search Filter inherits from `BaseFilter`. `BaseFilter` contains shared pagination infrastructure only (`PageNumber`, `PageSize`); derived Filters do not redeclare those properties and contain only criteria relevant to their search.
- Define Filters only for actual search operations. Use feature-first Application `Requests` folders for entity-specific Filters (for example, `BrandFilter`, `ProductFilter`, `CategoryFilter`, `SupplierFilter`). Do not modify Domain entities to support search.
- Search methods follow `Task<PagedResult<TEntity>> SearchAsync(TEntityFilter filter, CancellationToken cancellationToken)` at the owning repository/service boundary, using the appropriate result type for that boundary. Pass the Filter object through the API and service layers without unpacking it into parallel parameters.
- Infrastructure composes EF Core queries from the Filter, uses `AsNoTracking()` for read-only search, applies deterministic ordering before pagination, and reuses one shared pagination implementation. Do not expose `IQueryable`, `DbSet`, or EF types from Application or Domain.
- Keep shared pagination infrastructure in one dependency-safe shared technical/application project used by both hosts. Do not duplicate `BaseFilter` or pagination logic, and do not place search Filters in Domain.
- Preserve existing search behavior when refactoring. Document a genuine exception; do not leave mixed individual-parameter and Filter-object search patterns.

### Read/write responsibilities and query efficiency

- Keep the conventional Application Service Layer. This policy does not introduce CQRS, MediatR, command/query handlers, or a parallel application architecture.
- Use aggregate repositories for aggregate loading and write-side operations: load the Aggregate Root needed for domain behavior, stage add/update/remove operations, and leave persistence commits to the matching Unit of Work.
- Put read-only query composition in focused feature read services, with the contract in Application and the only implementation in Infrastructure, when it does not need aggregate mutation. Read services may return application response/read models and must use EF Core projections and `AsNoTracking()` where appropriate. Do not expose EF Core types or `IQueryable` from Application.
- Do not make repositories responsible for presentation DTO mapping or unrelated read screens. Do not split a repository operation merely to create an abstraction without a concrete read/write boundary or query-efficiency benefit.
- Avoid loading complete aggregates for read-only list/detail responses when a projection can return the required response data. Load tracked aggregates when a use case needs domain behavior and mutation; preserve aggregate invariants and child access through the root.
- Reduce avoidable database round trips by composing independent validation/read conditions into a suitable EF Core query or projection when this preserves existing business rules and error outcomes. Do not combine operations when doing so obscures domain behavior, changes validation semantics, or weakens integrity.
- Load only the parts of an aggregate that the use case needs, in one query (owner decision, 2026-12-28). When a root has several child collections, its repository `GetByIdAsync` takes a parts argument, such as `ProductParts` or `EmployeeParts`, and the caller names every part that the Domain rule reads or changes. A part that is not loaded looks empty to Domain, so check the rule before choosing the parts.
- Compose the existence and uniqueness checks of a new record into one query, as `CheckNewProductAsync`, `CheckNewEmployeeAsync` and `CheckNewIdentifierAsync` do. Keep the order and the outcome of the errors.
- Do not add database calls inside loops. Identify and avoid N+1 query patterns; use suitable projections, eager loading, or set-based EF Core operations within the approved architecture.
- Read-only EF queries use `AsNoTracking()` unless tracking is required by the use case. Apply deterministic ordering before pagination and use the shared pagination implementation.
- Count-plus-page queries may require separate database operations to provide an accurate total count. Do not claim a round-trip reduction without evidence from the implemented query/provider behavior.
- Keep database writes coordinated through the existing Unit of Work. Repositories and read services must not call `SaveChanges`; the application use case commits staged writes once at its approved boundary.
- Preserve business behavior, authorization, transaction boundaries, and database integrity while optimizing. Do not add packages, CQRS, speculative abstractions, or unrelated refactoring for query efficiency.
- When auditing or changing query performance, report measurable query/round-trip changes and distinguish EF model/query validation from actual database behavior. Do not claim runtime performance improvements without running and observing the relevant database-backed checks.

### Read service responsibilities
- Keep Product, ProductCategory, Brand, and Country read operations in focused feature read services. Use `IProductReadService`, `IProductCategoryReadService`, `IBrandReadService`, and `ICountryReadService` in the owning Application feature's `ReadServices` folder, with matching implementations in Infrastructure.
- Product search, product detail, and active-barcode lookup belong to ProductReadService. New-product checks are part of the create use case and belong to `IProductRepository.CheckNewProductAsync`, which keeps them in one query. Category, Brand, and Country services own their respective search and detail operations. Each service depends only on the dependencies its responsibilities require.
- Keep read and write use cases separate in every module, without exceptions. Writes belong to the Application Service (`ProductService`); reads belong to the read contract (`IProductReadService`), which has one implementation, in Infrastructure. The Controller injects both: read Actions call the `I...ReadService` directly and write Actions call the write service. Do not add a read Application Service between them (owner decision, 2026-12-28). A write service must not expose Get/Search methods or depend on any read service; checks needed by a write use case belong to the aggregate repository. This is a responsibility split, not CQRS.
- The `I...ReadService` contract returns `Result<T>`, including `Result<PagedResult<T>>` for searches. Its implementation maps a missing item to the owning Aggregate's NotFound error, so the `...Errors` classes that it uses are public. Domain rules that a read must respect stay in Domain: `EmployeeSessionReadService` calls `EmployeeSession.EnsureValidAt` and does not repeat its rules.
- Keep EF Core queries, projections, `AsNoTracking`, justified `AsSplitQuery`, and pagination inside Infrastructure. Do not expose DbContext or IQueryable to Application. Do not introduce generic abstractions, shared projects, CQRS, or MediatR for this separation.
- When separating services, preserve filters, response DTOs, cancellation, sorting, nested collection ordering, pagination, and database operation semantics. Review UTC projection translation and DateTimeKind, optional BrandId/CountryId handling, and SKU uniqueness semantics. Do not treat null optional IDs as invalid.
- Update DI and all consumers before removing an old combined read service. Verify registration and resolution, build and run available authorized tests. Preserve Domain, schema, EF configurations, and migrations. For broad changes present the inspection and plan before implementation as required by the approved workflow.

## 5. Persistence and data integrity
- EF Core mappings/configurations and DbContext implementations belong in Infrastructure.
- Do not add EF Core attributes or references to Domain entities unless an approved decision explicitly requires them.
- Keep database constraints aligned with approved business rules, including uniqueness and collation/case-sensitivity rules.
- Never silently normalize user-entered identifiers/codes when an approved decision requires preserving the original input.
- Every `DateTime` property is read as UTC through `UtcDateTimeConverter` in shared Infrastructure, registered once in `ConfigureConventions` of both DbContexts, because SQL Server does not store the time kind (owner decision, 2026-12-28). Do not set the kind again in queries or mappings.
- Database persistence follows the approved Domain-First, EF Core Convention-First decision in TD-54. Domain entities and relationships are the source of truth; EF Core/provider conventions apply wherever possible. Preserve approved integrity requirements and document unavoidable provider-specific configuration. Do not create migrations without model verification, SQL review, integration tests, and owner approval.
- Follow TD-54, Domain-First EF Core Convention-First persistence governance. Avoid hardcoded table/column/type names, string-based relationships/properties/backing fields, and unintended shadow properties. Keep all required relationships, indexes, constraints, concurrency, nullability and precision. Verify actual EF model metadata and SQL Server compatibility; never remove an integrity rule merely to reduce configuration.

## 6. Required AI workflow before coding
Before changing code, the agent must:
1. Read this file and relevant approved design/decision documents.
2. Inspect the current branch, working tree, recent commits, and affected files.
3. State the requested outcome, affected projects/files, and the architecture rules that apply.
4. Identify uncertainties or conflicts and ask the owner before making an irreversible or design-level choice.
5. Make the smallest coherent change; do not perform unrelated refactoring.
6. Explain every new Domain class/type in Arabic in the pull request summary or accompanying response.

## 7. Required verification before proposing a PR
- Build the full solution in Release configuration and report the exact command and outcome.
- The repository currently has no retained automated test projects. Do not claim test coverage or passing tests; report this limitation in each PR.
- Do not introduce test projects or test files unless the repository owner requests their restoration.
- Review the diff for dependency-direction violations, duplicate abstractions, accidental public setters, mutable collection exposure, and persistence calls inside repositories.
- Verify no unapproved migrations, packages, architecture changes, or business-rule changes were introduced.
- Never claim a test, build, review, or runtime check passed unless its output was actually observed.
- If SQL Server or another required dependency is unavailable, state that verification is pending; do not replace it with a false claim.

## 8. Pull request requirements
Every PR must state:
- Which approved requirement/decision it implements.
- Which aggregate/use case is affected.
- Why each repository or abstraction is needed.
- Where the Unit of Work commit occurs.
- Build actually executed and its result; state that automated tests are absent unless the owner restores them.
- Known limitations and checks not run.
- Confirmation that no unapproved migration or architecture pattern was introduced.

## 9. Stop conditions
Stop and ask the owner when:
- Approved documents conflict or do not define the needed behavior.
- A change would split/merge aggregates or alter a business invariant.
- A new package, architectural pattern, database migration, or cross-module dependency appears necessary.
- A request appears to conflict with existing approved decisions.
- The agent cannot verify the current branch or repository state safely.

## 10. Feature-first folder organization
- Organize Application and Infrastructure code by business feature/module, not by solution-wide global folders that mix unrelated features.
- In Application, each feature owns the responsibility folders it needs, as defined in sections 16 and 21. Do not use a generic `Interfaces` folder. Do not create empty or speculative folders/types.
- Keep cross-feature application abstractions such as `ICentralUnitOfWork` or `IBranchUnitOfWork` in the layer-level `Abstractions` folder.
- In Infrastructure, keep shared persistence primitives under `Persistence/Repositories/Base` and Unit of Work implementation under `Persistence/Repositories/UnitOfWork` (or the already-established equivalent where changing paths would add no value).
- Group Domain and Infrastructure files by Aggregate inside each module, matching Application: for example `ProductCatalog/Products`, `ProductCatalog/ProductCategories`, `ProductCatalog/Brands`, and `ProductCatalog/Countries`. Do not place files of different Aggregates in one folder or one file. In Infrastructure each Aggregate folder owns its `Persistence`, `ReadServices`, and `Repositories`; only types shared by several Aggregates (such as `CatalogCollations` and `SearchTerm`) stay at module level.
- Every module in Central.Domain and Branch.Domain follows this layout, for example `Procurement/Suppliers`, `Online/OnlineOrders`, and `Pos/Sales/SalesInvoices`. Name the folder with the plural of its Aggregate Root and match the namespace to the folder; the folder name must not equal a type name (`Crm/LoyaltyPrograms` holds `LoyaltyProgramRules`). Child entities stay with their owning root. An Enum shared by several Aggregates of one module goes in that module's `Enums` folder.
- Keep EF Core configurations grouped by owning module/feature. DbContext remains at the persistence boundary and is not injected into specialized repositories.
- Apply the same convention to Central and Branch, but create only folders and code for approved, implemented responsibilities. Do not create empty BranchDbContext/repository scaffolding before the Branch persistence slice is authorized and designed.
- Folder organization must not introduce CQRS, change behavior, alter aggregate boundaries, or authorize schema/migration work.

## 11. Unified API response contract
- Central.Api and Branch.Api use one shared generic `ApiResponse<T>` envelope for endpoint responses and one shared structured `ApiError` contract. Inspect existing shared projects and reuse the appropriate shared API contracts project; do not duplicate contracts or place HTTP response types in Domain or Application.
- The envelope contains only `Success`, nullable `Message`, nullable `Data`, and nullable/optional `Errors`. `ApiError` contains stable machine-readable `Code`, human-readable `Message`, and optional `Field`. Use consistent JSON casing and nullable behavior; do not add redundant properties.
- API controllers or presentation components create success envelopes. Application services return application results and must not construct HTTP envelopes. Do not wrap an existing `ApiResponse<T>` more than once.
- Keep HTTP status codes meaningful and aligned with the envelope: successful GET 200; creation 201 where appropriate; update/delete 200 or 204 consistent with whether a body is returned; validation 400; unauthorized 401; forbidden 403; not found 404; conflict 409; unexpected error 500. Never return 200 for a failed operation.
- Centralize handled exception formatting through the API exception handler. Return structured validation errors where available; preserve safe correlation/trace identifiers when appropriate. Do not expose SQL Server details, stack traces, internal infrastructure details, or exception messages unless explicitly classified as safe for external users. Preserve existing business behavior and exception classification except for a necessary documented correction.
- Keep pagination payloads as `PagedResult<T>` inside `Data`. A matching frontend TypeScript generic contract may be maintained where frontend projects exist, without adding frontend dependencies to backend shared contracts.
- Before broad implementation, audit Central and Branch endpoints, existing DTO/pagination contracts, exception and ProblemDetails handling, OpenAPI documentation, and frontend response handling where present. Identify conflicts and prepare a consolidated plan. Do not change business rules, pagination behavior, or DTOs without justification.
- Do not introduce CQRS, MediatR, unnecessary abstractions, per-entity wrapper classes, or duplicate response construction. Tests and actual JSON serialization checks are required when test projects are available and authorized; never claim them when they were not run.

## 12. Controller route convention
- All API controllers in Central.Api and Branch.Api use the controller-name route template `[Route("api/[controller]")]`.
- Do not hardcode module/version/admin/catalog/entity path segments in controller route attributes. Preserve existing controller class names so ASP.NET Core derives the established endpoint name from `[controller]`.
- This convention changes route templates only. Do not change actions, HTTP methods, authorization policies, business logic, API contracts, DTOs, or controller names as part of route normalization.
- Before completing a route change, inspect the resulting route set for collisions across controllers and report any conflicts. Update only tests and documentation directly affected by changed routes; do not broaden the change.

## 13. Authorization architecture
- Apply authorization at Action level by default. Every new or changed API Action must explicitly consider whether it requires authentication, a specific permission, or intentional anonymous access. Removing a Controller-level authorization attribute must never make a protected Action public.
- Define permissions separately in Central.Api and Branch.Api using module/resource-organized static partial classes. Central and Branch permission names must remain distinct; do not put business permissions in Domain or a shared project.
- Use constants for permission names. Do not hardcode permission strings in Controllers or authorization attributes, and do not define permissions without a real use case.
- Put authorization mechanics that have identical technical responsibilities in both hosts in an appropriate existing shared project. Implement shared permission-to-policy registration once; Central and Branch supply only their own permission collections. Do not create a project or abstraction when an existing suitable shared project can serve.
- Every permission referenced by an authorization attribute must have a registered policy, and every permission intended for API authorization must be included in its owning module's registration. Detect duplicate values, missing registrations, and cross-registration between Central and Branch using the simplest maintainable mechanism; avoid reflection discovery unless justified.
- Permission policies require an authenticated user and a matching trusted `permission` claim. Permission constants and frontend input do not grant permissions. Keep authentication, JWT issuance, and authorization responsibilities separate; do not redesign JWT or assign permissions to users as part of authorization refactoring.
- Preserve authentication middleware ordering, existing business behavior, endpoint contracts, and intentional `[AllowAnonymous]` behavior. Do not change Domain/Application business logic or introduce CQRS, MediatR, or unnecessary abstractions for authorization.
- When refactoring authorization, audit every Action in Central.Api and Branch.Api, assign permissions from actual responsibilities, and verify that all protected Actions remain protected. Document the architecture in the appropriate existing technical design rather than duplicating governance text across documents.

## 14. Mandatory build and verification
- After each implementation task or coherent group of code changes, identify all affected projects. Run `dotnet restore` when dependencies or project references changed, build every affected project, and run relevant automated tests when available and authorized. Fix compilation errors introduced by the change, then repeat builds and tests until they pass.
- Before declaring an implementation task complete, run `dotnet build` for the full solution and verify Central, Branch, and shared projects, project references, and dependency boundaries. Run relevant unit and integration tests when such projects exist and are authorized.
- Never ignore compilation errors, claim success when a build fails, suppress errors or disable analyzers merely to obtain a successful build, or leave broken namespaces, missing references, or unresolved types. Do not delete tests to make verification pass.
- Report unrelated build errors separately with the exact error message and affected project. If a required tool, dependency, database, or test project is unavailable, state exactly what could not be run and leave verification pending; do not imply success.
- Every implementation completion report states the exact build command(s), result, error and warning counts when available, tests executed and their results, and remaining issues. A task requiring successful affected-project builds and relevant tests is not complete until those checks pass or a concrete environmental blocker is reported.

## 15. API controller registration
- Register MVC controllers in Central.Api and Branch.Api with the standard `builder.Services.AddControllers()` call. Do not add or retain a custom extension or abstraction that only wraps `AddControllers()`.
- Keep controller registration separate from shared API error handling. Preserve `UseApiErrorResponses()` and other middleware responsibilities independently; do not combine them with controller registration.
- Before removing an existing controller-registration extension, search all usages and remove only code, `using` directives, dependencies, or project references proven to be unused as a direct result. Do not remove references used elsewhere.
- Rely on the API host's own controller discovery. Do not add assembly scanning, reflection, or cross-layer assembly arguments unless an independently documented requirement needs them.
- Do not change authentication, JWT configuration, authorization policies, `EnsureEndpointsDeclareAuthorization()`, service registration, controller locations, or business logic while simplifying controller registration.

## 16. Application organization by module, aggregate, and responsibility
- Organize Central.Application and Branch.Application as `Domain Module → actual Aggregate or justified Business Capability → file responsibility`.
- Determine Aggregate Roots from the owning Domain model; do not infer aggregate boundaries from filenames or assume every Entity is an Aggregate Root. Keep Application files for distinct Aggregates in distinct folders even when they belong to the same module.
- Within an aggregate/capability folder, place existing contracts and files by actual responsibility: `Repositories` for that Aggregate's repository contracts, `ReadServices` for justified read-query contracts, `Services` for its Application Services and only justified service interfaces, and `DTOs`, `Filters`, or `Models` for those actual application types.
- Do not create empty folders or force the example structure onto a module that has no corresponding files. Types genuinely shared across aggregates remain at the narrowest appropriate module or Application scope; do not assign them artificially to one Aggregate or duplicate them.
- Keep Domain entities and Aggregate Roots in Domain, EF Core implementations in Infrastructure, and repository/read-service contracts in Application. Do not move responsibilities between layers, add interfaces for organization alone, introduce CQRS/MediatR, duplicate Central/Branch abstractions, or change architecture boundaries.
- File-only organization may move existing files and require namespace, using, reference, or DI namespace updates. It must not change type names, members, signatures, business logic, invariants, persistence design, or runtime behavior. Remove old folders only when empty and avoid unrelated refactoring.

## 17. Application naming and request models
- Use descriptive nouns for Application classes and records, verbs for methods, clear descriptive names for properties, and the `I` prefix for interfaces named after their responsibility. Do not name every class with an action verb merely because it participates in an operation.
- Name Request models for the concept/data they represent (for example, `ProductBarcodeRequest`) when the same meaning, fields, and validation rules are used by multiple operations. Keep distinct Requests when meaning, data, or validation differs; do not merge types based only on similar property names, and keep aggregate-specific concepts scoped to their owning Aggregate.
- Before renaming, merging, or removing a Request, inspect all usages and compare its meaning, fields, validation rules, and API/JSON behavior. Preserve existing JSON property names and API behavior unless a separately approved change requires otherwise. Update all references when a justified rename is made.
- Keep each distinct Request type in its own file under the owning Module and Aggregate's `Requests` folder. Do not combine multiple records/classes into one file, create empty folders, or add speculative structure.
- Determine the responsibility and actual usages of generic-sounding Requests (such as `EndEffectivePeriodRequest`) before deciding whether they are genuinely shared or should be named and located under one concept/Aggregate. Do not rename by assumption.
- Naming and file organization must not change Domain entities, Aggregate invariants, business logic, or API contracts unnecessarily. Do not add interfaces or abstractions for naming consistency alone. Build and test after implementation changes according to the mandatory verification rules.

## 18. FluentValidation governance
- FluentValidation is an additional early input-validation layer for applicable Central.Application and Branch.Application Requests. It never replaces, removes, weakens, bypasses, or relocates any existing Domain or Application validation.
- Before adding validators, inspect Requests, Application Services, Domain Entities/Aggregates/Value Objects, validation methods, and current exceptions. Base rules only on existing approved constraints and actual behavior; do not invent business rules.
- Keep validators in the Application layer and organize them by `Module → Aggregate → Validators`, alongside the owning Request responsibility. Keep each Request and Validator in its own file. Do not add a Validator where no validation is needed.
- Use FluentValidation for early input checks such as required values, string lengths, numeric ranges, enum values, and basic date/input consistency only when supported by existing constraints. Domain remains responsible for all current checks, business rules, aggregate invariants, child relationships, duplicates/overlaps, and state transitions. Application remains responsible for checks requiring persisted/system data and use-case coordination.
- Validators must be registered through the existing appropriate Dependency Injection composition. They must be invoked on the actual Application use-case path with `ValidateAsync` and the request CancellationToken; creating unused validators is not sufficient. Do not use MVC automatic validation when it prevents asynchronous validation. Do not introduce MediatR, CQRS, pipeline behaviors, or a new unnecessary abstraction.
- Application Services validate Requests through the single concrete `RequestValidator` (`Supermarket.Application.Shared/Validation`, used by both hosts): inject it once and call `CheckAsync(request, cancellationToken)`, which resolves the registered `IValidator<T>` and returns validation failures as `Result`. Do not inject individual `IValidator<T>` instances into Application Services or duplicate the conversion of validation failures to `Result`. A Validator may still inject another `IValidator<T>` to validate nested Requests.
- Register every new Request Validator in the owning `DependencyInjection.cs`. A missing registration is not detected by the build; `RequestValidator` throws `InvalidOperationException` when that Request is first validated. Do not add an interface for `RequestValidator` without a concrete need. This owner-approved component is not an unnecessary abstraction under this section.
- Do not add FluentValidation dependencies to Domain. Preserve existing API contracts and validation behavior unless a separately approved change requires otherwise. Never remove old Domain/Application checks merely because an equivalent FluentValidation rule exists.
- Approved exception (owner decision, 2026-12-28): the `UtcRules` validator rule was removed, because `UtcTimestampMiddleware` rejects non-UTC timestamps for every request in both hosts and Domain still checks them. Validators still require timestamps that a use case cannot do without. This approval covers no other check.
- Name every timestamp field in a Request or Filter with the `Utc` suffix. The middleware recognizes timestamps by that suffix only. Keep `UseUtcTimestamps()` after `UseAuthorization()` in both hosts.
- Every required value in a Request, including identities, has a validator rule, so a missing value returns 400 with its field. A required route or query value that has no Request uses a data annotation whose `ErrorMessage` is a `ValidationMessageKeys` key.
- Tests, when available and authorized, must cover validator rejection/acceptance, direct Domain enforcement, preservation of existing Domain validations, and Application validation occurring before use-case work. Do not replace or delete Domain tests. Report unavailable test infrastructure honestly under the mandatory verification rules.

## 19. Result Pattern and HTTP mapping
- Use the existing `Result`, `Result<T>`, and `Error` types. `Result` represents operations without data; `Result<T>` represents operations with data. Use `Success`/`Failure` and `IsSuccess`; do not use null or `Guid.Empty` to signal failure. Keep the types simple and do not add external libraries.
- Errors distinguish `Type`, specific stable `Code`, and `Description`. Supported categories are Validation, NotFound, Unauthorized, Forbidden, Conflict, and Unexpected. Define specific errors by module and responsibility without duplication; do not make Application depend on HTTP status codes.
- Application Services return results for expected failures. Keep Domain invariants in Domain and translate expected Domain exceptions at the Application boundary where appropriate. Repositories retain their existing responsibilities and need not return Result. Do not catch general exceptions to disguise programming errors; unexpected exceptions go to `ApiExceptionHandler`.
- Centralize Result-to-HTTP conversion in `ResultHttpMapper` in the API layer. Map Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, Unexpected 500. Controllers must not duplicate error-code comparisons or mapping. Check success before accessing Data or route values.
- Use the shared `ApiResponse` contract for responses with bodies. GET/search succeed with 200, creation with 201 and Location where appropriate, and updates/deletes without data with 204. Preserve the JSON contract. Application must not return IActionResult or ApiResponse.
- Review transaction lifetime: commit only after all steps succeed, roll back on failure where required, and dispose transactions on every path. Do not add unnecessary transactions or change business logic.
- Use singular descriptive service names (for example, `ProductVariantService` and `IProductVariantService`); use `ResultHttpMapper` for HTTP mapping. Update references when correcting names or namespaces. Do not introduce CQRS, MediatR, new libraries, or unrelated refactoring.
- Verify result success/failure, error types/codes, HTTP mappings and status codes, transaction cleanup, unexpected exception propagation, and the shared response contract through authorized existing tests. Follow mandatory build verification and report unavailable checks honestly.

## 20. API configuration and database connections
- Keep `launchSettings.json` for local launch settings such as `applicationUrl` and `ASPNETCORE_ENVIRONMENT`. Never put connection strings or secrets there.
- Organize nonsecret defaults in `appsettings.json` and environment-specific overrides in `appsettings.Development.json` or the appropriate environment configuration. Never commit secrets or production connection credentials. Use User Secrets for local secrets and approved environment variables or secret storage for deployed environments.
- Read connection strings with `IConfiguration.GetConnectionString` when registering DbContexts. CentralDbContext must use `CentralDatabase`; BranchDbContext must use `BranchDatabase`. Fail at startup with a clear message naming the missing key without exposing credentials.
- Do not introduce DatabaseOptions or IOptions solely to read a connection string. Use the Options pattern for related settings that genuinely need strongly typed configuration.
- When changing configuration, check `.gitignore`, local secret handling, and Development/Production configuration behavior. Build and report actual verification results without exposing connection values.
- Keep DbContext design, EF Core configurations, migrations, and business logic unchanged during configuration-only work. Do not add unnecessary layers or abstractions.

### Product category read/write separation
- `ProductCategoryService` owns write use cases only: `CreateAsync`, `UpdateAsync`, and `DeactivateAsync`. It must not expose `GetAsync` or `SearchAsync` or depend on `IProductCategoryReadService`. Retain reads required to load aggregates and enforce write rules.
- `IProductCategoryReadService` owns `GetAsync` and `SearchAsync` and returns the existing `Result<T>` pattern; `ProductCategoryReadService` in Infrastructure is its only implementation. Use `ProductCategoryErrors.NotFound` for a missing category.
- `ProductCategoriesController` injects `ProductCategoryService` and `IProductCategoryReadService`. GET/search use the read contract, while POST/PUT/deactivate use the write service. Preserve existing routes and authorization policies.
- Organize existing files under ProductCategories by responsibility, using DTOs, Errors, Filters, ReadServices, Repositories, Requests, Services, and Validators only when populated. Keep interfaces and implementations at their approved layer boundaries.
- Preserve Result, request validation, Unit of Work, domain rules, and database schema. Do not add CQRS, MediatR, handlers, or unnecessary abstractions. Keep changes within ProductCategories and verify endpoint delegation and builds under the existing verification rules.

### Arabic and English localization governance
- Support Arabic (`ar`, default) and English (`en`) consistently across Central, Branch, and frontend applications. API language selection uses `Accept-Language`; missing or unsupported languages fall back to Arabic.
- Keep the existing `LocalizedString` Domain Value Object for bilingual business data. Preserve its equality, required values, and persistence semantics. Domain must not depend on HTTP, ASP.NET localization, or current culture. Keep presentation language selection outside Domain unless an explicit domain requirement justifies otherwise.
- Keep stable error codes and field identifiers language independent in Domain and Application. Localize user-facing messages at the API boundary using shared technical localization support and appropriate resources. Keep business-specific terminology with the owning module where it differs. Never translate codes or expose internal exception details.
- Apply localization consistently to Result failures, FluentValidation, ModelState, value-object input errors, exception handling, and status responses. Preserve the ApiResponse JSON contract and asynchronous validation. Configure supported cultures and request localization once per host in the correct middleware order.
- Preserve Convention-First EF mappings and both LocalizedString values. Review materialization, column constraints, and existing schema before changes. Do not create translation tables or migrations without an approved schema decision; never overwrite existing translations.
- Frontend localization must support Arabic RTL and English LTR, translated resources, locale-aware dates/numbers/currencies, language preference persistence, and the selected `Accept-Language` header. Reuse existing Angular tooling and dependencies where suitable; do not upgrade Angular or Node solely for localization.
- Before implementation, inspect existing contracts, validators, mappings, resources, and frontend capabilities. Document the localization ADR and plan, including fallback, error translation, persistence, and boundaries. Verify both languages, fallback, stable error identifiers, persistence, and frontend behavior using available authorized tests. Report incomplete integrations accurately.

### Soft Delete governance
- Classify each entity's deletion policy from approved business rules before implementation. Distinguish Soft Delete, Deactivation, Restricted Delete, and Hard Delete; present the entity/context/policy/reason table for owner approval. Never apply Soft Delete universally.
- Keep deletion invariants in Domain. Only approved soft-deletable entities receive protected state and a domain operation for deletion, with UTC timestamps from the existing time mechanism where available. Do not allow public state setters or restore without an approved rule. Do not add EF dependencies to Domain or deletion fields to every EntityBase.
- Implement reusable EF behavior in shared Infrastructure when genuinely common. Apply query filters only to approved soft-deletable types; convert their Remove operations to updates while preserving concurrency. Keep hard deletion for other types and avoid blanket cascade soft deletion. Review navigation behavior, foreign keys, and synchronization separately for Central and Branch.
- Review unique indexes and decide whether deleted values remain reserved or may be reused. Change indexes only with documented business approval. Restrict use of IgnoreQueryFilters to justified authorized paths. Preserve Result and API contracts.
- Do not create or apply migrations before design and schema approval under the existing migration rules. Verify deletion behavior, filtering, concurrency, uniqueness, relationships, and synchronization using authorized available tests. Preserve historical records and report unresolved policy decisions.

### Domain organization by bounded context and aggregate
- Organize Central.Domain and Branch.Domain by business module/bounded context and actual Aggregate. Give each Aggregate Root its own folder and keep its child Entities, specific Value Objects, related Enums, Domain Events, and exceptions close to it when they belong to that Aggregate.
- Determine ownership from Domain construction, mutation, invariants, and existing aggregate boundaries. A navigation or foreign key alone does not establish ownership. Keep independent roots separate and avoid generic Domain-wide `Entities` or `ValueObjects` folders that mix aggregates.
- Keep genuinely shared domain primitives in the approved Domain.Shared kernel under the existing sharing rules. Keep Central and Branch business concepts separate. If ownership is unclear, document the uncertainty and preserve the existing placement pending a domain decision.
- Structural moves must preserve aggregate boundaries, relationships, navigation properties, constructors, factories, access modifiers, events, keys, and business behavior. Do not promote or demote entities or add persistence dependencies to Domain. Record discovered design concerns separately.
- Update namespaces and all affected references across projects when moving files. Avoid aliases or temporary workarounds. Analyze and present aggregate ownership and proposed moves before broad restructuring. Build the solution and run available authorized tests, checking dependency direction and stale namespaces.

### Solution folder structure and dependency governance
- Organize all layers by business module and actual Aggregate boundaries. Keep Aggregate Roots, their child entities, and related Value Objects close together in Domain. Keep unrelated aggregates separate and business rules in Domain.
- Application follows Module → Aggregate or justified capability → responsibility. Use existing Services, Repositories, ReadServices, Requests/DTOs, Filters, and Validators only where needed. Keep shared application types at the narrowest appropriate scope. Do not expose HTTP contracts, DbContext, or IQueryable from Application.
- Infrastructure owns DbContext, EF Core configurations, repository and read service implementations. Organize persistence by feature, follow Convention-First mapping, and keep business validation out of EF configurations. API owns thin Controllers, authentication, authorization, middleware, and HTTP concerns.
- Reuse appropriate existing shared projects for genuinely common responsibilities. Shared Domain contains only approved domain primitives; shared technical infrastructure contains reusable implementations; API contracts belong at the presentation boundary. Do not create projects or dependencies solely to match an example, introduce circular references, or reference the opposite host's Domain.
- Preserve dependency direction. Domain has no dependency on Application, Infrastructure, or API. Application depends on its own Domain and approved shared abstractions. Infrastructure implements Application contracts. API and Worker compose the appropriate host services.
- Before structural moves, inspect the solution, project references, Domain boundaries, namespaces, duplicates, and approved design documents. For broad solution reorganizations, present a file movement and verification plan for approval before moving files. Update namespaces and references with moves; preserve public signatures, behavior, DTOs, API contracts, database mappings, and migrations.
- Verify structural changes with a full solution build and relevant available authorized tests. Check project references, startup projects, duplicate types, broken namespaces, and unintended schema or migration changes. Report actual results and remaining issues.

## 21. Application interface organization
- Organize Application interfaces by responsibility inside each owning Domain module; do not collect all contracts in a generic module-level `Interfaces` folder.
- Place aggregate persistence contracts in that module's `Repositories` folder. Place read-query contracts in `ReadServices` when a dedicated read service boundary is justified. Place Application Service interfaces in `Services` only when the existing Application Service Interface policy says an interface is needed.
- Keep DTOs, Filters, and Models in folders matching their actual role. Do not move them solely for visual uniformity. Put any other contract where its responsibility belongs.
- Apply the same responsibility-based organization in Central.Application and Branch.Application, respecting each module's actual implemented features. Move only existing files, update namespaces/usings/references as needed, and remove an old `Interfaces` folder only when empty. Do not create empty folders, interfaces, abstractions, or architectural patterns.
- File organization alone must not change interface names, members, signatures, business logic, repository implementations, dependency registrations, or Clean Architecture boundaries. Change a DI registration only when a namespace update requires it.

## 22. Application Service Interface policy
- An Application Service does not require an interface by default. Do not create an `I...` interface for every service as boilerplate.
- A concrete feature service (for example, `ProductService`) may be injected directly into its API/host consumer through Dependency Injection when there is one implementation and no meaningful architectural boundary requires a separate contract.
- Create a service interface (for example, `IProductService`) only when there is a concrete need for an independent application contract, such as multiple implementations, a genuine consumer boundary, or a test/design seam that cannot be addressed cleanly without it.
- When an interface is justified, keep it beside its implementation in the owning Aggregate's `Services` folder, as required by section 21. Do not place service interfaces in Infrastructure.
- Repository interfaces remain mandatory for Application's persistence boundary and are not made optional by this policy. Service interfaces and repository interfaces solve different dependency-boundary concerns.
- Application Services must still depend on focused repository interfaces and the Unit of Work; they must not depend on DbContext, EF Core, Infrastructure repositories, or IQueryable.
- This policy does not change business logic, feature boundaries, repository contracts, Unit of Work behavior, or the established feature-first organization.

## 23. Domain Enum placement
- Keep Domain Enums in the Domain layer; do not place a Domain concept in Application or Infrastructure merely because those layers consume it.
- An Enum that belongs exclusively to one Entity or one tightly scoped Domain type may live beside that type. Do not create an `Enums` folder solely to hold a single closely related Enum.
- Enums shared by multiple types within one Feature belong in an `Enums` folder at that Feature's level.
- Enums genuinely shared across multiple Domain Features belong in a Domain-level `Enums` folder.
- Choose the narrowest scope that accurately represents the concept. Do not create a project-wide collection of unrelated Enums, duplicate an Enum across Features, or create empty/speculative folders.
- This rule concerns Domain Enums. API/transport or persistence-specific representations must remain with their owning boundary and must not be moved into Domain unless they represent a genuine Domain concept.
- This organizational policy does not authorize new domain concepts, business rules, schema changes, migrations, or unrelated file moves.


## 24. Free-to-Use Dependency Policy
- Every third-party library, package, SDK, tool, font, icon set, template, or other reusable dependency introduced into the project must be available at no cost for the project's intended commercial use. It does **not** have to be open source; proprietary/closed-source dependencies are allowed when their terms grant the required rights.
- "Free to download" is not enough. Verify that the exact package/version can be used without a purchase, subscription, paid tier, per-seat/per-server fee, royalty, or other mandatory payment for the project's intended development, testing, deployment, and distribution.
- Separately verify legal permission for the intended use. Review commercial-use rights, production use, modification (if needed), hosting/SaaS restrictions, redistribution/bundling, number-of-user/device/server/environment limits, territory, duration, termination, attribution/notices, source-disclosure obligations, indemnity, and any EULA or supplemental terms that apply.
- Review the exact version from authoritative package metadata, the publisher's official license/EULA, and official source/release notices where relevant. A package's price, SPDX identifier, or open-source status alone does not establish all required rights.
- Review both direct and transitive dependencies. Do not approve a dependency tree merely because the top-level package is free. If the dependency graph changes, re-check affected versions and terms.
- Open-source dependencies are acceptable when they permit the intended commercial use and their obligations can be met. Permissive licenses may be simpler, but MIT/Apache/BSD/ISC are not mandatory and are not the only acceptable license families.
- Proprietary/free-to-use dependencies may be approved after a documented manual review. Record the exact package/version, cost basis (including whether any paid tier is required), license classification, authoritative evidence/URL, allowed use, redistribution conditions, restrictions, required notices, and reviewer decision.
- Copyleft, network-copyleft, source-available, custom, or other restrictive terms are not automatically rejected solely by label; assess the actual obligations and whether they conflict with the project's intended use/distribution. Obtain the owner's explicit written approval before accepting material source-disclosure, linking, network-service, or other material obligations.
- Missing, ambiguous, conflicting, version-mismatched, or unverifiable terms are blocked pending manual review. Never infer permission from the publisher's identity, popularity, or the fact that a package is downloadable.
- Before adding or upgrading a dependency, document its name, exact version, purpose, direct/transitive status, price/cost basis, commercial-use permission, authoritative license/EULA URL, and all relevant attribution, notice, redistribution, and usage restrictions in the PR.
- Run and review dependency/license inventory for the affected ecosystem (NuGet, npm, etc.) including transitive packages. Automated SPDX allowlists are a convenience for known license expressions, not a substitute for reviewing cost and actual terms. Unknown or non-standard terms must remain blocked until explicitly reviewed.
- Re-check terms when changing package versions, enabling optional integrations, embedding assets, or changing distribution/deployment models.
- Prefer built-in .NET/ASP.NET Core capabilities and already-approved dependencies when they meet the requirement; do not add packages without a demonstrated need.
- This policy applies to backend, frontend, tests, build tooling, CI/CD, deployment tooling, and bundled third-party assets. It does not itself authorize adding a dependency or changing the approved architecture.

## 25. Single-open-PR workflow
- Keep at most one pull request open for this repository at any time.
- Complete and merge the current pull request before creating, opening, or moving on to the next pull request.
- Do not create a second PR while the current PR is open, including when the current PR is waiting for CI, review, or owner approval.
- If the current PR cannot be merged, stop and resolve or explicitly close it before starting another PR. Do not work around this rule by opening parallel, stacked, or duplicate PRs.
- The repository owner must explicitly authorize each merge. Once authorized, verify the latest PR head and required checks, then merge that PR before proceeding.
