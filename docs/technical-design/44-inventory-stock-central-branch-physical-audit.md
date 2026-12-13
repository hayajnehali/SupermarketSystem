# TD-44 — Inventory and Stock Central/Branch Physical Audit (Batch 4)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #242 merge (`65dd976f91445bc965bef96233ea4faa3f4dea5d`)  
**Scope:** TD-13 §3.4 Inventory and Stock; TD-14 §5 relationships; TD-18 logical specifications; TD-32E Branch physical rules; TD-32L Central projection/stocktake rules; TD-32M reconciliation and provenance rules.  
**Status:** Inventory/source crosswalk and design reconciliation completed. SQL Server 2025 isolated DDL evidence for F-44-01..03 and the batch-provenance filtered unique indexes is recorded in PRs #301–#304; final verification is subject to the latest CI and merge of PR #304. These tests are not production schema deployment or final schema approval.

## 1. Audit method and limits

This batch checks all Inventory/Stock inventory entries for a detailed source, Central/Branch authority boundaries, batch and movement provenance, Product/ProductUnit integrity, reservation and stocktake scope, transfer installments, quarantine/disposal lifecycle, numeric code constraints and local FK/delete rules.

A specification crosswalk is not proof of deployed SQL behavior. PRs #301–#304 add isolated SQL Server 2025 DDL contract tests for the inventory CHECK, Product/ProductUnit FK, same-batch tuple FK and batch-provenance filtered unique-index rules. They do not inspect or deploy a production schema. EF Core, DbContexts and migrations remain unauthorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 36 Inventory/Stock tables in TD-13 §3.4 have identifiable logical and physical source sections.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `inventory.Warehouses` | TD-18 §3.1 | TD-32L §3.5 |
| 2 | `inventory.WarehouseLocations` | TD-18 §3.2 | TD-32L §3.5 |
| 3 | `inventory.InventoryBatches` | TD-18 §4.1 | TD-32E §§2, 7, 13; TD-32L §§3.1, 10.5, 19, 20 |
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
9. **Delete behavior:** TD-32E Appendix A and TD-32L §19 enumerate local NO ACTION FK policies. Central and Branch copies enforce only their own local relationships.
10. **Code contracts:** Branch source code allowlists are in TD-32E §12 and TD-32L §§17–18 define Central/projection code checks. Unknown source codes must be rejected before advancing a synchronized source version.

## 4. Findings requiring resolution

### F-44-01 — Branch inventory Product/ProductUnit FK parity

**Severity:** High — referential-integrity gap across the Branch stock ledger.

**Disposition — design reconciled (2026-12-05):** Branch Product Catalog projections are mandatory for every Branch database. All inventory tables that store ProductId/ProductUnitId now have explicit local NO ACTION FKs. ProductId references local catalog.Products; `(ProductId, ProductUnitId)` references the Branch ProductUnits alternate key. StockReservations also validates RequestedProductUnitId as a ProductUnit of the same Product. StocktakeLocks.ProductId is a local Product FK; Central stocktake/session/line GUIDs remain correlations.

