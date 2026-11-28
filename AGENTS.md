# AI Coding and Architecture Governance

This file is mandatory project guidance for AI coding agents and human contributors.
Read it before inspecting, planning, generating, or modifying code. If another instruction conflicts with this file, stop and ask the repository owner instead of silently choosing.

## 1. Source of truth and change control
- Treat approved decisions and technical-design documents under `docs/` as authoritative.
- Do not invent, silently reinterpret, or reverse an approved business or architecture decision.
- Before changing an existing design, identify the exact conflicting approved decision and explain why a change is necessary.
- Do not broaden scope, add infrastructure, packages, abstractions, or patterns merely because they are familiar.
- Do not create or apply database migrations until the database schema approval gate is explicitly closed.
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
- The generic BaseRepository is constrained to AggregateRoot and is registered Scoped. It is the only repository implementation allowed to receive the relevant DbContext.
- Specialized aggregate repositories receive IBaseRepository<AggregateRootType> through constructor injection. They contain aggregate-specific EF queries via Query() and delegate common persistence operations to the base repository. They must never receive CentralDbContext or BranchDbContext directly.
- Keep IBaseRepository and its IQueryable-returning Query() method inside Infrastructure. Never reference, return, or expose IQueryable/DbSet/EF Core query types from Application or Domain.
- BaseRepository provides common GetByIdAsync, GetByIdNoTrackingAsync, Query, Add, Update, Remove and ExistsAsync operations. Add/remove/update stage changes only; they never save.
- Keep one scoped DbContext instance shared by all BaseRepository instances, specialized repositories and the matching Unit of Work in one use case.
- Unit of Work remains the only commit boundary. Do not add SaveChanges to IBaseRepository or specialized repositories.
- Create specialized repositories only for Aggregate Roots. Child entities such as ProductUnit remain accessible through Product and have no standalone repository.
- Entity equality must use the same concrete entity type and a valid, non-empty identity. Do not use mutable business fields for entity equality.
- Value Objects must be immutable and compare by value. Do not model a value object as an entity merely for EF convenience.
- `Supermarket.BuildingBlocks` is technical-only; never place business concepts or Domain Value Objects there.
- `Supermarket.Domain.Shared` is the only shared Domain kernel. It may contain only genuinely common, immutable, identity-free Value Objects with identical semantics in Central and Branch. It must have no project/package dependencies and must never reference Central, Branch, EF Core or persistence. Only Central.Domain and Branch.Domain may reference it.
- Do not move host-specific concepts into `Supermarket.Domain.Shared`, and do not place Aggregates, Entities, repositories, business workflows or host policies there. If a concept is not truly shared by both Domains, keep it in its owning Domain.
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

## 5. Persistence and data integrity
- EF Core mappings/configurations and DbContext implementations belong in Infrastructure.
- Do not add EF Core attributes or references to Domain entities unless an approved decision explicitly requires them.
- Keep database constraints aligned with approved business rules, including uniqueness and collation/case-sensitivity rules.
- Never silently normalize user-entered identifiers/codes when an approved decision requires preserving the original input.
- Do not generate migrations or alter schema based on assumptions. First verify the approved schema documents.

## 6. Required AI workflow before coding
Before changing code, the agent must:
1. Read this file and relevant approved design/decision documents.
2. Inspect the current branch, working tree, recent commits, and affected files.
3. State the requested outcome, affected projects/files, and the architecture rules that apply.
4. Identify uncertainties or conflicts and ask the owner before making an irreversible or design-level choice.
5. Make the smallest coherent change; do not perform unrelated refactoring.
6. Explain every new Domain class/type in Arabic in the pull request summary or accompanying response.

## 7. Required verification before proposing a PR
- Build the full solution in Release configuration.
- Run all relevant unit and integration tests; report exact commands and outcomes.
- Add tests for new domain invariants and important failure cases.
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
- Tests/build actually executed and their results.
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
- In Application, each feature owns its `Requests`, `Interfaces`, `Services`, and `Responses` folders as needed. Do not create empty or speculative folders/types.
- Keep cross-feature application abstractions such as `ICentralUnitOfWork` or `IBranchUnitOfWork` in the layer-level `Abstractions` folder.
- In Infrastructure, keep shared persistence primitives under `Persistence/Repositories/Base` and Unit of Work implementation under `Persistence/Repositories/UnitOfWork` (or the already-established equivalent where changing paths would add no value).
- Keep specialized repository implementations under the owning feature/module, e.g. `ProductCatalog/Products/Repositories` and `ProductCatalog/Categories/Repositories` when the feature grows enough to justify sub-feature folders. For the current Product Catalog slice, the existing `ProductCatalog/Repositories` is valid and must not be moved merely for cosmetic symmetry.
- Keep EF Core configurations grouped by owning module/feature. DbContext remains at the persistence boundary and is not injected into specialized repositories.
- Apply the same convention to Central and Branch, but create only folders and code for approved, implemented responsibilities. Do not create empty BranchDbContext/repository scaffolding before the Branch persistence slice is authorized and designed.
- Folder organization must not introduce CQRS, change behavior, alter aggregate boundaries, or authorize schema/migration work.

