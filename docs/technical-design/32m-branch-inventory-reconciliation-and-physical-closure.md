# TD-32M — Branch Inventory Reconciliation and Physical Closure Decisions

**Version:** 1.0  
**Status:** Owner-approved design decisions; physical mapping supplement  
**Date:** 2026-11-29  
**Depends on:** TD-18, TD-24, TD-26, TD-31, TD-32E and TD-32L.

## 1. Authority and precedence

Branch remains the sole authority for physical stock, batches, balances and posted movements. Central owns stocktake governance, transfer authorization, variance decisions and read-only projections. No cross-database FK, distributed transaction or direct Central mutation of Branch stock is introduced.

This supplement closes the inventory design gates identified in TD-24 and reconciles TD-18, TD-32E and TD-32L. Where this document explicitly changes a physical mapping, it supersedes the conflicting provisional mapping in TD-32E/TD-32L. All unrelated rules remain unchanged. This is a design specification, not DDL, EF Core code, a migration or permission to deploy.

## 2. One inventory quantity unit

1. Inventory batches, balances, movement lines, reservation allocations, stocktake scope/counts, transfer quantities and variance allocations are expressed in the Product's approved **inventory base unit**.
2. Product selling units remain valid at POS/online order boundaries. Before stock is reserved, issued, received or counted, the Application Layer converts the commercial quantity into the inventory base unit using the approved ProductUnit conversion. It records the commercial unit/quantity in the originating sales/order record; it does not store a second stock balance in the selling unit.
3. The ProductId/ProductUnitId composite relationship must prove that ProductUnitId is the Product's configured inventory base unit for stock-bearing rows. ProductUnit conversions must be valid and versioned/immutable for the transaction snapshot; a later conversion edit must not rewrite historical quantities.
4. For stocktake, ProductUnitId on StocktakeScopeLines is the inventory base unit. ExpectedQuantitySnapshot, CountedQuantity, RecountedQuantity, VarianceQuantity and ApprovedAdjustmentQuantity all use that same unit. A count entered using another unit is converted before submission and the conversion snapshot is retained in the count evidence.
5. The Branch StocktakeLock scope is ProductId + WarehouseLocationId (or all locations when location is NULL); ProductId uniquely identifies its single inventory base unit. Thus a lock cannot miss stock because a caller supplied a different sellable ProductUnitId.
6. Reject a stock-affecting command if its ProductUnitId is not the configured base unit, its conversion is missing/ambiguous, or its conversion version does not match the source operation snapshot.

### 2.1 Commercial-unit conversion snapshots

The Branch StockReservations row stores ProductUnitId as the inventory base unit and Quantity as the reserved base-unit quantity. Add RequestedProductUnitId (the order-line commercial unit), RequestedQuantity (the original commercial quantity), BaseUnitConversionFactorSnapshot decimal(18,6), and ConversionEffectiveFromUtc datetime2(3). The tuple ProductId + RequestedProductUnitId must match the Central order line; ProductId + ProductUnitId must match the Product's inventory base unit. CHECK RequestedQuantity > 0, BaseUnitConversionFactorSnapshot > 0, and Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3). SQL Server ROUND half-way values away from zero; .NET uses MidpointRounding.AwayFromZero. StockReservationAllocations are always in base units and their sum equals Quantity.

The Central StockReservations projection carries the same commercial-unit evidence and base-unit ProductUnitId. Its order-line composite FK uses RequestedProductUnitId, not the base ProductUnitId. This avoids pairing the base unit with a different commercial order-line unit while retaining an auditable conversion snapshot. Reservation creation rejects missing, ambiguous or stale effective conversions.

StocktakeLines and StocktakeRecounts add EnteredQuantity decimal(18,3), EnteredProductUnitId Guid, BaseUnitConversionFactorSnapshot decimal(18,6), and ConversionEffectiveFromUtc datetime2(3). CountedQuantity/RecountedQuantity remain normalized base-unit quantities. When EnteredProductUnitId is the base unit, the factor is exactly 1 and ConversionEffectiveFromUtc is NULL; otherwise the conversion tuple must be effective at the count time and the stored normalized quantity must equal the rounded converted quantity. The entered quantity and conversion snapshot are immutable. The same conversion factor and effective-from timestamp are persisted on the corresponding Central count projection.

