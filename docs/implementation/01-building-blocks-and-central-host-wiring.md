# BuildingBlocks and Central Host Wiring

## Shared abstractions

- `IClock` provides UTC time. Production uses the singleton `SystemClock`; tests can inject a fixed clock.
- `ICurrentActor` describes the authenticated user, employee, branch, and device.
- `IOperationContext` provides operation and correlation identifiers, plus the authenticated device identifier when available. The device ID comes from a trusted authenticated claim, never directly from an arbitrary request header.

The BuildingBlocks project contains cross-cutting contracts and small shared primitives. It does not contain Product, Order, Inventory, or other module domain models.

## HTTP adapters

The hosts use these HTTP-aware adapters:

- `HttpCurrentActor` lives once in `Supermarket.Infrastructure.Shared`, and Central and Branch Infrastructure each register it. It reads identity claims only when the principal is authenticated.
- `HttpOperationContext`, in Central Infrastructure, reads GUID values from `X-Operation-Id` and `X-Correlation-Id`. If absent or invalid, it generates an operation ID and defaults the correlation ID to it.
- Device identity is read from the authenticated `device_id` claim, not trusted from an arbitrary request header.

## Audit safety

Product writes require an authenticated actor with a valid user ID. A background worker must not impersonate a user or silently write null audit identity. When system-initiated audited writes are introduced, they must use an explicitly configured service identity and be recorded as such.

The shared audit fields (`CreatedAtUtc`, `CreatedByUserId`, `UpdatedAtUtc`, `UpdatedByUserId`) live in `EntityBase`. `CentralDbContext` and `BranchDbContext` fill them on save from `IClock` and `ICurrentActor`, keep values already set by Domain behavior, and reject writes that have no authenticated user. Domain-specific employee fields such as `CreatedByEmployeeId` remain separate.

The filling rule itself is written once, in `AuditFields<T>` in `Supermarket.Infrastructure.Shared`.

## Search and API responses

- Every search takes one Filter that inherits `BaseFilter` (`PageNumber`, `PageSize` up to 100) and returns `PagedResult<T>`. Invalid paging values return 400.
- Both hosts register controllers with plain `AddControllers()`. They also call `AddApiLocalization`, `UseApiLocalization`, `AddApiConventions`, `UseApiErrorResponses` and `EnsureEndpointsDeclareAuthorization`, so JSON, errors and endpoint protection behave the same.
- Application Services return `Result` or `Result<T>` (BuildingBlocks) for expected failures. Each `Error` has a type, a stable code such as `Brand.CodeInUse`, a description and an optional input field. Errors are defined per aggregate in its `Errors` folder.
- `ApplicationResults` in Central.Application translates the expected failures: rejected input, Domain rejections and `PersistenceConflictException`. Only Domain calls run inside its Domain translation, so defects elsewhere stay exceptions.
- Domain `InvalidInputException` becomes a Validation error, and `RuleViolationException` becomes a Conflict with its own code. An uncoded `ArgumentException` or `InvalidOperationException` from Domain maps the same way, with a general message and the aggregate's `RuleViolation` code.
- Error descriptions are English and serve logs. `ApiErrorResponses` shows the user the translated message for the error key. TD-57 describes languages, message files and how to add a message.
- `ResultHttpMapper` in `Supermarket.Infrastructure.Shared` is the only place that turns a result into an HTTP response. `ApiExceptionHandler` handles unexpected exceptions only: it logs them and returns 500 without details.
- Each write use case calls `SaveChangesAsync` once, through `CommitAsync`. EF Core wraps that save in one transaction, so no use case opens its own.

## Request validation

- Each write Request has a FluentValidation validator in its aggregate's `Validators` folder, registered in `AddCentralApplication`. The Application Service runs it asynchronously before any database work, and a failure returns a Validation result (400) with one error per field.
- Validators repeat input limits that Domain already enforces, and Domain keeps every check. A validator must not reject input that Domain accepts, or turn a 409 into a 400.
- For that reason, an empty category, brand, parent category, conversion unit or component identifier has no validator rule: those cases return 409 as references that do not exist.
- Search Filters keep their range attributes on `BaseFilter`.

## Configuration and database connections

