# Phase 9 execution plan

## Baseline

The approved registers contain 210 Central table placements and 125 Branch placements. Explicit EF table configurations currently cover 24 Central and 24 Branch placements. The remaining 287 placements are unconfigured. A configured table still needs its keys, indexes, checks and relationships verified before it counts as verified.

## Work order

1. Finish the catalog mappings, including request and availability records. Verify typed attribute roundtrips and local relationships.
2. Map the approved inventory and procurement business aggregates and their children. Verify provenance, quantities and local foreign keys.
3. Map pricing, promotions, sales, payments, fulfillment and customer business records in their owning host. Preserve the approved aggregate boundaries.
4. Map remaining business modules and projections. Record any conflict with an approved decision before changing a schema or domain rule.
5. Compare both complete EF relational models against the approved registers and physical specifications. Check table coverage, columns, types, nullability, keys, foreign keys, delete behavior, indexes and checks. Record exclusions only with an approved disposition.
6. Run the Release solution build and relevant unit and isolated SQL Server integration tests. Update the ledger and PR #340 with observed results. Close Phase 9 only when the approved scope is verified.

## Tracking

Expense categories and cash deposits with their lines are mapped in Central. Expense requests, documents, executions and stock increase requests are mapped in Branch. The expense and deposit SQL roundtrips pass. The Central projections and remaining local reference constraints still need implementation and verification.

Central supplier mappings, product availability in both hosts, and Central product requests and decisions are configured. SQL Server roundtrip tests cover these Central slices. Branch request persistence needs reconciliation between the Domain draft timestamp and the submitted-only physical columns. Other business modules and complete relational verification remain open.

The catalog attribute mapping now preserves all four value types and has a SQL Server roundtrip test. The mapped-field test verifies columns only for tables already configured. The full coverage and constraint comparison remain outstanding. The media deactivation audit decision is recorded in TD-52 §33 and its application workflow remains pending.

Phase 10 migrations remain subject to the separate approval gate. The repository owner authorizes merges.