## 3. Exact stocktake snapshot and batch detail

### 3.1 Snapshot meaning

ExpectedQuantitySnapshot is the total physical OnHandQuantity at the durable Branch freeze boundary, normalized to the inventory base unit. It includes physically present quantities that are Reserved, Quarantined or OtherUnavailable; these buckets do not make physical goods disappear from a count. They remain separately visible to authorized reconciliation users, never to blind counters.

For each StocktakeScopeLine, the Branch calculates the exact sum of OnHandQuantity across every matching InventoryBatch and WarehouseLocation included by the scope. A NULL location means all eligible locations in that Branch. Central must not derive this value from its potentially stale InventoryBalances projection.

### 3.2 New Central table: inventory.StocktakeScopeLineBatchSnapshots

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeScopeLineBatchSnapshotId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes |
| StocktakeScopeLineId | uniqueidentifier | No | FK → StocktakeScopeLines |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| CentralInventoryBatchId | uniqueidentifier | No | Central projected batch FK, same Branch/Product/base unit |
| CentralWarehouseLocationId | uniqueidentifier | No | Central projected location FK, same Branch |
| OnHandQuantitySnapshot | decimal(18,3) | No | Physical quantity at freeze in inventory base unit |
| ReservedQuantitySnapshot | decimal(18,3) | No | Reserved bucket at freeze in inventory base unit |
| QuarantinedQuantitySnapshot | decimal(18,3) | No | Quarantined bucket at freeze in inventory base unit |
| OtherUnavailableQuantitySnapshot | decimal(18,3) | No | Other unavailable bucket at freeze in inventory base unit |
| UnitCostSnapshot | decimal(18,3) | No | Immutable batch cost per inventory base unit |
| BatchStatusSnapshot | tinyint | No | Batch status at freeze |
| ExpiryDateSnapshot | date | Yes | Batch expiry date |
| SourceBalanceVersion | binary(8) | No | Branch balance rowversion |
| CapturedAtUtc | datetime2(3) | No | Branch freeze time |

Constraints:
- Composite FKs prove the scope line, Branch, Product/base unit, batch and location belong together.
- Unique (StocktakeScopeLineId, CentralInventoryBatchId, CentralWarehouseLocationId).
- All quantity buckets are non-negative and Reserved + Quarantined + OtherUnavailable <= OnHand.
- The sum of OnHandQuantitySnapshot for a scope line must equal its ExpectedQuantitySnapshot exactly. CHECK all quantity snapshots >= 0, UnitCostSnapshot >= 0 and BatchStatusSnapshot IN (1,2,3,4,5). Add alternate key (StocktakeScopeLineId, StocktakeScopeLineBatchSnapshotId) for variance-allocation FKs. Central validates this before transitioning the session to Counting.
- Rows are immutable after freeze acknowledgement. A changed or incomplete payload fails the acknowledgement; it cannot replace an already frozen snapshot.
- The blind counter receives only the scope identity and count instructions, not these snapshot values.

## 4. Variance decisions and batch-level allocations

A variance decision must identify exactly which batch/location balance is changed and the cost treatment. FIFO/FEFO remains the issue-selection policy only; it is not an implicit stocktake variance allocation policy.

### 4.1 New Central table: inventory.StocktakeVarianceDecisionAllocations

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeVarianceDecisionAllocationId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeVarianceDecisionId | uniqueidentifier | No | FK → StocktakeVarianceDecisions |
| StocktakeVarianceCaseId | uniqueidentifier | No | FK → StocktakeVarianceCases |
| StocktakeScopeLineId | uniqueidentifier | No | Same scope line referenced by the variance case |
| StocktakeScopeLineBatchSnapshotId | uniqueidentifier | Yes | Required for existing-batch allocations; NULL for a new adjustment batch |
| AllocationSequence | int | No | Positive order within the decision |
| AllocationType | tinyint | No | DecreaseExistingBatch=1 / IncreaseExistingBatch=2 / IncreaseNewAdjustmentBatch=3 |
| CentralInventoryBatchId | uniqueidentifier | Yes | Required for types 1 and 2; NULL only for type 3 |
| CentralWarehouseLocationId | uniqueidentifier | No | Target location in the stocktake Branch |
| AllocatedQuantity | decimal(18,3) | No | Positive quantity in inventory base unit |
| UnitCostSnapshot | decimal(18,3) | No | Cost per inventory base unit; required for type 3; for types 1/2 must equal frozen batch cost |
| CostBasisCode | tinyint | Yes | Required for type 3; SupplierEvidence=1 / TransferEvidence=2 / CentralApprovedValuation=3 |
| CostBasisReference | nvarchar(300) | Yes | Supporting source/evidence reference |
| NewBatchExpiryDate | date | Yes | Required for expiry-tracked Product when type 3 |
| Reason | nvarchar(500) | Yes | Allocation-specific explanation |