The exact per-table matrix is in TD-32E Appendix A and the logical relationship map TD-14 §5. StockTransferReceiptLines now carries ProductId/ProductUnitId from the authorized transfer line. No cross-database FK is introduced. SQL Server 2025 contract evidence is in `InventoryProductProjectionFkTests` (PRs #302 and #304), including the commercial RequestedProductUnitId tuple, missing/mismatched parent rejection, and NO ACTION/trusted FK metadata. These are isolated DDL tests, not production schema deployment.

### F-44-02 — Same-batch Product/Unit identity for Branch stock rows

**Severity:** High — stock-ledger correctness risk.

**Disposition — design reconciled (2026-12-05):** Branch InventoryBatches exposes alternate key `AK_InventoryBatches_Batch_Product_Unit` on `(InventoryBatchId, ProductId, ProductUnitId)`. InventoryBalances and InventoryMovementLines reference that exact tuple, not InventoryBatchId alone. StockReservationAllocations adds ProductId/ProductUnitId helper columns and composite FKs to both the matching StockReservations tuple and InventoryBatches tuple, so an allocation cannot reserve a batch belonging to another product/unit. StockTransferReceiptLines uses a composite FK to the exact destination InventoryBatch/Product/Unit tuple. Its source receipt identity remains a unique filtered correlation; no reverse FK is added, avoiding a circular dependency.

The logical/physical contracts are reconciled across TD-18 §§4–9, TD-32E §§7/12, TD-32L §§3/5/10.5 and TD-32M §5. SQL Server 2025 positive/negative composite-FK and NO ACTION evidence is in `InventoryBatchTupleFkTests` (PR #303), covering the alternate key and all five dependent tuple relationships. Contract DDL only; no production schema or EF Core/Migrations claim.

### F-44-03 — Stable names for row-local stock predicates

**Severity:** Medium — physical mapping and source-manifest traceability gap.

**Disposition — design reconciled (2026-12-05):** TD-32E defines 14 Branch row-local quantity CHECKs, TD-32L defines 13 Central projection CHECKs, and TD-32M defines two Central stocktake-snapshot CHECKs. The same logical constraint names are used for Branch/Central copies of the same table. Exact predicates and owning database scopes are recorded in those physical documents and TD-36/TD-37.

**Named constraints:**
- Branch: `CK_InventoryBatches_OriginalQuantity_Positive` — `OriginalQuantity > 0`.
- Branch: `CK_InventoryBatches_UnitCost_NonNegative` — `UnitCost >= 0`.
- Branch: `CK_InventoryBalances_QuantityBuckets_NonNegative` — `OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0`.
- Branch: `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` — `ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity`.
- Branch: `CK_InventoryMovementLines_Quantity_Positive` — `Quantity > 0`.
- Branch: `CK_StockReservations_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Branch: `CK_StockReservations_Quantity_Positive` — `Quantity > 0`.
- Branch: `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` — `BaseUnitConversionFactorSnapshot > 0`.
- Branch: `CK_StockReservations_BaseQuantity_Conversion_Consistent` — `Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3)`.
- Branch: `CK_StockReservationAllocations_AllocatedQuantity_Positive` — `AllocatedQuantity > 0`.
- Branch: `CK_InventoryQuarantines_Quantity_Positive` — `Quantity > 0`.
- Branch: `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Branch: `CK_InventoryDisposalLines_DisposedQuantity_Positive` — `DisposedQuantity > 0`.
- Branch: `CK_StockIncreaseRequests_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Central: `CK_InventoryBatches_OriginalQuantity_Positive` — `OriginalQuantity > 0`.
- Central: `CK_InventoryBatches_UnitCost_NonNegative` — `UnitCost >= 0`.
- Central: `CK_InventoryBalances_QuantityBuckets_NonNegative` — `OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0`.
- Central: `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` — `ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity`.
- Central: `CK_InventoryMovementLines_Quantity_Positive` — `Quantity > 0`.
- Central: `CK_StockReservations_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Central: `CK_StockReservations_Quantity_Positive` — `Quantity > 0`.
- Central: `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` — `BaseUnitConversionFactorSnapshot > 0`.
- Central: `CK_StockReservations_BaseQuantity_Conversion_Consistent` — `Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3)`.
- Central: `CK_InventoryQuarantines_Quantity_Positive` — `Quantity > 0`.
- Central: `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Central: `CK_InventoryDisposalLines_DisposedQuantity_Positive` — `DisposedQuantity > 0`.
- Central: `CK_StockIncreaseRequests_RequestedQuantity_Positive` — `RequestedQuantity > 0`.
- Central: `CK_StocktakeScopeLineBatchSnapshots_QuantityBuckets_NonNegative` — `OnHandQuantitySnapshot >= 0 AND ReservedQuantitySnapshot >= 0 AND QuarantinedQuantitySnapshot >= 0 AND OtherUnavailableQuantitySnapshot >= 0`.
- Central: `CK_StocktakeScopeLineBatchSnapshots_UnitCostSnapshot_NonNegative` — `UnitCostSnapshot >= 0`.

Aggregate reservation sums, availability, disposal caps, stocktake totals, cumulative execution and lock-scope overlap remain transaction/concurrency invariants; they are not misrepresented as row-local CHECKs.

SQL Server 2025 positive/negative tests for all 29 declarations (14 Branch, 13 Central, 2 Central snapshot predicates) are covered by `InventoryRowLocalCheckContractTests` (PR #301) and `InventoryRemainingRowLocalCheckTests` (PR #304). The tests also inspect enabled/trusted metadata. Contract DDL only; not production schema deployment.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for every Branch and Central CHECK, composite FK, filtered unique index and NO ACTION delete action. F-44 CHECK/FK evidence is in PRs #301–#304; batch provenance filtered-unique evidence (NULL allowance, duplicate rejection and Branch-scoped Central uniqueness) is added in PR #304.
- Concurrency tests for POS vs online reservation, stocktake lock acquisition/release, batch/location quarantine, partial disposal, transfer receipt installments, variance adjustment and duplicate/replayed commands.
- Rebuild InventoryBalances from InventoryMovements and compare every Product/unit/location/batch bucket without rewriting the immutable ledger.
- Verify the Branch/Central projection source version advances atomically only after all child rows and code values are valid.
- Verify the exact per-table Product/ProductUnit composite FK parity and the InventoryBatch/Product/Unit alternate-key relationships.
- Full Central/Branch package sign-off and runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Inventory/Stock source crosswalk: **36/36 located**.
- F-44-01: **design reconciled; SQL Server 2025 Product/ProductUnit FK contract evidence in PRs #302 and #304**.
- F-44-02: **design reconciled; SQL Server 2025 same-batch composite-FK contract evidence in PR #303**.
- F-44-03: **all 29 Branch/Central row-local CHECK declarations have positive/negative SQL Server 2025 contract evidence in PRs #301 and #304**.
- Batch provenance filtered unique indexes: **SQL Server 2025 contract evidence added in PR #304**.
- Remaining transaction/concurrency/replay/recovery, balance-ledger rebuild, projection source-version atomicity and full package sign-off remain open; these are not closed by isolated DDL tests.
- EF Core entities/configurations, DbContexts, production DDL and migrations: **still blocked**.

Next audit batch should cover Pricing, Promotions and Coupons using TD-13 §3.5, TD-14 §6, TD-19 and the applicable TD-32 physical supplements. Findings must be recorded before any physical mapping is changed.
