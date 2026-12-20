# Phase 9 execution plan

## Baseline

The approved registers contain 210 Central table placements and 125 Branch placements. Explicit EF table configurations currently cover 11 Central and 19 Branch placements. The remaining 305 placements are unconfigured. A configured table still needs its keys, indexes, checks and relationships verified before it counts as verified.

## Work order

1. Finish the catalog mappings, including request and availability records. Verify typed attribute roundtrips and local relationships.
2. Map the approved inventory and procurement business aggregates and their children. Verify provenance, quantities and local foreign keys.
3. Map pricing, promotions, sales, payments, fulfillment and customer business records in their owning host. Preserve the approved aggregate boundaries.
4. Map remaining business modules and projections. Record any conflict with an approved decision before changing a schema or domain rule.
5. Compare both complete EF relational models against the approved registers and physical specifications. Check table coverage, columns, types, nullability, keys, foreign keys, delete behavior, indexes and checks. Record exclusions only with an approved disposition.
6. Run the Release solution build and relevant unit and isolated SQL Server integration tests. Update the ledger and PR #340 with observed results. Close Phase 9 only when the approved scope is verified.

## Tracking

The catalog attribute mapping now preserves all four value types and has a SQL Server roundtrip test. The mapped-field test verifies columns only for tables already configured. The full coverage and constraint comparison remain outstanding. The media deactivation audit decision is recorded in TD-52 §33 and its application workflow remains pending.

Phase 10 migrations remain subject to the separate approval gate. The repository owner authorizes merges.