Constraints and validation:
- StocktakeVarianceCases exposes alternate key (StocktakeVarianceCaseId, StocktakeScopeLineId); StocktakeVarianceDecisions exposes alternate key (StocktakeVarianceDecisionId, StocktakeVarianceCaseId).
- Composite FKs (StocktakeVarianceDecisionId, StocktakeVarianceCaseId) → StocktakeVarianceDecisions and (StocktakeVarianceCaseId, StocktakeScopeLineId) → StocktakeVarianceCases; composite FK (StocktakeScopeLineId, StocktakeScopeLineBatchSnapshotId) → StocktakeScopeLineBatchSnapshots using alternate key (StocktakeScopeLineId, StocktakeScopeLineBatchSnapshotId).
- Unique (StocktakeVarianceDecisionId, AllocationSequence); unique (StocktakeVarianceDecisionId, CentralInventoryBatchId, CentralWarehouseLocationId) when CentralInventoryBatchId is not NULL.
- AllocationType 1/2 requires a frozen batch snapshot row and a same-Branch, same-Product, same-base-unit batch/location matching that snapshot; the allocation's cost must equal the snapshot UnitCostSnapshot. Type 3 requires both CentralInventoryBatchId and StocktakeScopeLineBatchSnapshotId NULL and creates a new Branch adjustment batch.
- DecreaseExistingBatch is valid only for a negative variance. IncreaseExistingBatch and IncreaseNewAdjustmentBatch are valid only for a positive variance.
- For a decrease, AllocatedQuantity cannot exceed the batch/location quantity that can safely be removed without making OnHand lower than Reserved + Quarantined + OtherUnavailable. Any conflict must be resolved through the appropriate reservation/quarantine workflow before posting.
- IncreaseExistingBatch retains that batch's immutable UnitCost. IncreaseNewAdjustmentBatch creates a new batch whose OriginalQuantity equals AllocatedQuantity and whose UnitCost equals the explicitly approved UnitCostSnapshot. It carries SourceStocktakeVarianceDecisionAllocationId as unique provenance. Add this nullable correlation field to Branch InventoryBatches and the Central InventoryBatches projection, with a filtered unique index per Branch. No weighted-average cost is introduced.
- CostBasisCode and reference are mandatory for a new adjustment batch; CHECK CostBasisCode IN (1,2,3). The cost basis must be approved in the Central decision. If expiry tracking applies, NewBatchExpiryDate is mandatory and cannot be bypassed.
- The sum of AllocatedQuantity for one decision must equal ApprovedAdjustmentQuantity exactly. Across all successfully posted decisions, cumulative adjusted quantity cannot exceed ABS(VarianceQuantity). The decision cannot be applied if allocation totals, direction, Product/base unit, Branch, location, batch cost or remaining quantity do not match.
- A durable Branch command carries the decision and all allocation rows. Branch posts all affected batches, movement lines, balances, provenance, processed-operation record and Outbox message in one Branch transaction. It acknowledges only after commit. Replay returns the original outcome and cannot post twice.

### 4.2 Partial approvals and unresolved remainder

ApprovedAdjustmentQuantity may be less than ABS(VarianceQuantity), but that decision resolves only the quantity actually approved and posted. The case remains AwaitingDecision while an unapproved remainder exists. The remaining amount is derived as ABS(VarianceQuantity) minus the cumulative quantity successfully posted under approved decisions. A subsequent decision may address only that remainder and cannot be issued while a prior approved command is still unacknowledged.

