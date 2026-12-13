# TD-32E — Branch Inventory, Batches, Reservations and Stocktake Physical Schema Decisions

**Version:** 0.1  
**Status:** Delegated design approval — approved for physical mapping.  
**Date:** 2026-11-28  
**Depends on:** TD-18, TD-26, TD-30, TD-31 and TD-32.

## 1. Authority

Each Branch database is authoritative only for that Branch's physical stock, batches, balances, movements, reservations, quarantine and execution facts. Central holds synchronized read projections and owns approval workflows; it never directly changes Branch stock.

## 2. Inventory grain and batch cost

1. The operational balance grain is exactly Product + ProductUnit + WarehouseLocation + InventoryBatch.
2. `InventoryBatches.OriginalQuantity` and `UnitCost` are immutable after receipt/transfer posting. Corrections use compensating stock/cost records.
3. `InventoryBalances` is a rebuildable operational projection; `InventoryMovements` is the append-only stock ledger.
4. No weighted-average costing is used. COGS and supplier return values use the actual cost of the exact batch quantities involved.
5. Batch issue order is deterministic:
   - Expiry-tracked product: FEFO by ExpiryDate ascending, then ReceivedAtUtc, then InventoryBatchId.
   - Non-expiry product: FIFO by ReceivedAtUtc ascending, then InventoryBatchId.
6. A batch is unavailable when quarantined, depleted, closed, or past its expiry date. A product's expiry date remains sellable through that Branch's local expiry date; it becomes expired on the following local business date. The Branch time zone comes from its approved Central Branch configuration.
7. A product requiring expiry tracking cannot receive/post a batch without ExpiryDate.

## 3. Atomic inventory balance and movement rules

- Every stock-changing operation checks durable stocktake locks and sellability inside the same Branch transaction.
- A stock issue/reservation must atomically verify `OnHandQuantity - ReservedQuantity - QuarantinedQuantity - OtherUnavailableQuantity >= requested quantity`; negative stock is impossible.
- Use optimistic concurrency (`rowversion`) plus conditional SQL updates. A failed rowversion/quantity predicate causes reload and full business re-evaluation; it is not blindly retried.
- The sale/reservation, exact batch allocations, InventoryMovement header/lines, balance updates and Outbox event commit in one Branch transaction.
- A multi-batch operation is all-or-nothing. If any required batch allocation fails, roll back the entire operation and re-evaluate availability.
- Movement headers and lines are immutable ledger facts. They do not need rowversion; corrections create compensating movements. Mutable balances and batch status use rowversion.
- Use named unique keys on the source business operation/OperationId for effects that must post once. Do not impose a blanket unique OperationId on all movements because one operation may legitimately create multiple movement lines/headers by defined purpose.
- Location-to-location transfer posts source and destination balance effects plus one linked movement in one local transaction.

## 4. Stock reservation policy

1. Every accepted website stock reservation is allocated to exact batch/location rows at acceptance time using the product's FEFO/FIFO rule.
2. `StockReservationAllocations` is required for every Accepted reservation; Pending/Rejected reservations may have no allocations.
3. One reservation may span multiple batches and locations. The sum of active allocation quantities must equal the reservation quantity for an Accepted reservation.
4. Acceptance updates ReservedQuantity for all allocated balance rows and writes reservation/allocation records in one Branch transaction before Central acknowledgement.
5. POS sales and website reservations update the same InventoryBalances rows with conditional concurrency checks; neither can consume stock already reserved by the other.
6. The Central 15-minute checkout/payment lifecycle is authoritative. Branch does not release an accepted reservation based on its own clock. It releases only after a valid Central release/cancel/expiry command or the approved fulfillment completion command.
7. Duplicate reservation requests/commands return the original result by OnlineOrderReservationId/OperationId; they cannot reserve twice.
8. If a reserved batch becomes expired, quarantined or otherwise unavailable before picking, the Branch reports a fulfillment exception. It cannot silently substitute another product or alter the order; any reallocation follows the approved Central workflow and is durably recorded.

## 5. Stocktake freeze and recovery

