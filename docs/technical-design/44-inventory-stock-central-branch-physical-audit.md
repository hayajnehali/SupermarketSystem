# TD-44 — Inventory and Stock Central/Branch Physical Audit (Batch 4)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #242 merge (`65dd976f91445bc965bef96233ea4faa3f4dea5d`)  
**Scope:** TD-13 §3.4 Inventory and Stock; TD-14 §5 relationships; TD-18 logical specifications; TD-32E Branch physical rules; TD-32L Central projection/stocktake rules; TD-32M reconciliation and provenance rules.  
**Status:** Inventory/source crosswalk and targeted integrity review completed; findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch checks all Inventory/Stock inventory entries for a detailed source, Central/Branch authority boundaries, batch and movement provenance, Product/ProductUnit integrity, reservation and stocktake scope, transfer installments, quarantine/disposal lifecycle, numeric code constraints and local FK/delete rules.

A specification crosswalk is not proof of deployed SQL behavior. No SQL Server 2025 catalog or isolated integration database was available for this review. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 36 Inventory/Stock tables in TD-13 §3.4 have identifiable logical and physical source sections.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `inventory.Warehouses` | TD-18 §3.1 | TD-32L §3.5 |
| 2 | `inventory.WarehouseLocations` | TD-18 §3.2 | TD-32L §3.5 |
| 3 | `inventory.InventoryBatches` | TD-18 §4.1 | TD-32E §§2, 7, 13; TD-32L §§3.1, 10.5 |
| 4 | `inventory.InventoryBalances` | TD-18 §4.2 | TD-32E §3; TD-32L §3.3 |
| 5 | `inventory.InventoryMovements` | TD-18 §5.1 | TD-32E §3; TD-32L §3.2 |
| 6 | `inventory.InventoryMovementLines` | TD-18 §5.2 | TD-32E §3; TD-32L §3.2 |
| 7 | `inventory.StockReservations` | TD-18 §6.1 | TD-32E §4; TD-32M §§2, 2.1; TD-32L §3.4 |
| 8 | `inventory.StockReservationAllocations` | TD-18 §6.2 | TD-32E §4 |
| 9 | `inventory.Stocktakes` | TD-18 §7.1 | TD-32L §4.1 |
| 10 | `inventory.StocktakeScopeLines` | TD-18 §7.2 | TD-32L §4.2 |
| 11 | `inventory.StocktakeScopeLineBatchSnapshots` | TD-18 §7.6 | TD-32M §3.2; TD-32L §4.3 |
| 12 | `inventory.StocktakeFreezeAcknowledgements` | TD-18 §7.5 | TD-32L §4.3 |
| 13 | `inventory.StocktakeLocks` | TD-18 §7.5 | TD-32E §5 |
| 14 | `inventory.StocktakeAssignments` | TD-18 §7.3 | TD-32L §4.4 |
| 15 | `inventory.StocktakeLines` | TD-18 §7.3 | TD-32L §4.5 |
| 16 | `inventory.StocktakeRecounts` | TD-18 §7.4 | TD-32L §4.5 |
| 17 | `inventory.StocktakeVarianceCases` | TD-18 §7.4 | TD-32L §4.6 |
| 18 | `inventory.StocktakeVarianceDecisions` | TD-18 §7.4 | TD-32L §4.6 |
| 19 | `inventory.StocktakeVarianceDecisionAllocations` | TD-18 §7.7 | TD-32M §4.1; TD-32L §4.6 |
| 20 | `inventory.StocktakeSessionEvents` | TD-18 §7.5 | TD-32L §4.6 |
| 21 | `inventory.StockTransfers` | TD-18 §8.1 | TD-32L §5.1 |
| 22 | `inventory.StockTransferLines` | TD-18 §8.1 | TD-32L §5.2; TD-32M §5.3 |
| 23 | `inventory.StockTransferReceiptLines` | TD-18 §8.3 | TD-32M §§5.1, 5.2; TD-32L §5.3 |
| 24 | `inventory.StockTransferBranchEvents` | TD-18 §8.2 | TD-32L §5.3 |
| 25 | `inventory.StockTransferEvents` | TD-18 §8.1 | TD-32L §5.3 |
| 26 | `inventory.InventoryQuarantines` | TD-18 §9.1 | TD-32E §6; TD-32L §§3.4, 18 |
| 27 | `inventory.InventoryDisposalRequests` | TD-18 §9.2 | TD-32L §§3.4, 18 |
| 28 | `inventory.InventoryDisposalRequestLines` | TD-18 §9.2 | TD-32L §3.4 |
| 29 | `inventory.InventoryDisposalDecisions` | TD-18 §9.3 | TD-32L §§3.4, 18 |
| 30 | `inventory.InventoryDisposalDecisionLines` | TD-18 §9.3 | TD-32L §§3.4, 13 |
| 31 | `inventory.InventoryDisposals` | TD-18 §9.4 | TD-32E §6; TD-32L §§3.4, 13 |
| 32 | `inventory.InventoryDisposalLines` | TD-18 §9.4 | TD-32L §§3.4, 13 |
| 33 | `inventory.ReorderPolicies` | TD-18 §9.5 | TD-32L §§6.1, 13 |
| 34 | `inventory.ExpiryAlertPolicies` | TD-18 §9.5 | TD-32L §§6.2, 13, 18 |
| 35 | `inventory.StockIncreaseRequests` | TD-18 §9.6 | TD-32L §§6.3, 13, 18 |
| 36 | `inventory.StockIncreaseRequestDecisions` | TD-18 §9.6 | TD-32L §§6.3, 13, 18 |