A case may become Resolved only when the entire variance has been posted or the remaining variance has been explicitly rejected as a final Central decision. A partial approval must never silently close the case or discard its remainder. Decision history remains append-only; the current decision pointer and case status are advanced in the same Central transaction.

## 5. Partial inter-branch transfer receipts

A StockTransferLine may have multiple independently authorized and physically accepted receipt installments. Each installment is a separate receipt fact and creates a separate destination InventoryBatch.

### 5.1 Branch-authoritative table: inventory.StockTransferReceiptLines

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferReceiptLineId | uniqueidentifier | No | PK; UUID v4, generated at destination Branch |
| StockTransferId | uniqueidentifier | No | Central correlation GUID; no cross-DB FK |
| StockTransferLineId | uniqueidentifier | No | Central correlation GUID; no cross-DB FK |
| ProductId | uniqueidentifier | No | Product copied from the authorized Central StockTransferLine; Branch-local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Inventory base unit; Branch-local composite FK (ProductId, ProductUnitId) → catalog.ProductUnits |
| ReceiptAuthorizationId | uniqueidentifier | No | Stable Central authorization for this installment |
| ReceivedQuantity | decimal(18,3) | No | Positive accepted quantity in inventory base unit |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches; one batch per installment |
| InventoryMovementId | uniqueidentifier | No | FK → local InventoryMovements |
| InventoryMovementLineId | uniqueidentifier | No | FK → one matching BranchTransferIn line in InventoryMovementLines |
| ReceivedByEmployeeId | uniqueidentifier | No | Local Branch employee |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Stable idempotency identity |

Constraints:
- Unique ReceiptAuthorizationId and unique OperationId; one Branch receipt fact can be committed for an authorization only once.
- Alternate key `(InventoryMovementLineId, InventoryBatchId, ProductId, ProductUnitId)` on Branch InventoryMovementLines; composite NO ACTION FK `(InventoryMovementLineId, InventoryBatchId, ProductId, ProductUnitId)` from StockTransferReceiptLines proves the selected movement line is the exact line that posted the selected batch/product/unit.
- Unique InventoryBatchId and InventoryMovementLineId, plus alternate key (StockTransferReceiptLineId, InventoryBatchId) and alternate key `AK_StockTransferReceiptLines_Receipt_Product_Unit` on (StockTransferReceiptLineId, ProductId, ProductUnitId).
- Composite NO ACTION FK (InventoryBatchId, ProductId, ProductUnitId) → InventoryBatches(InventoryBatchId, ProductId, ProductUnitId); this proves the destination batch matches the transfer line's Product/Unit. ProductId and ProductUnitId also reference local Branch catalogue projections. InventoryBatches.SourceStockTransferReceiptLineId remains a unique filtered source correlation, validated in the same receipt transaction; no reverse FK is added, avoiding a circular relationship.
- Receipt row, destination InventoryBatch, immutable InventoryMovement/lines, InventoryBalances, Inbox/ProcessedOperations and Outbox event commit atomically. The movement header uses SourceTransactionType=StockTransferReceiptLine, SourceTransactionId=StockTransferReceiptLineId and the same OperationId/OccurredAtUtc/ActorEmployeeId as the receipt row.
- The destination batch OriginalQuantity in inventory base unit equals this installment's ReceivedQuantity and never changes. Its UnitCost is copied from the authorized source batch cost snapshot.
- InventoryBatches.SourceStockTransferLineId remains a non-unique lineage correlation. Add nullable SourceStockTransferReceiptLineId with a unique filtered index; it identifies exactly one installment and is the authoritative one-batch-per-receipt link. Preserve original supplier-receipt lineage where it exists.
- A receipt installment cannot exceed the remaining authorized/dispatched quantity unless a separate Central over-receipt exception explicitly authorizes it.