- Central creates stocktake scope and controls counting/recount/investigation/closure.
- Branch applies durable `inventory.StocktakeLocks` for the exact product/location scope and acknowledges the freeze only after the lock is committed.
- Every stock-changing transaction checks for an overlapping active lock inside its transaction. UI checks alone are insufficient.
- Locks survive worker/API restart and database connection loss. They are not released by timeout or process restart.
- Only an authenticated Central completion/cancellation command releases the scoped lock; duplicate commands are idempotent.
- If Branch cannot confirm lock release or the acknowledgement is ambiguous, Central keeps the stocktake in a non-closed recovery state until the Branch's durable state is reconciled.

## 6. Quarantine, expiry and disposal

- Quarantine moves quantities from available to quarantined state without deleting or rewriting the batch or prior movement history.
- A quarantined quantity cannot be sold or reserved.
- Release from quarantine is a separately authorized stock movement and requires inspection/outcome evidence.
- Disposal requires Central approval and then Branch physical execution. InventoryDisposal and its lines create the stock issue movement atomically at execution.
- Expired quantities are excluded at transaction time based on Branch local business date even if an expiry alert has not yet been generated.
- Disposal and supplier-return quantity caps are checked against the same batch's remaining non-reserved/non-quarantined available quantity in a transaction.

## 7. Branch inventory physical indexes and constraints

- Unique WarehouseCode within Branch; unique WarehouseId + LocationCode.
- At most one active default Warehouse.
- Unique Product + Unit + Location + Batch balance row.
- All balance quantities are non-negative and unavailable components cannot exceed OnHandQuantity.
- Positive original batch quantity, positive movement-line quantity and non-negative batch/unit costs.
- Required Branch-local NO ACTION FKs from InventoryBatches, InventoryBalances, InventoryMovementLines, StockReservations, StockReservationAllocations, StockTransferReceiptLines and StockIncreaseRequests to the read-only Product/ProductUnit projections; StocktakeLocks has a Product FK. Whenever both ProductId and ProductUnitId are stored, use the exact composite ProductUnits(ProductId, ProductUnitId) key. InventoryBalances, InventoryMovementLines and StockReservationAllocations also use exact composite batch/reservation tuple FKs; no conditional “if projection exists” wording remains.
- `InventoryBatches.SourcePurchaseReceiptLineId` is a Branch-local FK when the authoritative `procurement.PurchaseReceiptLines` row exists in the same Branch database. Enforce composite FK `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the receipt-line alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)`, plus a filtered unique index on non-null `SourcePurchaseReceiptLineId`; this gives one receipt line at most one batch and prevents product/unit mismatch. Receipt-line `InventoryBatchId` is not stored, avoiding a circular FK. Central synchronized receipt projections retain the source GUID only as correlation data and do not FK to Branch inventory.
- `SourceStockTransferLineId` and Central order/reservation/command IDs remain correlation GUIDs unless a separately approved local authoritative copy exists; transfer-receipt batch provenance follows its distinct TD-32M contract.
- Filtered/conditional unique keys prevent duplicate reservation acceptance and duplicate source movement posting.
- Stocktake lock scope indexes support product/location overlap checks; use a normalized lock scope model and transactionally enforce overlap.
- Immutable movement rows are append-only; mutable batch/balance rows use rowversion.

## 8. Reconciliation and recovery

- Reconciliation recomputes balances from immutable movements plus active reservation/quarantine state and reports differences before any correction.
- Automated reconciliation does not silently overwrite ledger history or force a balance adjustment; correction is a controlled compensating movement.
- A restart resumes pending commands from durable Inbox/ProcessedOperations and the persisted reservation/stocktake state.
- Central reporting must display last synchronization freshness and cannot represent a stale Branch projection as current.

## 9. Required integration/concurrency tests

- Two concurrent POS sales against the same batch; two concurrent website reservations; POS sale racing website reservation.
- Multi-batch FEFO/FIFO allocation and deterministic tie-breaks.
- Reservation release/consume duplicate command replay.
- Expiry boundary in Branch local time zone and daylight-saving transitions.
- Quarantine/disposal/return racing sale or reservation.
- Stocktake lock racing receipt, sale, transfer, reservation, disposal and adjustment.
- Worker/API restart while stocktake lock and reservations are active.
- Rebuild InventoryBalances from ledger and compare with operational projection.
- No test may use EF Core InMemory as a substitute for SQL Server concurrency behavior.

## 10. Approval record

