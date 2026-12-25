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
- When a requirement cannot be represented by conventions/strongly typed APIs, document the exact requirement and exception; do not silently change business behavior or integrity.
- Automated architecture tests must inspect source policy and actual EF model metadata, including relationships, shadow state, backing fields, indexes, constraints, and concurrency where relevant.

## Database integrity and migration control

This decision does not remove database integrity requirements or SQL Server compatibility validation. Model verification, migration SQL review and integration tests remain required. Migration generation is part of the new workflow after model verification; applying a migration still requires owner approval. This decision does not authorize production deployment.

## Superseded workflow references

Prior requirements that Phase 7 must independently finalize and approve all physical schema details before Phase 9 EF Core work are superseded. The owner later directed removal of the remaining table-level physical specifications and physical audit artifacts. TD-14 now records relationship governance only; Domain entities are the relationship source of truth. Any business requirement needed for implementation must be confirmed from an active approved Domain decision. Any conflict discovered while deriving a model or migration must be reported and resolved without silently changing an approved business requirement.