**Crosswalk result:** 36/36 Inventory/Stock entries have identifiable logical and physical sources. This does not close the per-table composite-FK parity or SQL Server execution checks.

## 3. Reconciliations confirmed

1. **Authority boundary:** Branch is the sole authority for physical stock, batches, balances and posted movements. Central owns stocktake governance, transfer authorization, variance decisions, replenishment policy and read-only projections. No distributed transaction or cross-database FK is introduced.
2. **Inventory grain and cost:** Stock-bearing quantities use the Product inventory base unit. Batch cost is immutable; weighted-average cost is not used. Balances are projections derived from the movement ledger.
3. **Batch provenance:** Supplier receipt lines create at most one Branch batch through the composite receipt-line/product/unit FK. Transfer receipt installments each create one destination batch and one BranchTransferIn movement line. Stocktake positive adjustment allocations create one uniquely sourced adjustment batch.
4. **Movement integrity:** Movement lines preserve batch and cost evidence. Reversal is a full exact reversal of one original movement; partial corrections use a reasoned adjustment. Quarantine and release preserve physical OnHand and alter availability buckets.
5. **Reservations:** Branch accepts/rejects stock reservations and owns physical exclusion. Accepted reservations require exact base-unit allocation rows. Central owns the 15-minute checkout/payment lifecycle; Branch never releases an accepted reservation based only on its local clock.
6. **Stocktake:** Central controls scope, assignments, blind counts, recounts, variance decisions and release commands. Branch durable locks protect Product/location scope in the same transaction as every stock mutation. Snapshot batch/location facts are immutable after freeze acknowledgement.
7. **Partial transfers:** One StockTransferLine may have multiple separately authorized receipt installments. Each installment has one immutable receipt-line row, one destination batch and one movement line. Received totals are derived from those facts.
8. **Quarantine/disposal:** Partial quarantine affects only the specified quantity/location. Disposal request creation reserves the quarantine; rejection releases it; actual disposal posts stock movement only after approval and physical execution.
9. **Delete behavior:** TD-32E §12 and TD-32L §13 enumerate local NO ACTION FK policies. Central and Branch copies enforce only their own local relationships.
10. **Code contracts:** Branch source code allowlists are in TD-32E §12 and TD-32L §§17–18 define Central/projection code checks. Unknown source codes must be rejected before advancing a synchronized source version.

## 4. Findings requiring resolution

### F-44-01 — Branch inventory Product/ProductUnit FK parity is explicitly incomplete

**Severity:** High — referential-integrity gap across the Branch stock ledger.

TD-13 §3.2 places read-only Product Catalog projections in Branch databases. TD-32B §2.3.1 and TD-32K §8 require the Branch `catalog.ProductUnits` alternate key `(ProductId, ProductUnitId)`. However:

- TD-18 §4.1 says InventoryBatches.ProductId/ProductUnitId have local FKs only “if” a local catalogue projection exists.
- TD-18 §4.2 lists InventoryBalances FKs to WarehouseLocations and InventoryBatches, but does not define the Product/ProductUnit composite FK or a same-batch tuple FK.
- TD-18 §5.2 stores ProductId, ProductUnitId and InventoryBatchId and requires a valid batch/unit/product relationship, but only describes the InventoryBatchId FK.
- TD-18 §6.1 stores both the inventory base ProductUnitId and commercial RequestedProductUnitId without an explicit complete Branch-local ProductUnit FK matrix.
- TD-18 §9.6 stores ProductId/ProductUnitId on StockIncreaseRequests without an explicit Branch-local catalogue FK tuple.
- TD-32E §12.1 explicitly says the exact per-table presence and composite alternate-key parity of Product/ProductUnit projection FKs remains part of the final package audit.

The Branch catalogue projections are already in the approved inventory; the “if a projection exists” condition therefore needs to be reconciled to the actual Branch schema rather than left conditional.