- Central reads `ConnectionStrings:CentralDatabase`, and Branch reads `ConnectionStrings:BranchDatabase`. A missing or blank value stops startup with a message that names the key.
- `appsettings.Development.json` holds LocalDB connections with Windows sign-in, which contain no secret. `launchSettings.json` holds no connection strings.
- For a local connection that contains a password, use User Secrets. Deployed environments set `ConnectionStrings__CentralDatabase` or `ConnectionStrings__BranchDatabase` through environment variables or approved secret storage.

## Employee sign-in

Central.Api authenticates employees with a cookie and a stored `EmployeeSession`. TD-56 describes the flow, the limits, the first administrator command and the known gaps.

## Hosting

- `Central.Api` registers the Central Application and Infrastructure services.
- `Central.Worker` registers the same application and infrastructure services for background processing. Its HTTP actor adapter has no authenticated principal in a normal background execution; system writes must use an explicit service-actor policy rather than impersonating a cashier.
- The Worker is a separate executable. It is not Hangfire itself; a background-job server can be hosted inside it when the durable job-processing slice is implemented.

## Application architecture decision

The solution uses a conventional Application Service Layer, not CQRS.

- Use cohesive services such as `ProductService`, `InventoryService`, and `SalesService`.
- Expose business use cases as service methods such as `CreateAsync`, `UpdateAsync`, and `DeactivateAsync`.
- Use request/DTO models as method inputs and response/DTO models as outputs where appropriate.
- Do not introduce CQRS Commands/Queries, separate Handlers, MediatR, or command/query buses.
- Keep business invariants in Domain entities and aggregates; keep orchestration in Application Services; keep EF Core and external integrations in Infrastructure.

This is an explicit project-wide architecture constraint unless the owner later changes it.

## Application and Infrastructure folder conventions

Organize Application by module, then aggregate, then file responsibility (`AGENTS.md` sections 16 to 19). Product Catalog is the reference:

```text
Central.Application/
├── Abstractions/
│   └── ICentralUnitOfWork.cs
└── ProductCatalog/
    ├── Products/
    │   ├── Repositories/   # IProductRepository
    │   ├── ReadServices/   # IProductReadService, called directly by the controller
    │   ├── Services/       # ProductService (write use cases)
    │   ├── Requests/       # one file per Request
    │   ├── Validators/
    │   ├── Errors/
    │   ├── Filters/
    │   ├── DTOs/           # response types
    │   └── Models/
    ├── ProductCategories/
    ├── Brands/
    ├── Countries/
    └── Validators/         # rules shared by the module's validators

Central.Infrastructure/
├── Persistence/
│   ├── CentralDbContext.cs
│   └── Repositories/       # IBaseRepository, BaseRepository
└── ProductCatalog/
    ├── Products/
    │   ├── Persistence/    # EF Core configurations
    │   ├── ReadServices/
    │   └── Repositories/
    ├── ProductCategories/
    ├── Brands/
    ├── Countries/
    ├── ProductAttributeDefinitions/
    ├── Persistence/        # shared by several aggregates: CatalogCollations
    └── ReadServices/       # shared by several aggregates: SearchTerm

Central.Domain/
└── ProductCatalog/         # one folder per aggregate, as in every Central.Domain module
    ├── Products/
    ├── ProductCategories/
    ├── Brands/
    ├── Countries/
    ├── ProductAttributeDefinitions/
    ├── ProductRequests/
    └── Enums/              # shared by several aggregates
```

- Create a folder only when it has files. A type shared by several aggregates stays at module level.
- Shared application contracts such as `ICentralUnitOfWork` remain in `Application/Abstractions`.

Apply the same feature-first convention to Central and Branch modules. Do not place a concrete EF Core repository in the Application project, and do not make a DbContext double as a feature repository. This is a folder organization convention, not CQRS; application use cases remain methods on cohesive services.

The existing implementation may keep `IBaseRepository` and `BaseRepository` directly under `Persistence/Repositories` while there is only one base pair; introduce `Base/` and `UnitOfWork/` subfolders when the number of shared persistence types justifies them. This avoids churn without weakening the architectural boundary.

Use the same convention for Branch when its approved persistence slice is implemented. Do not create an empty `BranchDbContext`, repository classes, or placeholder features before their schema and use cases are approved. Folder conventions do not authorize migrations or physical schema changes.