The owner delegated detailed design decisions on 2026-11-28. This Branch inventory physical design is approved for mapping. Exact SQL conditional-update statements and lock-overlap queries must be implemented and proven with SQL Server 2025 integration tests before production use.


## 11. Approved reconciliation and closure — TD-32M (2026-11-29)

TD-32M is an owner-approved supplement to this Branch physical schema. Incorporate its exact mappings before physical-schema sign-off:

- Stock quantities and stocktake use the Product inventory base unit; stocktake snapshot is physical OnHandQuantity with separate reserved/quarantined/other-unavailable buckets and immutable per-batch/location snapshot rows.
- Add Branch-authoritative StockTransferReceiptLines. Each accepted installment creates one batch and one movement atomically. SourceStockTransferLineId is non-unique; SourceStockTransferReceiptLineId is unique per batch.
- Batch-level stocktake variance allocations identify direction, exact batch/location and cost treatment. Partial approvals retain an open remainder.
- Partial quarantine does not quarantine the whole batch. Depleted is derived from all location balances; expiry uses Branch local business date; Closed is terminal after zero balances and completed workflows.
- Apply the TD-32M movement matrix, add QuarantineRelease=12, and require a full original-movement reference for Reversal.
- Persist and enforce stocktake locks against ProductId + location scope in the same SQL transaction as every stock mutation.

TD-32M supersedes any conflicting provisional single-receipt-per-transfer-line, whole-batch-quarantine or incomplete movement-location rules. SQL Server 2025 integration tests listed in TD-32M are mandatory before production use. This approval remains a design approval, not migration authorization.


## 12. Branch inventory Domain-code constraints

The Branch-authoritative inventory tables must enforce the same code contracts as their Branch Domain enums:

- `inventory.WarehouseLocations.LocationType`: `CK_WarehouseLocations_LocationType_Code`, predicate `LocationType IN (1,2,3,4)`.
- `inventory.InventoryBatches.BatchStatus`: `CK_InventoryBatches_BatchStatus_Code`, predicate `BatchStatus IN (1,2,3,4,5)`.
- `inventory.InventoryMovements.MovementType`: `CK_InventoryMovements_MovementType_Code`, predicate `MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12)`.
- `inventory.StockReservations.ReservationStatus`: `CK_StockReservations_ReservationStatus_Code`, predicate `ReservationStatus IN (1,2,3,4,5,6)`.
- Nullable `inventory.StockReservations.ReleaseReason`: `CK_StockReservations_ReleaseReason_Code`, predicate `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)`.
- `inventory.StockTransferBranchEvents.BranchEventType`: `CK_StockTransferBranchEvents_BranchEventType_Code`, predicate `BranchEventType IN (1,2,3)`.

The nullable ReleaseReason is a code only when a reservation has been released; it is not a required status value. MovementType=12 remains QuarantineRelease and must not be omitted from the CHECK allowlist. Quarantine, disposal-request, stock-increase-request and ExpiryAlertPolicy AlertImportance CHECKs are specified once in TD-32L §18 with their Branch/Central ownership scopes; do not duplicate those named constraints in this supplement.


## 13. TD-32M exact inventory evidence and provenance mapping — 2026-12-03

This section restates the owner-approved TD-32M physical mapping details that must be present in the Branch package and reconciled with TD-18/TD-32L:

1. **Inventory base unit:** All stock-bearing batches, balances, movement lines, reservation allocations, stocktake scope/count/recount quantities, transfer quantities and variance allocations use the Product's inventory base unit. Commercial-unit operations retain RequestedProductUnitId, RequestedQuantity, BaseUnitConversionFactorSnapshot decimal(18,6) and ConversionEffectiveFromUtc. Quantity remains decimal(18,3); normalized conversion uses the approved three-decimal rounding rule.
2. **Reservations:** Branch StockReservations stores ProductUnitId as the inventory base unit, Quantity as base-unit reserved quantity and the commercial-unit conversion snapshot. The tuple ProductId/RequestedProductUnitId must match the Central order line; ProductId/ProductUnitId must match the Product's configured base unit. Exact StockReservationAllocations remain Branch-only and their sum equals the accepted reservation quantity.
3. **Stocktake counts:** StocktakeLines and StocktakeRecounts retain immutable EnteredQuantity, EnteredProductUnitId, BaseUnitConversionFactorSnapshot and ConversionEffectiveFromUtc; CountedQuantity/RecountedQuantity are normalized base-unit quantities. The count/recount OperationId is unique and replay-safe.
4. **Variance provenance:** Each StocktakeVarianceDecisionAllocation maps to exactly one Branch stocktake-adjustment movement line through SourceStocktakeVarianceDecisionAllocationId. A new adjustment batch carries the same unique provenance key; existing-batch adjustments do not create a new batch. Apply filtered unique indexes to non-NULL batch provenance and unique movement-line provenance for StocktakeAdjustment.
5. **Receipt installments:** Branch StockTransferReceiptLines is authoritative. Every separately authorized accepted installment creates one immutable receipt-line row, one destination batch and one BranchTransferIn movement line in the same Branch transaction. Enforce unique ReceiptAuthorizationId, OperationId, InventoryBatchId and InventoryMovementLineId. The destination batch OriginalQuantity equals the accepted installment quantity. Branch StockTransferBranchEvents also enforces unique OperationId, filtered unique StockTransferReceiptLineId when non-NULL, and one DispatchApplied event per (StockTransferId, StockTransferLineId); multiple ReceiptApplied events remain allowed for separate installments.
6. **Transfer line supersession:** StockTransferLines no longer stores DestinationInventoryBatchId, ReceivedQuantity or DifferenceQuantity. It stores CentralSourceInventoryBatchId, LineNumber and approved/dispatched quantities in the inventory base unit. Received totals, remaining quantity and differences are derived from StockTransferReceiptLines.
7. **Quarantine and disposal:** Partial quarantine affects only the specified quantity/location, not the whole batch status. Disposal request creation atomically reserves each active quarantine by changing it to DisposalRequested; Central rejection releases it. Each disposal execution line references its exact request line and Central decision line; cumulative partial executions cannot exceed the approved quantity.
8. **Batch lifecycle and movements:** Depleted is derived from all location balances; expiry uses Branch local business date; Closed is terminal only after zero balances and completed workflows. The TD-32M movement matrix is authoritative, including QuarantineRelease=12 and full-original-movement linkage for Reversal.

These are documentation and mapping reconciliations only. Branch SQL Server 2025 concurrency, filtered-unique-index, projection, idempotency and recovery tests remain mandatory before implementation sign-off. No DbContext, EF configuration, DDL or migration is created by this addendum.



## Appendix A — Branch Inventory FK delete-behavior audit — 2026-12-03

The following matrix records only Branch-local FKs explicitly defined by TD-18, TD-32E and TD-32M. Every enumerated relationship uses SQL Server `ON DELETE NO ACTION`; future EF Core configurations must explicitly set `DeleteBehavior.NoAction`. No enumerated FK uses cascade, set-null or set-default. Branch databases do not reference Central tables through SQL FKs.

