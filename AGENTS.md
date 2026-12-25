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
- `Supermarket.Domain.Shared` is the only shared Domain kernel. It may contain genuinely common Domain primitives whose meaning, invariants, and behavior are identical in Central and Branch: immutable identity-free Value Objects and foundational `EntityBase` / `AggregateRoot` abstractions. It must have no project/package dependencies and must never reference Central, Branch, EF Core or persistence. Only Central.Domain and Branch.Domain may reference it.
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

## 5. Persistence and data integrity
- EF Core mappings/configurations and DbContext implementations belong in Infrastructure.
- Do not add EF Core attributes or references to Domain entities unless an approved decision explicitly requires them.
- Keep database constraints aligned with approved business rules, including uniqueness and collation/case-sensitivity rules.
- Never silently normalize user-entered identifiers/codes when an approved decision requires preserving the original input.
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


## 13. Free-to-Use Dependency Policy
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

## 14. Single-open-PR workflow
- Keep at most one pull request open for this repository at any time.
- Complete and merge the current pull request before creating, opening, or moving on to the next pull request.
- Do not create a second PR while the current PR is open, including when the current PR is waiting for CI, review, or owner approval.
- If the current PR cannot be merged, stop and resolve or explicitly close it before starting another PR. Do not work around this rule by opening parallel, stacked, or duplicate PRs.
- The repository owner must explicitly authorize each merge. Once authorized, verify the latest PR head and required checks, then merge that PR before proceeding.