## 11. Application Service Interface policy
- An Application Service does not require an interface by default. Do not create an `I...` interface for every service as boilerplate.
- A concrete feature service (for example, `ProductService`) may be injected directly into its API/host consumer through Dependency Injection when there is one implementation and no meaningful architectural boundary requires a separate contract.
- Create a service interface (for example, `IProductService`) only when there is a concrete need for an independent application contract, such as multiple implementations, a genuine consumer boundary, or a test/design seam that cannot be addressed cleanly without it.
- When an interface is justified, keep it in the owning feature's Application `Interfaces` folder and keep its implementation in that feature's `Services` folder. Do not place service interfaces in Infrastructure.
- Repository interfaces remain mandatory for Application's persistence boundary and are not made optional by this policy. Service interfaces and repository interfaces solve different dependency-boundary concerns.
- Application Services must still depend on focused repository interfaces and the Unit of Work; they must not depend on DbContext, EF Core, Infrastructure repositories, or IQueryable.
- This policy does not change business logic, feature boundaries, repository contracts, Unit of Work behavior, or the established feature-first organization.

## 12. Domain Enum placement
- Keep Domain Enums in the Domain layer; do not place a Domain concept in Application or Infrastructure merely because those layers consume it.
- An Enum that belongs exclusively to one Entity or one tightly scoped Domain type may live beside that type. Do not create an `Enums` folder solely to hold a single closely related Enum.
- Enums shared by multiple types within one Feature belong in an `Enums` folder at that Feature's level.
- Enums genuinely shared across multiple Domain Features belong in a Domain-level `Enums` folder.
- Choose the narrowest scope that accurately represents the concept. Do not create a project-wide collection of unrelated Enums, duplicate an Enum across Features, or create empty/speculative folders.
- This rule concerns Domain Enums. API/transport or persistence-specific representations must remain with their owning boundary and must not be moved into Domain unless they represent a genuine Domain concept.
- This organizational policy does not authorize new domain concepts, business rules, schema changes, migrations, or unrelated file moves.


## 13. Free and Open-Source Dependency Policy
- Every third-party library, package, SDK, tool, font, icon set, template, or other reusable dependency introduced into the project must be both free to use and genuinely open source under a clearly identified license.
- Verify the exact license for the exact package/version from its authoritative package metadata and/or official source repository before adoption. A package being downloadable at no cost, source-available, or free for evaluation is not sufficient.
- Review both direct and transitive dependencies. Do not approve a dependency tree merely because the top-level package is open source.
- Prefer permissive OSI-approved licenses compatible with commercial use, such as MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, and ISC. Preserve required copyright, attribution, notice, and license-text obligations.
- Do not add dependencies under proprietary, paid, subscription-only, evaluation-only, source-available, or non-commercial-only terms.
- Do not add copyleft or network-copyleft dependencies (including GPL, AGPL, or LGPL), SSPL, Commons Clause, or other licenses that may impose source-disclosure, linking, network-service, or distribution obligations without the owner's explicit written approval after review.
- If a license is missing, ambiguous, custom, not OSI-approved, or its commercial-use compatibility cannot be established, stop and ask the owner. Never infer a license from the package publisher or project popularity.
- Before adding or upgrading a dependency, document its name, exact version, purpose, license identifier, authoritative license URL, direct/transitive status, and any attribution or redistribution obligations in the PR.
- Run and review dependency/license inventory for the affected ecosystem (NuGet, npm, etc.) and include transitive packages. If tooling cannot establish a package's license reliably, mark it as unverified and do not silently treat it as approved.
- Re-check licenses when changing package versions, adding optional integrations, embedding assets, or changing distribution/deployment models.
- Prefer built-in .NET/ASP.NET Core capabilities and existing approved dependencies when they meet the requirement; do not add packages without a demonstrated need.
- This policy applies to backend, frontend, tests, build tooling, CI/CD, deployment tooling, and bundled third-party assets. It does not itself authorize adding a dependency or changing the approved architecture.