| Dependent Branch table / FK | Referenced Branch table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `inventory.WarehouseLocations.WarehouseId` | `inventory.Warehouses.WarehouseId` | Required | NO ACTION |
| `inventory.InventoryBatches.WarehouseId` | `inventory.Warehouses.WarehouseId` | Required | NO ACTION |
| `inventory.InventoryBatches.SourcePurchaseReceiptLineId, ProductId, ProductUnitId` | `procurement.PurchaseReceiptLines(PurchaseReceiptLineId, ProductId, ProductUnitId)` | Optional composite FK; filtered unique SourcePurchaseReceiptLineId | NO ACTION |
| `inventory.InventoryBatches.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.InventoryBatches.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK to the approved unique alternate key `(ProductId, ProductUnitId)` | NO ACTION |
| `inventory.InventoryBalances.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.InventoryBalances.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.InventoryBalances.InventoryBatchId, ProductId, ProductUnitId` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK to `AK_InventoryBatches_Batch_Product_Unit` | NO ACTION |
| `inventory.InventoryMovementLines.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.InventoryMovementLines.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.InventoryMovementLines.InventoryBatchId, ProductId, ProductUnitId` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK to `AK_InventoryBatches_Batch_Product_Unit` | NO ACTION |
| `inventory.StockReservations.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.StockReservations.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK for inventory base unit | NO ACTION |
| `inventory.StockReservations.ProductId, RequestedProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK for commercial requested unit | NO ACTION |
| `inventory.StockReservationAllocations.ProductId` | `catalog.Products.ProductId` | Required helper-tuple FK | NO ACTION |
| `inventory.StockReservationAllocations.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite helper-tuple FK | NO ACTION |
| `inventory.StockReservationAllocations.StockReservationId, ProductId, ProductUnitId` | `inventory.StockReservations(StockReservationId, ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.StockReservationAllocations.InventoryBatchId, ProductId, ProductUnitId` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.StocktakeLocks.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.StockTransferReceiptLines.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.StockTransferReceiptLines.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.StockTransferReceiptLines.InventoryBatchId, ProductId, ProductUnitId` | `inventory.InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)` | Required composite FK to exact destination batch | NO ACTION |
| `inventory.StockIncreaseRequests.ProductId` | `catalog.Products.ProductId` | Required Branch-local projection FK | NO ACTION |
| `inventory.StockIncreaseRequests.ProductId, ProductUnitId` | `catalog.ProductUnits(ProductId, ProductUnitId)` | Required composite FK | NO ACTION |
| `inventory.InventoryBalances.WarehouseLocationId` | `inventory.WarehouseLocations.WarehouseLocationId` | Required | NO ACTION |
| `inventory.InventoryBalances.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.InventoryMovements.ReversesInventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Optional self-FK; required only for full Reversal | NO ACTION |
| `inventory.InventoryMovementLines.InventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Required | NO ACTION |
| `inventory.InventoryMovementLines.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.InventoryMovementLines.SourceLocationId` | `inventory.WarehouseLocations.WarehouseLocationId` | Optional | NO ACTION |
| `inventory.InventoryMovementLines.DestinationLocationId` | `inventory.WarehouseLocations.WarehouseLocationId` | Optional | NO ACTION |
| `inventory.StockReservationAllocations.StockReservationId` | `inventory.StockReservations.StockReservationId` | Required | NO ACTION |
| `inventory.StockReservationAllocations.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.StockReservationAllocations.WarehouseLocationId` | `inventory.WarehouseLocations.WarehouseLocationId` | Required | NO ACTION |
| `inventory.StockTransferReceiptLines.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required, UNIQUE per receipt installment | NO ACTION |
| `inventory.StockTransferReceiptLines.InventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Required | NO ACTION |
| `inventory.StockTransferReceiptLines.InventoryMovementLineId` | `inventory.InventoryMovementLines.InventoryMovementLineId` | Required; exact BranchTransferIn line | NO ACTION |
| `inventory.InventoryQuarantines.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.InventoryQuarantines.WarehouseLocationId` | `inventory.WarehouseLocations.WarehouseLocationId` | Required | NO ACTION |
| `inventory.InventoryDisposalRequestLines.InventoryDisposalRequestId` | `inventory.InventoryDisposalRequests.InventoryDisposalRequestId` | Required | NO ACTION |
| `inventory.InventoryDisposalRequestLines.InventoryQuarantineId` | `inventory.InventoryQuarantines.InventoryQuarantineId` | Required | NO ACTION |
| `inventory.InventoryDisposalRequestLines.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.InventoryDisposalLines.InventoryDisposalId` | `inventory.InventoryDisposals.InventoryDisposalId` | Required | NO ACTION |
| `inventory.InventoryDisposalLines.InventoryDisposalRequestLineId` | `inventory.InventoryDisposalRequestLines.InventoryDisposalRequestLineId` | Required | NO ACTION |
| `inventory.InventoryDisposalLines.InventoryBatchId` | `inventory.InventoryBatches.InventoryBatchId` | Required | NO ACTION |
| `inventory.InventoryDisposalLines.InventoryQuarantineId` | `inventory.InventoryQuarantines.InventoryQuarantineId` | Required | NO ACTION |
| `fulfillment.DeliveryReturnInspections.InventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Optional Branch-local FK when returned goods go back to sellable stock (F-48-01) | NO ACTION |
| `fulfillment.DeliveryReturnInspections.InventoryQuarantineId` | `inventory.InventoryQuarantines.InventoryQuarantineId` | Optional Branch-local FK when returned goods are isolated (F-48-01) | NO ACTION |