### 5.2 Central synchronized table: inventory.StockTransferReceiptLines

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CentralStockTransferReceiptLineId | uniqueidentifier | No | Central-generated PK; UUID v4 |
| StockTransferId | uniqueidentifier | No | FK → Central StockTransfers |
| StockTransferLineId | uniqueidentifier | No | Composite FK → StockTransferLines |
| DestinationBranchId | uniqueidentifier | No | FK → org.Branches |
| SourceRecordId | uniqueidentifier | No | Branch StockTransferReceiptLineId |
| ProductId | uniqueidentifier | No | FK → Central catalog.Products |
| ProductUnitId | uniqueidentifier | No | Composite FK (ProductId, ProductUnitId) → Central catalog.ProductUnits |
| ReceiptAuthorizationId | uniqueidentifier | No | Same Central authorization |
| ReceivedQuantity | decimal(18,3) | No | Branch accepted quantity in inventory base unit |
| CentralDestinationInventoryBatchId | uniqueidentifier | No | Central projected batch FK, same destination Branch/Product/base unit |
| CentralInventoryMovementId | uniqueidentifier | No | Central projected movement FK, same destination Branch |
| CentralInventoryMovementLineId | uniqueidentifier | No | Central projected movement-line FK, same movement/batch/quantity |
| SourceOperationId | uniqueidentifier | No | Branch operation identity |
| ReceivedAtUtc | datetime2(3) | No | Branch event time |
| SynchronizedAtUtc | datetime2(3) | No | Central receipt time |
| SourceVersion | binary(8) | No | Branch source version |
| RowVersion | rowversion | No | Central projection concurrency |

Constraints:
- Unique (DestinationBranchId, SourceRecordId), unique (DestinationBranchId, SourceOperationId), unique ReceiptAuthorizationId, unique CentralInventoryMovementLineId, and unique (StockTransferLineId, ReceiptAuthorizationId).
- ProductId has a Central-local FK to catalog.Products; (ProductId, ProductUnitId) has a Central-local composite FK to catalog.ProductUnits. Composite FK (CentralDestinationInventoryBatchId, DestinationBranchId, ProductId, ProductUnitId) → Central InventoryBatches proves the exact destination batch belongs to the same Branch/Product/Unit.
- Central InventoryMovementLines exposes alternate key `(CentralInventoryMovementLineId, SourceBranchId, CentralInventoryBatchId, ProductId, ProductUnitId)`. Composite FK `(CentralInventoryMovementLineId, DestinationBranchId, CentralDestinationInventoryBatchId, ProductId, ProductUnitId)` from the Central receipt projection maps DestinationBranchId to the movement line SourceBranchId and proves the movement line posted the same destination batch/product/unit in that Branch.
- Composite FKs prove that the transfer line belongs to the transfer, the destination batch belongs to DestinationBranchId and matches ProductId/ProductUnitId, and the movement belongs to DestinationBranchId.
- One receipt line maps to exactly one destination batch and one exact BranchTransferIn movement line. The movement line quantity and batch must equal the receipt quantity and batch; its source location is NULL and destination location is required. Multiple receipt lines may share a movement header only if each points to its own matching movement line. Different receipt lines may reference the same StockTransferLine but must never reference the same batch or movement line.
- Central projection is read-only and advances only from a newer Branch source version.

### 5.3 Superseded StockTransferLine and event fields

Remove the provisional one-to-one CentralDestinationInventoryBatchId and ReceivedQuantity from StockTransferLines as authoritative stored values. Cumulative received quantity is SUM(StockTransferReceiptLines.ReceivedQuantity); remaining quantity is DispatchedQuantity minus that sum; DifferenceQuantity is derived from the same facts. If a cached aggregate is retained for query performance, it is a rebuildable projection updated in the same Central transaction and never the source of truth.

Remove the filtered unique constraint that permits only one ReceiptApplied event per Branch/StockTransferLine. Each ReceiptApplied event must correlate to exactly one CentralStockTransferReceiptLineId/ReceiptAuthorizationId and Branch OperationId. Add nullable CentralStockTransferReceiptLineId to StockTransferBranchEvents; it is required when EventType=ReceiptApplied and NULL for DispatchApplied/DifferenceObserved. It is a local FK to Central StockTransferReceiptLines. Keep dispatch idempotency once per transfer line. Duplicate replay of the same receipt authorization is idempotent; a new authorization creates a distinct receipt installment.

The transfer header may remain PartiallyReceived while any dispatched line has a positive remaining quantity. It becomes Received only when all dispatched quantities have been accounted for by accepted receipt installments or an explicit Central shortage/difference resolution. Unreceived quantity never becomes destination stock.

## 6. InventoryBatch lifecycle

