# Phase 9 execution plan

## Baseline

The approved registers contain 210 Central table placements and 125 Branch placements. Explicit EF table configurations covered 24 Central and 24 Branch placements when this plan was written, leaving 287 placements unconfigured. A configured table still needs its keys, indexes, checks and relationships verified before it counts as verified.

**Coverage at 2026-12-21:** 24 Central and 33 Branch placements are configured (57 of 335), so 278 placements remain unconfigured. The three additions in this batch are the Branch POS shift tables listed under Tracking.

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

Branch inventory quarantine, disposal-request and stock-reservation persistence is mapped: `InventoryQuarantines`, `InventoryDisposalRequests`, `InventoryDisposalRequestLines`, `StockReservations` and `StockReservationAllocations`. SQL Server 2025 tests create the five tables, verify the twelve approved CHECK names, `AK_StockReservations_Reservation_Product_Unit` and thirteen local `NO ACTION` foreign keys, then roundtrip a quarantine with its disposal-request line and an accepted reservation with its exact batch allocation, including the helper `ProductId`/`ProductUnitId` allocation tuple. Invalid status and quantity codes, a non-positive disposal quantity, an inconsistent base-unit conversion, deleting a referenced batch and a duplicate order-line reservation are all rejected by SQL Server.

Branch `inventory.StocktakeLocks` is now mapped with its eight approved columns, `PK_StocktakeLocks`, the `rowversion` token and the single local `NO ACTION` foreign key to the `catalog.Products` projection; no CHECK or unique index is approved for this table, and the Central stocktake identifiers plus `WarehouseLocationId` remain correlations without foreign keys. The SQL Server 2025 test asserts the physical catalog, the create/release roundtrip with a changed `rowversion`, and rejection of an unknown product and of deleting a referenced product.

Branch POS shift persistence is mapped: `sales.CashierShifts`, `sales.CashDrawerTransactions` and `sales.CashDrawerReconciliations` under `Pos/Shifts/Persistence`. The mappings follow TD-20 §3.1–3.3 and TD-32G: UUID v4 primary keys, `datetime2(3)` timestamps, `decimal(18,3)` amounts, `rowversion` on the shift and the reconciliation, the approved `CK_CashierShifts_ShiftStatus_Code` and `CK_CashDrawerTransactions_TransactionType_Code` CHECK names, the filtered unique `UX_CashierShifts_CashierEmployeeId` on `ShiftStatus = 1` with the two approved supporting indexes, `UX_CashDrawerReconciliations_CashierShiftId`, and two local `NO ACTION` foreign keys from the drawer rows to the shift. The Domain read-only `CashDrawerTransactions` collection and the `Reconciliation` navigation are wired to their backing fields, and `CalculateExpectedCashAmount` remains Domain behavior rather than a stored column. The SQL Server 2025 test asserts the physical catalog of all three tables, the approved key/CHECK/index names, an open → cash-in → close lifecycle roundtrip with a `-5` reconciliation and a changed `rowversion`, and SQL rejection of a duplicate active shift (2601), an invalid `ShiftStatus`, an invalid `TransactionType`, a duplicate reconciliation and deleting a referenced shift.

Branch inventory still lacks seven placements: `InventoryDisposals`, `InventoryDisposalLines`, `StocktakeFreezeAcknowledgements`, `StockTransferReceiptLines`, `StockTransferBranchEvents`, `ReorderPolicies` and `ExpiryAlertPolicies`. Each remaining item needs an approved disposition before it can be mapped: the disposal execution pair lacks the Domain `InventoryDisposalRequestLineId`/`InventoryDisposalDecisionLineId` references; `StockTransferReceiptLines` lacks Domain `ProductId`/`ProductUnitId` and its approved register rows are split between the §5.1 Branch source table and the §5.2 Central projection under one table name; `StockTransferBranchEvents` has a Domain enum with five values while the approved TD-34 family and both CHECK constraints allow `IN (1,2,3)`; `ReorderPolicies` and `ExpiryAlertPolicies` have no Domain type in either host; and `StocktakeFreezeAcknowledgements` is a Central table whose `org.Branches` principal is still unmapped.

Phase 10 migrations remain subject to the separate approval gate. The repository owner authorizes merges.
