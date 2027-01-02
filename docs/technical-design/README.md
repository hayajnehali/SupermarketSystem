# Technical Design

**Status:** Technical baseline review completed — owner decisions and implementation gaps recorded
**Source of truth:** Merged BRS and approved discovery decisions.
**Rule:** Technical documents may detail implementation choices but must not alter approved business requirements.

## Deliverables

| Document | Coverage | Status |
|---|---|---|
| [TD-01 — Architecture Overview](01-architecture-overview.md) | Distributed modular-monolith topology, Central/Branch APIs and Workers, Angular clients, data authority, synchronization principles | Approved by owner (2026-11-06) |
| [TD-02 — Recommended Technology Stack](02-recommended-technology-stack.md) | C#, .NET 10, ASP.NET Core, EF Core, SQL Server 2025, Angular 22, TypeScript 6, Node.js 26 | Approved by owner (2026-11-06) |
| [TD-03 — Backend Modules and Dependencies](03-backend-modules-and-dependencies.md) | Business modules, Central/Branch deployment map, ownership, dependency and workflow boundaries | Approved by owner (2026-11-06) |
| [TD-04 — Database Topology and Data Ownership](04-database-topology-and-data-ownership.md) | Central/branch databases, authoritative data ownership, transaction boundaries, stock/order/payment consistency | Approved by owner (2026-11-06) |
| [TD-05 — Central/Branch Synchronization](05-central-branch-synchronization.md) | Outbox/Inbox, idempotency, message flow, checkpoints, retries, conflicts, Offline resumption gate, owner-approved Branch.Worker command polling and online reservation state machine | Approved by owner (2026-11-06) |
| [TD-06 — Identity, Authentication, Authorization, and Security](06-identity-authentication-authorization-security.md) | Identity security domains aligned with TD-29 unified account persistence, Offline login, RBAC, devices and service authentication | Approved by owner |
| [TD-07 — API Boundaries and External Integrations](07-api-boundaries-and-external-integrations.md) | Branch/Central API ownership, independent POS bank-terminal workflow, online payment/OTP integrations, webhooks and API security | Approved by owner |
| [TD-08 — Deployment, Infrastructure, Backup, and Disaster Recovery](08-deployment-infrastructure-backup-disaster-recovery.md) | Central/branch deployment, networking, SQL operations, backups, RPO/RTO, recovery, release and monitoring | Approved by owner (2026-11-06) |
| [TD-09 — Detailed API Contracts](09-api-contracts-reservation-and-sync.md) | Customer reservation/status APIs, Branch.Worker command polling and acknowledgements, transaction boundaries, idempotency, security scopes and compatibility | Approved by owner (2026-11-29) |
| [TD-10 — Durable Messaging Data Model](10-durable-messaging-data-model.md) | Logical Outbox/Inbox/ProcessedOperations, BranchCommands, checkpoints, uniqueness, indexes, transaction boundaries and worker leases | Approved by owner (2026-12-09) |
| [TD-11 — Worker Execution and Recovery](11-worker-execution-and-recovery.md) | Central/Branch worker polling, atomic leases, retry classification, idempotent crash recovery, ordering, shutdown and observability | Approved by owner (2026-11-06) |
| [TD-14 — Logical Database Relationships](14-logical-database-relationships.md) | Logical cardinalities updated for unified auth.Users and mutually exclusive Employee/Customer profiles | Approved by owner (2026-11-28) |
| [TD-27 — Clean Architecture and Pragmatic DDD](27-clean-architecture-and-pragmatic-ddd.md) | Dependency direction, Domain/Application/Infrastructure/hosts, pragmatic DDD, project boundaries and testing rules | Approved by owner (2026-11-28) |
| [TD-28 — Solution and Project Structure Blueprint](28-solution-project-structure-blueprint.md) | Exact .NET solution layout, Central/Branch project responsibilities, module folders, dependency rules, EF Core and test boundaries | Approved by owner (2026-11-28) |
| [TD-29 — Unified Identity Account Model](29-identity-persistence-and-separation.md) | One ASP.NET Core Identity user store; exclusive Employee/Customer account type; separate business profiles; role and Offline boundaries | Approved by owner (2026-11-08) |
| [TD-30 — Final Technical Decisions](30-final-technical-decisions.md) | Eight owner-approved decisions covering Offline Identity, stock/refund concurrency, Offline promotions, supplier payments, rounding, promotion stacking and data retention | Approved by owner (2026-11-28) |
| [TD-31 — Owner-Approved Implementation Contracts](31-owner-approved-implementation-contracts.md) | Provider idempotency, split-tender refund allocation, online cash refund handover, Offline promotion/loyalty, supplier allocations, rounding, recovery, concurrency, POS and reporting contracts | Approved by owner (2026-11-28) |
| [TD-54 — Domain-First, EF Core Convention-First Persistence Decision](54-domain-first-ef-core-convention-first.md) | Supersedes physical-schema-first EF implementation gating; defines convention-first model verification and migration workflow | Owner-approved (2026-12-24) |
| [TD-55 — Entity Deletion Policy](55-entity-deletion-policy.md) | Deletion policy for every aggregate: deactivation, restricted delete or hard delete; no Soft Delete | Owner-approved (2026-12-27) |
| [TD-56 — Central Employee Sign-in and Sessions](56-central-employee-sign-in.md) | Cookie with a stored session, per-request permission checks, limits, first administrator and known gaps | Owner-approved (2026-12-27); implemented with TD-58 |
| [TD-57 — Arabic and English Localization](57-arabic-english-localization.md) | Language selection, translation at the API boundary, Domain message codes, bilingual data and staged plan | Owner-approved (2026-12-27); stages 1 and 2 implemented |
| [TD-58 — Employee, Role and Branch Administration](58-organization-administration.md) | Administration API, access rules, last administrator, temporary passwords and permission synchronization | Owner-approved (2026-12-27); implemented |
| [TD-59 — Supplier Administration](59-supplier-administration.md) | Supplier approval and suspension, contacts, dated purchase prices, product identifiers and versioned return terms | Owner-approved (2026-12-28); backend implemented |
| [TD-60 — Purchase Orders](60-purchase-orders.md) | Order numbering, receiving branch, supplier prices, approval revisions, amendment and cancellation | Owner-approved (2026-12-28); backend implemented |
| [TD-61 — Branch Connection, Branch Sign-in and Offline Operation](61-branch-connection-and-offline-operation.md) | Branch key, device activation, branch sign-in, limits without internet and the stages up to receiving | Owner-approved (2026-12-28); stages 1 to 5 implemented |
| [TD-62 — Branch Inventory](62-branch-inventory.md) | Warehouses and locations, opening stock, batches and balances, movements, location transfers and quarantine | Owner-approved (2026-12-29); backend implemented |
| [TD-63 — Purchase Receiving](63-purchase-receiving.md) | Receiving in the branch, excess quantities, the decision of Central, returns of refused excess and sending receipts to Central | Owner-approved (2026-12-29); backend implemented |
| [TD-64 — Selling Prices](64-selling-prices.md) | Price lists, approval and publication, the price that applies, and arrival at the branch | Owner-approved (2026-12-31); backend implemented |
| [TD-65 — Offline Sign-in](65-offline-sign-in.md) | Checking the password in the branch without Central, protection of the data, the clock and wrong attempts | Owner-approved (2026-12-31); backend implemented. The decision about the TPM is postponed |
| [TD-66 — Cashier Shift and Cash Sale](66-cashier-shift-and-cash-sale.md) | Shifts, the drawer, counting cash, cash sales, invoice numbers, the stock they take, and sales and cash differences in Central | Owner-approved (2027-01-01); backend of parts A and B-1 implemented |
| [TD-67 — Databases, Migrations and Sample Data](67-databases-and-migrations.md) | The first databases, updating them, sample data and searching Arabic names | Owner-approved (2027-01-01); implemented for development |

## Next implementation sequence

1. Approve Domain entities and relationships.
2. Implement DbContexts and apply approved shared EF Core conventions.
3. Add necessary strongly typed Fluent API configuration and verify actual EF models.
4. Generate migrations after model verification, review generated SQL, and run SQL Server integration tests.
5. Obtain owner approval before applying migrations. Production preparation and deployment retain their separate security and operational gates.

TD-54 defines the active persistence workflow. TD-14 remains the logical relationship reference. The former table-level physical specifications and physical-schema review artifacts were removed at the owner's direction. Rebuild persistence from the approved Domain and active business decisions; do not treat deleted physical documents as current inputs.