Branch catalogue projections are part of the approved Branch database inventory; ProductId/ProductUnitId references listed in this matrix are mandatory local FKs, not conditional relationships. All use NO ACTION. `StocktakeLocks.ProductId` is a local Product FK; StocktakeId and StocktakeScopeLineId remain Central correlation GUIDs. StockTransferReceiptLines carries ProductId/ProductUnitId and references the exact batch tuple; the reverse batch-to-receipt-line FK is intentionally not added because it would create a circular relationship with StockTransferReceiptLines.InventoryBatchId. SourceStockTransferLineId, Central order/reservation/command IDs, stocktake governance IDs, Central decisions and Branch context IDs are correlations unless a same-Branch authoritative target is explicitly listed above.

### Appendix A.1 — Retention boundary

Batches, balances, movement ledger rows, reservation allocations, quarantine/disposal evidence and transfer receipt evidence are not physically deleted through ordinary workflows. Corrections use compensating movements, state transitions or new execution records. NO ACTION protects referenced history; it does not replace stock quantity caps, concurrency predicates, stocktake locks or transactional atomicity.

This closes only the documentation-level delete-action mapping for the explicitly enumerated Branch inventory FKs. It does not verify generated SQL, deployed constraints, EF Core mappings or SQL Server concurrency tests, and does not authorize DbContexts, DDL or migrations.


## Appendix B — Supplier-return provenance and stock reservation alignment

Branch inventory.InventoryBatches must expose alternate key (InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId) so procurement.SupplierReturnLines can prove exact original batch/receipt/product/unit identity through a composite local FK. This is in addition to, not a replacement for, the existing batch-to-receipt-line composite FK.

Supplier-return requests reserve quantity against the batch. The active reservation total is derived from SupplierReturnLines under parent SupplierReturns statuses Requested, UnderReview, Approved and Prepared. Return availability uses the sum of batch InventoryBalances across locations: OnHand minus Reserved, Quarantined and OtherUnavailable, minus active supplier-return reservations. Prior sales, transfers, disposal and handed-over supplier returns are already reflected in ledger-backed OnHand and are not deducted twice. All competing stock mutations acquire the same batch-level serialization lock and include active supplier-return reservations. Handover posts the stock issue and changes the return status atomically; rejected requests release their reservation atomically with the status transition.

This does not add a new inventory table or change stock ownership. It documents the shared Branch transaction boundary required by TD-17 §16 and TD-32C §20.


## Appendix C — Branch inventory row-local quantity CHECK contracts

The following named constraints apply to Branch-owned rows. They are row-local SQL Server CHECKs; aggregate reservation/disposal limits, stock availability, cumulative execution and stocktake-lock overlap remain transaction/concurrency rules and are not represented as CHECKs.

| Table | Named CHECK | Exact predicate |
|---|---|---|
| `InventoryBatches` | `CK_InventoryBatches_OriginalQuantity_Positive` | `OriginalQuantity > 0` |
| `InventoryBatches` | `CK_InventoryBatches_UnitCost_NonNegative` | `UnitCost >= 0` |
| `InventoryBalances` | `CK_InventoryBalances_QuantityBuckets_NonNegative` | `OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0` |
| `InventoryBalances` | `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` | `ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity` |
| `InventoryMovementLines` | `CK_InventoryMovementLines_Quantity_Positive` | `Quantity > 0` |
| `StockReservations` | `CK_StockReservations_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
| `StockReservations` | `CK_StockReservations_Quantity_Positive` | `Quantity > 0` |
| `StockReservations` | `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` | `BaseUnitConversionFactorSnapshot > 0` |
| `StockReservations` | `CK_StockReservations_BaseQuantity_Conversion_Consistent` | `Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3)` |
| `StockReservationAllocations` | `CK_StockReservationAllocations_AllocatedQuantity_Positive` | `AllocatedQuantity > 0` |
| `InventoryQuarantines` | `CK_InventoryQuarantines_Quantity_Positive` | `Quantity > 0` |
| `InventoryDisposalRequestLines` | `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
| `InventoryDisposalLines` | `CK_InventoryDisposalLines_DisposedQuantity_Positive` | `DisposedQuantity > 0` |
| `StockIncreaseRequests` | `CK_StockIncreaseRequests_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