InventoryBatch status describes the lifecycle of the batch, not the quantity of an individual balance row. Exact partial availability is controlled by InventoryBalances and InventoryQuarantines.

| Status | Meaning and entry rule | Exit rule |
|---|---|---|
| Active | Batch may be issued subject to expiry, location and balance buckets | May become Quarantined only when all remaining physical quantity is quarantined; may become Expired, Depleted or Closed only under their rules |
| Quarantined | All remaining physical quantity is quarantined; no sellable quantity remains | Returns to Active only when an authorized release leaves eligible sellable stock; may become Expired or Depleted |
| Expired | Branch-local business date is later than ExpiryDate; no new issue regardless of alert processing | Never returns to Active; may become Depleted then Closed |
| Depleted | Sum of OnHandQuantity across every location for the batch is zero and all reservation/quarantine/unavailable quantities are zero | May become Closed; never receives new stock |
| Closed | Explicit terminal archival state after Depleted and all related reservations, quarantines, disposal/return and stocktake workflows are reconciled | No transition out; later physical returns/receipts create a new batch with provenance to the original |

Additional invariants:
- Partial quarantine does not set the entire batch to Quarantined. The quarantined bucket excludes only the affected quantity; the remaining eligible quantity may still be issued while BatchStatus is Active.
- Quarantined is set only when the aggregate physical remainder is fully quarantined. It is not inferred from one InventoryQuarantine row.
- Expiry eligibility is evaluated on every stock-affecting operation using the Branch's configured local business date. A batch is sellable through its local ExpiryDate and ineligible from the following local business date. Never compare expiry to UTC date or rely on a scheduled status update as the only protection.
- Depleted is evaluated from all location balances inside the same Branch transaction that posts the movement; it cannot be set by an isolated InventoryBatch aggregate method.
- Closed requires zero OnHand, Reserved, Quarantined and OtherUnavailable quantities and no active reservation, quarantine, disposal, transfer-receipt or stocktake workflow referencing the batch. Closing is explicit and terminal.
- Status changes use rowversion/conditional updates. A stale status or balance causes full business re-evaluation, not blind retry.

## 7. Inventory movement matrix

The Branch ledger must enforce the following location semantics. Quantities are positive; direction is represented by movement type and location/bucket semantics, not by negative quantities.

| MovementType | SourceLocationId | DestinationLocationId | Required semantic |
|---|---|---|---|
| Receipt | NULL | Required | Add accepted supplier receipt quantity to destination batch/location |
| SaleIssue | Required | NULL | Remove exact issued quantity from batch/location |
| SaleReturn | NULL | Required | Add inspected/accepted return to destination; rejected returns do not post stock |
| LocationTransfer | Required | Required, different from source | Move the same batch between two locations in one Branch transaction |
| BranchTransferOut | Required | NULL | Remove dispatched quantity from source Branch |
| BranchTransferIn | NULL | Required | Add one accepted receipt installment to destination Branch |
| Quarantine | Same location required in both fields | Same location | Move quantity from available bucket to quarantined bucket; OnHand does not change |
| Disposal | Required | NULL | Remove physically destroyed quantity from OnHand and quarantined bucket |
| StocktakeAdjustment | Exactly one of source/destination | Exactly one | Source means decrease; destination means increase; allocation table identifies batch and cost |
| ManualAdjustment | Exactly one of source/destination | Exactly one | Controlled, reasoned decrease/increase; no unapproved negative stock |
| Reversal | Inverse of original line | Inverse of original line | Full exact reversal of one original movement; original movement reference is mandatory |

Add MovementType QuarantineRelease=12:
- SourceLocationId and DestinationLocationId are both required and must identify the same physical location.
- It moves quantity from the quarantined bucket back to available quantity; OnHand does not change.
- It requires an authorized release outcome and must not make expired, closed or otherwise ineligible stock sellable.