**Required reconciliation:** enumerate every Branch inventory table that stores ProductId, ProductUnitId, RequestedProductUnitId or ProductCategoryId and specify its local FK(s). At minimum, decide and document:

- InventoryBatches → local Products(ProductId) and ProductUnits(ProductId, ProductUnitId).
- InventoryBalances → local Product/ProductUnit and an exact batch tuple FK.
- InventoryMovementLines → local Product/ProductUnit and an exact batch tuple FK.
- StockReservations → local Product/ProductUnit for both base and requested commercial units, while retaining Central order-line GUID correlation without cross-database FK.
- StockIncreaseRequests and StockTransferReceiptLines → local Product/ProductUnit tuple FKs.
- StocktakeLocks → whether ProductId is a local Product FK or a deliberate Central scope correlation.

Also define an InventoryBatches alternate key `(InventoryBatchId, ProductId, ProductUnitId)` if used by InventoryBalances and InventoryMovementLines. This prevents a balance or movement line from pairing one batch with a different product/unit. Align TD-18, TD-32E §7/§12, TD-32L and TD-14. Do not add any cross-database FK.

### F-44-02 — Same-batch Product/Unit identity is not explicit for Branch balances and movement lines

**Severity:** High — stock-ledger correctness risk.

TD-18 §4.2 defines InventoryBalances with InventoryBatchId, ProductId and ProductUnitId but only a separate FK to InventoryBatches. TD-18 §5.2 similarly defines InventoryMovementLines with InventoryBatchId, ProductId and ProductUnitId and states that the relationship must be valid, without naming a composite FK to prove that the selected batch belongs to that exact ProductId/ProductUnitId tuple. TD-32E §12 lists only the single-column InventoryBatchId FKs for these tables.

**Required reconciliation:** explicitly decide the database-enforced tuple. The recommended Branch-local key is an alternate key on InventoryBatches `(InventoryBatchId, ProductId, ProductUnitId)`, referenced by composite FKs from InventoryBalances and InventoryMovementLines. Confirm whether the same tuple must also be enforced in any other Branch dependent table. Preserve the existing receipt-line and transfer-installment provenance keys; this is an additional consistency relationship, not a replacement.

### F-44-03 — Several row-local stock predicates lack stable CHECK names

**Severity:** Medium — physical mapping and source-manifest traceability gap.

TD-26 §2 defines stable CHECK naming and §7 requires row-local database checks where possible. The Inventory specifications state these row-local predicates without assigning deterministic names in TD-18/TD-32E/TD-32M:

- InventoryBatches.OriginalQuantity > 0 and UnitCost >= 0.
- InventoryBalances: all quantity buckets >= 0 and Reserved + Quarantined + OtherUnavailable <= OnHand.
- InventoryMovementLines.Quantity > 0.
- StockReservation requested/base-unit quantity and conversion-factor positivity/equation checks.
- StockReservationAllocations.AllocatedQuantity > 0.
- StocktakeScopeLineBatchSnapshots quantity buckets >= 0 and UnitCostSnapshot >= 0.
- InventoryQuarantines.Quantity > 0.
- InventoryDisposalRequestLines.RequestedQuantity > 0 and InventoryDisposalLines.DisposedQuantity > 0.
- StockIncreaseRequests.RequestedQuantity > 0.

Aggregate/temporal rules such as allocation sums, lock-scope overlap, reservation availability and cumulative disposal/return caps remain transactional; they must not be misrepresented as row-local CHECKs.

**Required reconciliation:** assign stable names and exact predicates for the row-local checks, state which definitions apply independently in Branch and Central projections, and add them to TD-36/TD-37. Keep transaction-only invariants in their explicit concurrency contracts and integration-test matrix.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for every Branch and Central CHECK, composite FK, filtered unique index and NO ACTION delete action.
- Concurrency tests for POS vs online reservation, stocktake lock acquisition/release, batch/location quarantine, partial disposal, transfer receipt installments, variance adjustment and duplicate/replayed commands.
- Rebuild InventoryBalances from InventoryMovements and compare every Product/unit/location/batch bucket without rewriting the immutable ledger.
- Verify the Branch/Central projection source version advances atomically only after all child rows and code values are valid.
- Verify the exact per-table Product/ProductUnit composite FK parity and the InventoryBatch/Product/Unit alternate-key relationships.
- Full Central/Branch package sign-off and runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Inventory/Stock source crosswalk: **36/36 located**.
- Branch/Central authority and stock lifecycle: **documented at source level; SQL/runtime proof pending**.
- F-44-01 through F-44-03: **open; no schema shape changed by this audit**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Pricing, Promotions and Coupons using TD-13 §3.5, TD-14 §6, TD-19 and the applicable TD-32 physical supplements. Findings must be recorded before any physical mapping is changed.
