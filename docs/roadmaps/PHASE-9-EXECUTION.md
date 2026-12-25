# Phase 9 — EF Core persistence

## Governing decision

TD-54 adopts the Domain-First, EF Core Convention-First workflow. Domain entities and relationships are the source of truth. EF Core and SQL Server provider conventions define mappings wherever possible; explicit configuration is limited to approved requirements that conventions cannot express.

The former physical-schema registers and audit series are retired and are not implementation gates. Their historical findings must not be treated as current instructions. Retained business and integrity decisions remain governed by the approved Domain and technical-design documents.

## Execution sequence

1. Confirm the approved Domain entities, aggregate boundaries and relationships.
2. Implement the authorized DbContexts and shared conventions.
3. Add only necessary strongly typed Fluent API configuration; preserve integrity rules and avoid shadow properties.
4. Build and inspect the actual EF Core models for both hosts.
5. Generate migrations only after model verification, then review generated SQL.
6. Run database integration tests against an isolated SQL Server database.
7. Obtain owner approval before applying migrations.

## Current status

The previous Phase 9 execution ledger described physical-register-driven configuration and SQL Server test projects. Those configurations and test projects have since been removed at the owner's direction. Their former table counts, test totals and batch blockers are historical and do not describe the current repository state.

Phase 9 is therefore not complete. The next work is to rebuild persistence from the approved Domain under TD-54, in authorized feature slices, and verify each actual EF model. No migration has been generated or applied as part of this documentation cleanup.

## Constraints

- Keep Central and Branch persistence separated.
- Preserve approved Domain invariants, relationships and integrity requirements.
- Do not introduce handwritten SQL, unnecessary abstractions, CQRS or unrelated work.
- Do not create tests or test projects unless the owner requests their restoration.
- Report checks only when their output has actually been observed.