Physical mapping additions:
- InventoryMovements adds nullable ReversesInventoryMovementId, local FK to InventoryMovements, required only for Reversal; a filtered unique index permits at most one full reversal per original movement. A reversal must reproduce every original line with equal quantity/cost and inverse location semantics in one transaction. Partial corrections use an explicitly reasoned ManualAdjustment, not a partial Reversal.
- MovementType values are stable tinyint codes: existing values 1–11 retain their meanings; QuarantineRelease=12. Add a named CHECK constraint including 12.
- SaleReturn requires an accepted destination location after inspection. Quarantine/QuarantineRelease use the same physical location and change balance buckets only. StocktakeAdjustment/ManualAdjustment require exactly one location; Reversal is validated against the original movement.
- Every movement line must match its batch ProductId, inventory base ProductUnitId, warehouse and location. Add nullable SourceStocktakeVarianceDecisionAllocationId to InventoryMovementLines; it is required and unique for each StocktakeAdjustment line and is retained in the Central movement-line projection. Batch cost is snapshotted from the actual batch; new adjustment batches use the explicitly approved cost.
- Every movement type posts the corresponding OnHand/reserved/quarantined/other-unavailable delta in the same Branch transaction. No movement may alter only the ledger or only the balance projection.

## 8. SQL concurrency, idempotency and reconciliation

1. All overlapping stocktake lock checks are performed against persisted active locks in the same transaction as the attempted stock mutation. The normalized key is ProductId + location (or whole-product scope); a broad location lock conflicts with every location for that product.
2. Stocktake freeze creates the lock and captures batch/location snapshots atomically. The exact Branch response and hashes are committed before Central enters Counting.
3. Variance allocations, receipt installments, quarantine release and all movement/balance changes use rowversion plus conditional SQL predicates. No EF Core InMemory test substitutes for SQL Server behavior.
4. Every command has a stable OperationId/authorization identity and a durable ProcessedOperations result. Replays return the original outcome; a conflicting payload for the same identity is rejected/quarantined.
5. Reconciliation recomputes OnHand from immutable movements and verifies reservation/quarantine/unavailable buckets independently. It reports mismatches and requires a compensating movement; it never rewrites historical movements or silently overwrites a balance.
6. Central inventory projections retain SourceBranchId, SourceRecordId, SourceVersion and synchronization time. A stale projection is never presented as authoritative stock.

## 9. Required SQL Server 2025 integration tests

- Multiple receipt installments against one StockTransferLine; each creates one batch with immutable OriginalQuantity; aggregate receipt quantity, remaining quantity and difference are correct.
- Duplicate receipt authorization replay, two concurrent receipt authorizations, and receipt racing stocktake freeze or batch closure.
- Stocktake snapshot includes OnHand across reserved/quarantined/unavailable buckets and equals the sum of immutable batch snapshot rows.
- Product selling-unit conversion to base unit, conversion-version mismatch, and a count entered in a non-base unit.
- Partial variance approval leaves the remainder open; subsequent decision applies only the remainder; final rejection/resolution closes correctly.
- Positive variance creates an explicitly costed adjustment batch or increases an identified existing batch; expiry-tracked product cannot bypass expiry date.
- Negative variance cannot reduce OnHand below Reserved + Quarantined + OtherUnavailable; allocation to the wrong batch/location/product/base unit is rejected.
- Partial quarantine leaves unaffected quantity sellable; full quarantine blocks the whole batch; release and disposal races cannot double-use quantity.
- Expiry boundary uses Branch local date, including DST transitions; UTC date does not determine expiry.
- Depleted/Closed transitions racing receipts, returns, reservations and stocktake are serialized.
- All 12 movement types enforce the matrix, including full reversal and QuarantineRelease bucket effects.
- Concurrent POS sale, reservation, transfer receipt, disposal, quarantine release, manual adjustment and stocktake lock conflict.
- Rebuild InventoryBalances from movement/reservation/quarantine facts and verify equality with operational projections.
- Worker/API restart and duplicate Outbox/Inbox delivery do not duplicate physical stock effects.

## 10. Approval and implementation boundary

The owner approved this complete reconciliation package on 2026-11-29. The approved decisions are binding for the subsequent physical schema mapping and implementation.

The Branch/Central schema package is not yet authorized for migrations merely by this approval. TD-32E, TD-32L and the implementation register must be reconciled with this supplement, then the complete Branch and Central table/column/FK/index/status/precision package must receive final physical-schema sign-off. Only then may BranchDbContext, CentralDbContext, EF configurations or initial migrations be created.


