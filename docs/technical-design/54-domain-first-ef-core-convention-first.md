# TD-54 — Domain-First, EF Core Convention-First Persistence Decision

**Status:** Owner-approved architecture decision (2026-12-24)
**Supersedes:** The former physical-schema-first implementation gate, only where it required an independently designed and approved physical schema before EF Core implementation. The owner later retired the table-level physical-schema documents and their physical audit records; approved business decisions remain subject to the owner-approved Domain.

## Decision

The approved Domain Model is the primary source of truth for persistence structure. EF Core and SQL Server Provider conventions determine mappings wherever possible. Independently completing and approving every physical table, column and mapping is no longer a prerequisite for EF Core implementation.

The implementation sequence is:

1. Approve Domain entities and relationships.
2. Implement DbContexts.
3. Apply already-approved shared EF Core conventions.
4. Add only necessary strongly typed Fluent API configuration.
5. Build and verify EF Core models.
6. Generate migrations after model verification.
7. Review generated migration SQL.
8. Run SQL Server database integration tests.
9. Obtain owner approval and apply migrations.

## Configuration policy

- Prefer conventions for table/column names, SQL types, keys, relationships, nullability and value generation.
- Do not use hardcoded table/column/type names, string-based property/FK/principal-key configuration, string-based backing-field discovery, or unintended shadow properties/FKs.
- Use strongly typed properties and expressions. A real FK property may be added only when supported by the approved Domain relationship and persistence requirement.
- Preserve aggregate encapsulation and convention-discovered private backing fields.
- Keep approved precision, lengths, nullability, indexes, unique constraints, check constraints, referential behavior, and concurrency requirements. Configuration reduction must not weaken integrity.
- Every `DateTime` property is read as UTC through `UtcDateTimeConverter` in shared Infrastructure, registered once in `ConfigureConventions` of both DbContexts, because SQL Server does not store the time kind (owner decision, 2026-12-28). It changes neither the stored value nor the generated schema.
- When a requirement cannot be represented by conventions/strongly typed APIs, document the exact requirement and exception; do not silently change business behavior or integrity.
- Automated architecture tests must inspect source policy and actual EF model metadata, including relationships, shadow state, backing fields, indexes, constraints, and concurrency where relevant.

### Owner-approved exception: filtered unique indexes

The owner approved short `HasFilter` conditions for conditional uniqueness, which EF Core conventions and strongly typed APIs cannot express. Column names inside a condition come from `nameof`. The exception covers only these rules and does not permit handwritten check constraints or other SQL:

| Entity | Rule |
|---|---|
| `ProductBarcode` | An active barcode value is unique across all products. |
| `ProductBarcode` | A product has at most one active primary barcode. |
| `ProductUnit` | A product has at most one inventory base unit. |
| `ProductMedia` | A product has at most one active primary media item. |
| `Warehouse` | A branch has at most one active default warehouse. |
| `BranchAccessSnapshot` | A branch database has at most one active snapshot (TD-41 section 3.3). |

A supplier's single primary contact needs no filtered index: `Supplier.PrimaryContactId` identifies it, so changing it updates one row. It has no foreign key because a circular Supplier/SupplierContact dependency prevents saving both in one `SaveChangesAsync`; the Supplier aggregate enforces that the contact is its own and active.

## Database integrity and migration control

This decision does not remove database integrity requirements or SQL Server compatibility validation. Model verification, migration SQL review and integration tests remain required. Migration generation is part of the new workflow after model verification; applying a migration still requires owner approval. This decision does not authorize production deployment.

**Amendment (TD-67, 2027-01-01):** the first migrations of both databases exist and hold only what the program uses. Applying them to a real server belongs to stage 12 of the execution plan and needs the approval of the owner.

## Superseded workflow references

Prior requirements that Phase 7 must independently finalize and approve all physical schema details before Phase 9 EF Core work are superseded. The owner later directed removal of the remaining table-level physical specifications and physical audit artifacts. TD-14 now records relationship governance only; Domain entities are the relationship source of truth. Any business requirement needed for implementation must be confirmed from an active approved Domain decision. Any conflict discovered while deriving a model or migration must be reported and resolved without silently changing an approved business requirement.
