# Phase 9 execution plan

## Baseline

The approved registers contain 210 Central table placements and 125 Branch placements. Explicit EF table configurations covered 24 Central and 24 Branch placements when this plan was written, leaving 287 placements unconfigured. A configured table still needs its keys, indexes, checks and relationships verified before it counts as verified.

**Coverage at 2026-12-21:** 24 Central and 29 Branch placements are configured (53 of 335), so 282 placements remain unconfigured. The five additions in this batch are the Branch inventory tables listed under Tracking.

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

Branch inventory quarantine, disposal-request and stock-reservation persistence is mapped: `InventoryQuarantines`, `InventoryDisposalRequests`, `InventoryDisposalRequestLines`, `StockReservations` and `StockReservationAllocations`. SQL Server 2025 tests create the five tables, verify the twelve approved CHECK names, `AK_StockReservations_Reservation_Product_Unit` and thirteen local `NO ACTION` foreign keys, then roundtrip a quarantine with its disposal-request line and an accepted reservation with its exact batch allocation, including the helper `ProductId`/`ProductUnitId` allocation tuple. Invalid status and quantity codes, a non-positive disposal quantity, an inconsistent base-unit conversion, deleting a referenced batch and a duplicate order-line reservation are all rejected by SQL Server. Branch inventory still lacks the eight `InventoryDisposals`, `InventoryDisposalLines`, `StocktakeLocks`, `StocktakeFreezeAcknowledgements`, `StockTransferReceiptLines`, `StockTransferBranchEvents`, `ReorderPolicies` and `ExpiryAlertPolicies` placements.

Phase 10 migrations remain subject to the separate approval gate. The repository owner authorizes merges.