## 11. Owner-approved conversion precision alignment — 2026-12-01

All Branch `BaseUnitConversionFactorSnapshot` fields use `decimal(18,6)`, aligned with the canonical TD-26 standard and Central projections. Quantity remains `decimal(18,3)`. This supersedes the provisional `decimal(18,9)` snapshot precision; no higher-precision exception is permitted.

## 12. Stocktake batch-status snapshot code constraint

Central `inventory.StocktakeScopeLineBatchSnapshots.BatchStatusSnapshot` preserves the source Branch `InventoryBatchStatus` at the stocktake freeze boundary. Enforce named CHECK `CK_StocktakeScopeLineBatchSnapshots_BatchStatusSnapshot_Code` with `BatchStatusSnapshot IN (1,2,3,4,5)`. The snapshot must preserve the original code and must not recompute status from current batch state. This constraint is separate from the current-state `CK_InventoryBatches_BatchStatus_Code` allowlist.


## 13. Variance batch-allocation numeric code constraints

Central `inventory.StocktakeVarianceDecisionAllocations` must enforce the two TD-32M code columns with separate named allowlists:

| Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|
| `inventory.StocktakeVarianceDecisionAllocations.AllocationType` | AllocationType | `CK_StocktakeVarianceDecisionAllocations_AllocationType_Code` | `AllocationType IN (1,2,3)` |
| `inventory.StocktakeVarianceDecisionAllocations.CostBasisCode` (nullable) | CostBasisCode | `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_Code` | `CostBasisCode IS NULL OR CostBasisCode IN (1,2,3)` |

Add the separate conditional constraint `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_RequiredForNewAdjustmentBatch` with predicate `AllocationType <> 3 OR CostBasisCode IS NOT NULL`. The code allowlist and the AllocationType-dependent requirement are separate invariants.

`AllocationType` means DecreaseExistingBatch=1, IncreaseExistingBatch=2, IncreaseNewAdjustmentBatch=3. `CostBasisCode` means SupplierEvidence=1, TransferEvidence=2, CentralApprovedValuation=3. These codes do not determine a stock movement by themselves; the approved Central decision and Branch execution rules remain mandatory.



## 16. Inventory reconciliation FK delete-behavior notes — 2026-12-03

TD-32M's stocktake snapshot/variance allocation, transfer receipt installment and disposal execution relationships are split across Central governance projections and Branch physical execution. The approved delete behavior for the same-database relationships in these flows is SQL Server `ON DELETE NO ACTION`, with explicit EF Core `DeleteBehavior.NoAction`; the detailed Central FK matrix is in TD-32L §13 and the Branch-local inventory FK matrix is in TD-32E §12.

The following boundary rules are essential:
- StocktakeScopeLineBatchSnapshots and StocktakeVarianceDecisionAllocations are Central-owned; their composite FKs bind one Stocktake/ScopeLine/VarianceCase/Decision to the exact Branch batch/location projection. Branch stocktake count facts and lock IDs are not cross-database FKs.
- Branch StockTransferReceiptLines link only to the local destination InventoryBatch, InventoryMovement and exact InventoryMovementLine. Central StockTransferBranchEvents reference Central StockTransferReceiptLines and Central InventoryMovements through local Central FKs; Branch source event/movement GUIDs remain correlation values.
- Central InventoryDisposalRequestLines, InventoryDisposalDecisionLines and InventoryDisposalLines enforce their exact same-Branch/request/quarantine/batch/decision composite relationships. Branch InventoryDisposalRequestLines and InventoryDisposalLines reference their local request/disposal/quarantine/batch rows; the Central decision GUID is a correlation in Branch.
- InventoryMovements.ReversesInventoryMovementId is a local self-FK in each database copy only where that movement row exists locally. A Branch movement never references a Central movement by SQL, and vice versa.
- Central projection child rows use Central-generated parent projection keys, not Branch source GUIDs. Parent-before-child synchronization and source identity uniqueness remain required.

This supplement records relationship boundaries only. It does not change inventory ownership, quantity semantics, synchronization, or transaction behavior; it does not verify generated SQL or authorize EF Core, DbContexts, DDL or migrations. The complete Central/Branch physical package remains subject to final row-by-row reconciliation and explicit owner sign-off.
