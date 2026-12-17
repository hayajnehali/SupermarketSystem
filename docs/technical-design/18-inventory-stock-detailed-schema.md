# TD-18 — Detailed Logical Schema: Inventory and Stock

**Version:** 0.1  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Branch-owned physical inventory, warehouse locations, batches/cost, movement ledger and balances, website reservations, stocktaking, inter-branch transfers, quarantine/disposal, reorder thresholds and expiry alerts.  
**Depends on:** Approved BRS Unit 04, approved inventory/transfer/stocktake decisions INV-01–INV-22, TD-03, TD-04, TD-05, TD-09, TD-12, TD-13 and TD-14.

> This is a logical/physical table specification for review, not executable DDL, EF Core source code or a migration. It preserves Central authority for approvals and Branch authority for physical stock. It does not create cross-database FKs or distributed transactions.

## 1. Shared inventory conventions

1. Every table PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
2. All stock-bearing quantities use the Product's configured inventory base unit and `decimal(18,3)`; no float/double. When an order/counter enters a commercial or alternate unit, retain the entered unit and quantity plus immutable `BaseUnitConversionFactorSnapshot decimal(18,6)` and `ConversionEffectiveFromUtc`; normalize to base quantity with the approved three-decimal AwayFromZero midpoint rule. Never recalculate historical quantities from a later conversion definition.
3. Batch cost and historical COGS use `decimal(18,3)` for JOD and are retained per batch/issue; no weighted-average costing.
4. UTC event times use `datetime2(3)`; expiry dates use `date`.
5. Branch is authoritative for its physical stock ledger, batches, balances, reservations, quarantine and actual movement execution. Central has synchronized projections and owns the approved control workflows.
6. A branch database contains only its own stock. Branch A never reads/writes Branch B inventory.
7. No stock-changing operation may bypass the Branch transaction that serializes it against reservations, stocktake locks, sellability, batch availability and other stock movements.
8. Product, ProductUnit and Branch identifiers in a Branch database refer to approved local projections/configuration. Never create a SQL FK to a Central database table.
9. Inventory ledger and audit history are append-only in ordinary workflows. Corrections use compensating movements, not destructive edits.
10. `InventoryBalances` is a controlled projection derived from posted movements/reservations/quarantine. The movement ledger remains the source of historical truth.

## 2. Database placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| Warehouses, WarehouseLocations | Reference/projection | Authoritative |
| InventoryBatches, InventoryMovements, InventoryMovementLines | Immutable synchronized projection | Authoritative |
| InventoryBalances | Consolidated read projection | Authoritative operational projection |
| StockReservations, StockReservationAllocations | Coordination/projection | Authoritative reservation acceptance and stock exclusion |
| Stocktakes, scope, assignments, counts, recounts, variance decisions, session events | Authoritative | No count authority |
| StocktakeLocks | No | Authoritative local movement freeze |
| StocktakeFreezeAcknowledgements | Authoritative acknowledgement record | Sends durable acknowledgement |
| StockTransfers, lines, Central events | Authoritative workflow and physical transfer control | No authority to execute; receives commands and records local physical stock movements/acknowledgements |
| StockTransferBranchEvents | Synchronized history | Branch-originated execution facts |
| InventoryQuarantines | Synchronized projection | Authoritative local quarantine |
| InventoryDisposalRequests/Decisions | Central approval authority | Branch request origin |
| InventoryDisposals/Lines | Synchronized evidence | Authoritative physical disposal evidence |
| ReorderPolicies, ExpiryAlertPolicies | Authoritative policy | Approved local projection |
| StockIncreaseRequests | Central review copy | Branch request origin |
| StockIncreaseRequestDecisions | Authoritative | No |

## 3. Warehouses and locations

### 3.1 `inventory.Warehouses` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| WarehouseId | uniqueidentifier | No | PK; UUID v4 |
| WarehouseCode | nvarchar(30) | No | Unique within Branch |
| Name | nvarchar(120) | No | Warehouse name |
| IsDefault | bit | No | At most one active default warehouse |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique WarehouseCode.
- Filtered unique index for one active default warehouse.
- Branch database is branch-scoped; no FK to Central Branches.

### 3.2 `inventory.WarehouseLocations` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| WarehouseLocationId | uniqueidentifier | No | PK; UUID v4 |
| WarehouseId | uniqueidentifier | No | FK → Warehouses |
| ParentLocationId | uniqueidentifier | Yes | Self-FK for optional nested locations |
| LocationCode | nvarchar(40) | No | Unique within Warehouse |
| Name | nvarchar(120) | No | Location name |
| LocationType | tinyint | No | SalesFloor=1 / Backroom=2 / Refrigerator=3 / Other=4; CHECK LocationType IN (1,2,3,4) |
| IsSellableLocation | bit | No | Whether eligible stock may be sold from this location |
| IsActive | bit | No | Deactivation only |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique WarehouseId + LocationCode.
- FK Warehouse and optional ParentLocation; restrict delete.
- Prevent self-parenting and deeper cycles in application validation.
- Supports branch sales floor, backroom, refrigerators and other approved locations.

## 4. Inventory batches and balances

### 4.1 `inventory.InventoryBatches` — Branch authoritative

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryBatchId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | Product GUID; required Branch-local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Product inventory base-unit GUID; required Branch-local composite FK (ProductId, ProductUnitId) → catalog.ProductUnits |
| WarehouseId | uniqueidentifier | No | FK → Warehouses |
| SourcePurchaseReceiptLineId | uniqueidentifier | Yes | Branch-local source receipt-line GUID; part of the composite FK `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the authoritative `procurement.PurchaseReceiptLines` alternate key; Central synchronized projections retain GUID correlation only and have no FK to Branch inventory |
| SourceStockTransferLineId | uniqueidentifier | Yes | Non-unique source transfer-line lineage correlation |
| SourceStockTransferReceiptLineId | uniqueidentifier | Yes | Unique receipt-installment GUID; one destination batch per accepted installment |
| SourceStocktakeVarianceDecisionAllocationId | uniqueidentifier | Yes | Unique stocktake positive-adjustment provenance; filtered unique index when non-NULL |
| BatchCode | nvarchar(80) | Yes | Supplier/manufacturer batch code when supplied |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| ExpiryDate | date | Yes | Required only if Product.RequiresExpiryTracking |
| OriginalQuantity | decimal(18,3) | No | Accepted quantity initially posted in inventory base unit |
| UnitCost | decimal(18,3) | No | Immutable cost per inventory base unit |
| BatchStatus | tinyint | No | Active=1 / Quarantined=2 / Expired=3 / Depleted=4 / Closed=5; CHECK BatchStatus IN (1,2,3,4,5) |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Apply `CK_InventoryBatches_OriginalQuantity_Positive` (`OriginalQuantity > 0`) and `CK_InventoryBatches_UnitCost_NonNegative` (`UnitCost >= 0`) in Branch and Central copies.
- ExpiryDate is mandatory only for products configured for expiry tracking; non-expiry products may have null expiry.
- Prevent sale issue from expired, quarantined, depleted or otherwise ineligible batches.
- Index ProductId + ExpiryDate + ReceivedAtUtc for FEFO/FIFO selection.
- Batch cost is immutable after receipt posting; cost corrections require an audited compensating workflow, not in-place rewriting.
- Current remaining quantity is represented by InventoryBalances/ledger, not by rewriting OriginalQuantity.
- Enforce alternate key `AK_InventoryBatches_Batch_Product_Unit` on `(InventoryBatchId, ProductId, ProductUnitId)` for same-batch dependent FKs. ProductId has a local FK to Branch catalog.Products; `(ProductId, ProductUnitId)` has a local composite FK to Branch catalog.ProductUnits. Both use NO ACTION.
- `SourcePurchaseReceiptLineId` is nullable for batches not originating from supplier receipt. When non-null, enforce the Branch-local composite FK `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)` on the authoritative Branch `procurement.PurchaseReceiptLines`; add a filtered unique index on `SourcePurchaseReceiptLineId` where it is not null. This enforces product/unit consistency and at most one inventory batch per purchase-receipt line. Each `PurchaseReceiptLine` represents one physical supplier batch; distinct supplier batches require distinct receipt lines, including when they belong to the same purchase-order line. Do not add a reverse `InventoryBatchId` column to `PurchaseReceiptLines`, avoiding a circular FK. Central synchronized receipt projections retain the source GUID as correlation data only; there is no cross-database FK to Branch inventory.
- `SourceStockTransferLineId` is non-unique because one transfer line may have multiple accepted receipt installments. Add a filtered unique index on `SourceStockTransferReceiptLineId` WHERE it IS NOT NULL; each accepted installment maps to exactly one destination `InventoryBatch`. `OriginalQuantity` remains immutable and equals that installment's accepted quantity.
- `SourceStocktakeVarianceDecisionAllocationId` is nullable for ordinary batches and unique when non-NULL; it identifies the single new adjustment batch created by one positive stocktake allocation. Apply the same source-allocation identity to the Central batch projection. TD-32M defines the Branch receipt-line fact and Central projection.

### 4.2 `inventory.InventoryBalances` — Branch operational projection; Central reporting projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryBalanceId | uniqueidentifier | No | PK; UUID v4 |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product inventory base-unit GUID |
| WarehouseLocationId | uniqueidentifier | No | FK → local WarehouseLocations |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches |
| OnHandQuantity | decimal(18,3) | No | Physically held quantity in inventory base unit |
| ReservedQuantity | decimal(18,3) | No | Quantity reserved for approved orders in inventory base unit |
| QuarantinedQuantity | decimal(18,3) | No | Quantity excluded due to quarantine in inventory base unit |
| OtherUnavailableQuantity | decimal(18,3) | No | Other approved non-sellable quantity in inventory base unit |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique ProductId + ProductUnitId + WarehouseLocationId + InventoryBatchId.
- Local NO ACTION FKs to WarehouseLocations and Products; composite NO ACTION FK `(ProductId, ProductUnitId)` → local ProductUnits; composite NO ACTION FK `(InventoryBatchId, ProductId, ProductUnitId)` → `AK_InventoryBatches_Batch_Product_Unit`. The batch tuple prevents a balance from pairing one batch with another product/unit.
- Apply `CK_InventoryBalances_QuantityBuckets_NonNegative` (`OnHandQuantity >= 0 AND ReservedQuantity >= 0 AND QuarantinedQuantity >= 0 AND OtherUnavailableQuantity >= 0`) and `CK_InventoryBalances_UnavailableBuckets_WithinOnHand` (`ReservedQuantity + QuarantinedQuantity + OtherUnavailableQuantity <= OnHandQuantity`) in Branch and Central copies.
- Available quantity is derived as OnHand − Reserved − Quarantined − OtherUnavailable and is additionally constrained by expiry, product status, location sellability and active stocktake locks.
- Balance updates occur in the same Branch transaction as the corresponding movement/reservation/quarantine effect.
- Reconciliation can rebuild this projection from the ledger; it cannot silently change the immutable movement history.

**Owner clarification — Domain boundary (2026-12-16):** Branch `InventoryBalance` remains a Domain `AggregateRoot` so its batch/location quantity buckets and availability invariants are changed through one operational consistency boundary. It remains a controlled current-state projection, not the historical ledger. `InventoryMovements` is still the source of historical truth, and each balance mutation must be staged atomically with its corresponding movement or reservation/quarantine effect. See TD-52 §22.

## 5. Stock movement ledger

### 5.1 `inventory.InventoryMovements` — Branch authoritative; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryMovementId | uniqueidentifier | No | PK; UUID v4 |
| MovementNumber | nvarchar(50) | No | Unique Branch-readable reference if required |
| MovementType | tinyint | No | Receipt=1 / SaleIssue=2 / SaleReturn=3 / LocationTransfer=4 / BranchTransferOut=5 / BranchTransferIn=6 / Quarantine=7 / Disposal=8 / StocktakeAdjustment=9 / ManualAdjustment=10 / Reversal=11 / QuarantineRelease=12; CHECK MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12) |
| SourceTransactionType | nvarchar(80) | No | Stable source aggregate type |
| SourceTransactionId | uniqueidentifier | No | Source transaction GUID |
| OperationId | uniqueidentifier | No | Stable idempotent operation identity |
| OccurredAtUtc | datetime2(3) | No | Business event time |
| RecordedAtUtc | datetime2(3) | No | Persistence time |
| ActorEmployeeId | uniqueidentifier | No | Employee GUID |
| DeviceId | uniqueidentifier | Yes | POS/device GUID where applicable |
| ReasonCode | nvarchar(50) | Yes | Stable reason code |
| ReasonDescription | nvarchar(500) | Yes | Required for Other/manual exceptions |
| CorrelationId | uniqueidentifier | No | Workflow trace |
| ReversesInventoryMovementId | uniqueidentifier | Yes | Local FK to original movement; required only for full Reversal; unique filtered index |
| RowVersion | rowversion | No | Concurrency token |

**Referencing rule (F-48-01):** `fulfillment.DeliveryReturnInspections.InventoryMovementId` in the Branch database has an optional local NO ACTION FK to `InventoryMovements.InventoryMovementId` when returned goods go back to sellable stock. The Central synchronized history copy of a movement is referenced only by same-database Central rows through `(SourceBranchId, SourceRecordId)` keys; no cross-database FK exists.

### 5.2 `inventory.InventoryMovementLines` — Branch authoritative; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryMovementLineId | uniqueidentifier | No | PK; UUID v4 |
| InventoryMovementId | uniqueidentifier | No | FK → InventoryMovements |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product inventory base-unit GUID |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches |
| SourceLocationId | uniqueidentifier | Yes | FK → local WarehouseLocations |
| DestinationLocationId | uniqueidentifier | Yes | FK → local WarehouseLocations |
| Quantity | decimal(18,3) | No | Positive movement quantity in inventory base unit |
| UnitCostSnapshot | decimal(18,3) | No | Batch cost per inventory base unit snapshot |
| LineValue | decimal(18,3) | No | Quantity × cost under approved precision rules |
| SourceStocktakeVarianceDecisionAllocationId | uniqueidentifier | Yes | Required and unique for StocktakeAdjustment lines; NULL for other movement types |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Movement → MovementLines is 1:N.
- Apply `CK_InventoryMovementLines_Quantity_Positive` (`Quantity > 0`) in Branch and Central copies. ProductId has a local NO ACTION FK to Products; `(ProductId, ProductUnitId)` has a local composite NO ACTION FK to ProductUnits; `(InventoryBatchId, ProductId, ProductUnitId)` has a composite NO ACTION FK to `AK_InventoryBatches_Batch_Product_Unit`.
- Receipt/transfer-in requires a destination; issue/transfer-out requires a source; location transfer requires both.
- Sale issue lines retain exact batch and cost references for COGS.
- Composite product consumption is recorded by the sales module and posts corresponding component issue movements.
- Returns, disposal and stocktake/manual adjustments post new movements; posted movement rows are not edited or deleted.
- For StocktakeAdjustment, each movement line carries one unique SourceStocktakeVarianceDecisionAllocationId; every allocation maps to exactly one adjustment movement line and, for a new-batch allocation, one new batch.
- A unique operation/source-purpose key prevents duplicate posting for the same business effect; OperationId remains stable across retries.
- Quarantine and QuarantineRelease require SourceLocationId and DestinationLocationId to identify the same physical location; OnHand does not change, only the available/quarantined buckets. QuarantineRelease=12 requires an authorized release outcome and cannot make expired, closed or otherwise ineligible stock sellable.
- StocktakeAdjustment requires exactly one of SourceLocationId/DestinationLocationId; the source means decrease and destination means increase. Every StocktakeAdjustment line requires its unique SourceStocktakeVarianceDecisionAllocationId.
- Reversal is a full exact reversal of one original movement, with inverse location semantics and equal quantity/cost for every line; ReversesInventoryMovementId is required and unique. Partial corrections use a reasoned ManualAdjustment, not partial Reversal.
- Every movement line must match its batch ProductId, inventory base ProductUnitId, warehouse and location. Every movement posts the corresponding OnHand/reserved/quarantined/other-unavailable delta in the same Branch transaction; never update only the ledger or only the balance projection.

## 6. Website stock reservations

### 6.1 `inventory.StockReservations` — Branch authoritative; Central coordination/projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockReservationId | uniqueidentifier | No | PK; UUID v4 |
| OnlineOrderReservationId | uniqueidentifier | No | Central reservation GUID; no cross-db FK |
| OnlineOrderId | uniqueidentifier | No | Central order GUID; no cross-db FK |
| OnlineOrderLineId | uniqueidentifier | No | Central order line GUID; no cross-db FK |
| ProductId | uniqueidentifier | No | Product GUID; local Branch FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Inventory base unit; local composite FK (ProductId, ProductUnitId) → catalog.ProductUnits |
| RequestedProductUnitId | uniqueidentifier | No | Commercial unit from the Central order line; local composite FK (ProductId, RequestedProductUnitId) → catalog.ProductUnits |
| RequestedQuantity | decimal(18,3) | No | Original commercial order-line quantity; positive |
| BaseUnitConversionFactorSnapshot | decimal(18,6) | No | Immutable conversion factor used for this reservation |
| ConversionEffectiveFromUtc | datetime2(3) | Yes | Required when a non-base commercial unit conversion is used; NULL when requested unit is the base unit |
| Quantity | decimal(18,3) | No | Positive reserved quantity normalized to the inventory base unit |
| ReservationStatus | tinyint | No | Pending=1 / Accepted=2 / Released=3 / Consumed=4 / Rejected=5 / Expired=6; CHECK ReservationStatus IN (1,2,3,4,5,6) |
| RequestedAtUtc | datetime2(3) | No | UTC |
| AcceptedAtUtc | datetime2(3) | Yes | UTC |
| ReleasedAtUtc | datetime2(3) | Yes | UTC |
| ReleaseReason | tinyint | Yes | OrderCancelled=1 / PaymentExpired=2 / FulfillmentComplete=3 / CentralCommand=4 |
| OperationId | uniqueidentifier | No | Idempotency identity |
| RowVersion | rowversion | No | Concurrency token |

### 6.2 `inventory.StockReservationAllocations` — Branch

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockReservationAllocationId | uniqueidentifier | No | PK; UUID v4 |
| StockReservationId | uniqueidentifier | No | Part of composite FK with ProductId/ProductUnitId → StockReservations |
| ProductId | uniqueidentifier | No | Helper integrity tuple; local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Helper inventory-base-unit tuple; local composite FK → catalog.ProductUnits |
| InventoryBatchId | uniqueidentifier | No | Part of composite FK with ProductId/ProductUnitId → InventoryBatches |
| WarehouseLocationId | uniqueidentifier | No | FK → WarehouseLocations |
| AllocatedQuantity | decimal(18,3) | No | Positive batch/location allocation in inventory base unit; Branch CHECK `CK_StockReservationAllocations_AllocatedQuantity_Positive` (`AllocatedQuantity > 0`) |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- `StockReservations` exposes alternate key `AK_StockReservations_Reservation_Product_Unit` on `(StockReservationId, ProductId, ProductUnitId)`.
- `StockReservationAllocations` uses composite NO ACTION FKs `(StockReservationId, ProductId, ProductUnitId)` → StockReservations and `(InventoryBatchId, ProductId, ProductUnitId)` → InventoryBatches `AK_InventoryBatches_Batch_Product_Unit`; it also references local Product/Unit projections. This proves the allocated batch belongs to the exact reservation product/base unit, not merely that both parent IDs exist.
- Unique (OnlineOrderReservationId, OnlineOrderLineId) within the Branch DB; one Branch stock-reservation row exists per order line under the single Central order reservation. Unique (OperationId, OnlineOrderLineId) makes a retried checkout/reservation command idempotent without preventing one order operation from reserving multiple lines.
- RequestedProductUnitId must match the Central order line commercial unit; ProductUnitId must be the Product's configured inventory base unit. Apply `CK_StockReservations_RequestedQuantity_Positive` (`RequestedQuantity > 0`), `CK_StockReservations_Quantity_Positive` (`Quantity > 0`), `CK_StockReservations_BaseUnitConversionFactorSnapshot_Positive` (`BaseUnitConversionFactorSnapshot > 0`) and `CK_StockReservations_BaseQuantity_Conversion_Consistent` (`Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot, 3)`) in Branch and Central copies, using the approved three-decimal AwayFromZero midpoint rule. When RequestedProductUnitId equals ProductUnitId, the factor is exactly 1 and ConversionEffectiveFromUtc is NULL; otherwise the factor/effective timestamp must be valid at reservation time. The Central projection preserves this evidence and uses RequestedProductUnitId for its order-line composite FK.
- Central OrderReservations remains one per confirmed order; Branch StockReservations is 1:N from that Central reservation, with one row per OnlineOrderLineId. Each line reservation → StockReservationAllocations is 1:N when exact batch allocation is used; one line reservation may span multiple batches/locations.
- Sum of active allocations cannot exceed reservation quantity; reservation quantity cannot exceed currently available stock.
- Acceptance, reserved-balance update and durable reservation record commit in one Branch DB transaction before Central acknowledgement.
- POS sale validation and website reservation acceptance serialize against the same Branch stock/reservation state.
- Reservation release/consumption is idempotent; a duplicate central command cannot release or consume twice.
- Central 15-minute reservation/payment lifecycle remains authoritative for website checkout; Branch acceptance is authoritative for physical stock exclusion. Branch must not locally release an accepted reservation merely because its own clock reaches 15 minutes; it releases only after a valid Central release/cancel/expiry command or the approved fulfillment completion event.

## 7. Central stocktaking and Branch freeze

### 7.1 `inventory.Stocktakes` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeId | uniqueidentifier | No | PK; UUID v4 |
| BranchId | uniqueidentifier | No | FK → Central org.Branches |
| StocktakeCode | nvarchar(50) | No | Unique Central reference |
| StocktakeType | tinyint | No | Full=1 / Partial=2 / Surprise=3 |
| StocktakeStatus | tinyint | No | Draft=1 / Freezing=2 / Counting=3 / Recount=4 / Investigation=5 / AwaitingClosure=6 / Closed=7 / Cancelled=8 |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central auth.Users actor |
| FreezeRequestedAtUtc | datetime2(3) | Yes | UTC |
| StartedAtUtc | datetime2(3) | Yes | UTC |
| ClosedAtUtc | datetime2(3) | Yes | UTC |
| CancelledAtUtc | datetime2(3) | Yes | UTC |
| CancellationReason | nvarchar(1000) | Yes | Required if cancelled |
| RowVersion | rowversion | No | Concurrency token |

**Header constraints:** UNIQUE StocktakeCode; alternate key (StocktakeId, BranchId); index (BranchId, StocktakeStatus, CreatedAtUtc); CHECK StocktakeType IN (1,2,3) and StocktakeStatus IN (1,2,3,4,5,6,7,8). Draft has no freeze/start/close timestamps; Freezing requires FreezeRequestedAtUtc and no StartedAtUtc/ClosedAtUtc; Counting/Recount/Investigation/AwaitingClosure require StartedAtUtc and no ClosedAtUtc; Closed requires StartedAtUtc and ClosedAtUtc; Cancelled requires CancelledAtUtc and CancellationReason, which are NULL for every non-cancelled status. Only one active stocktake with overlapping scope may run for a Branch; overlap is checked transactionally against scope lines and active sessions.

### 7.2 `inventory.StocktakeScopeLines` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeScopeLineId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes |
| ProductId | uniqueidentifier | No | Product GUID |
| WarehouseLocationId | uniqueidentifier | Yes | Location GUID; null only when the approved scope means all locations for the product |
| ProductUnitId | uniqueidentifier | No | Product inventory base unit; all expected/count/variance quantities use this unit |
| ExpectedQuantitySnapshot | decimal(18,3) | Yes | Inventory base-unit quantity; NULL until Branch confirms durable freeze; populated before session enters Counting and never shown to the counter |
| ScopeSequence | int | No | Positive deterministic scope order; unique within Stocktake |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 7.3 `inventory.StocktakeAssignments` and `StocktakeLines` — Central

**`StocktakeAssignments`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeAssignmentId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes |
| AssignedEmployeeId | uniqueidentifier | No | Central employee GUID |
| StocktakeScopeLineId | uniqueidentifier | Yes | NULL for session-wide assignment; otherwise scoped to one line in the same Stocktake |
| AssignedAtUtc | datetime2(3) | No | UTC |
| AssignedByUserId | uniqueidentifier | No | Central assigner |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| AssignmentStatus | tinyint | No | Active=1 / Completed=2 / Revoked=3 |
| RowVersion | rowversion | No | Concurrency token |

**`StocktakeLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeLineId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes; supports same-session composite integrity |
| StocktakeScopeLineId | uniqueidentifier | No | FK → StocktakeScopeLines |
| StocktakeAssignmentId | uniqueidentifier | No | FK → StocktakeAssignments |
| EnteredQuantity | decimal(18,3) | No | Original blind count in EnteredProductUnitId |
| EnteredProductUnitId | uniqueidentifier | No | Unit actually used by the counter |
| BaseUnitConversionFactorSnapshot | decimal(18,6) | No | Immutable conversion factor at count time |
| ConversionEffectiveFromUtc | datetime2(3) | Yes | NULL for base-unit count; required for converted commercial unit |
| CountedQuantity | decimal(18,3) | No | Actual blind count normalized to inventory base unit |
| CountedByEmployeeId | uniqueidentifier | No | Assigned Central employee |
| CountedAtUtc | datetime2(3) | No | UTC |
| CountSequence | tinyint | No | Fixed at 1 for the first count |
| DeviceId | uniqueidentifier | Yes | Counting device where applicable |
| OperationId | uniqueidentifier | No | Stable count submission idempotency key |
| RowVersion | rowversion | No | Concurrency token |

### 7.4 `inventory.StocktakeRecounts`, `StocktakeVarianceCases` and `StocktakeVarianceDecisions` — Central

**`StocktakeRecounts`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeRecountId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes; supports same-session composite integrity |
| StocktakeLineId | uniqueidentifier | No | FK → StocktakeLines |
| StocktakeAssignmentId | uniqueidentifier | No | FK → StocktakeAssignments |
| EnteredQuantity | decimal(18,3) | No | Original recount in EnteredProductUnitId |
| EnteredProductUnitId | uniqueidentifier | No | Unit actually used by the counter |
| BaseUnitConversionFactorSnapshot | decimal(18,6) | No | Immutable conversion factor at recount time |
| ConversionEffectiveFromUtc | datetime2(3) | Yes | NULL for base-unit recount; required for converted commercial unit |
| RecountedQuantity | decimal(18,3) | No | Second/subsequent count normalized to inventory base unit |
| RecountedByEmployeeId | uniqueidentifier | No | Assigned Central employee |
| RecountedAtUtc | datetime2(3) | No | UTC |
| RecountSequence | tinyint | No | Starts at 2 |
| Reason | nvarchar(500) | Yes | Required when further recount is authorized |
| OperationId | uniqueidentifier | No | Stable recount submission idempotency key |
| RowVersion | rowversion | No | Concurrency token |

**`StocktakeVarianceCases`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeVarianceCaseId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes; same-session composite integrity |
| StocktakeScopeLineId | uniqueidentifier | No | FK → StocktakeScopeLines |
| FinalCountQuantity | decimal(18,3) | No | Count result submitted for investigation in inventory base unit |
| SystemQuantitySnapshot | decimal(18,3) | No | Expected quantity snapshot in inventory base unit |
| VarianceQuantity | decimal(18,3) | No | Final count minus system quantity in inventory base unit |
| VarianceReasonCode | tinyint | Yes | Damage=1 / Expiry=2 / TheftOrLoss=3 / ReceivingError=4 / SaleError=5 / TransferError=6 / Other=7 |
| OtherReasonDescription | nvarchar(1000) | Yes | Required for Other |
| InvestigationNotes | nvarchar(2000) | Yes | Central investigation |
| CaseStatus | tinyint | No | Open=1 / UnderInvestigation=2 / AwaitingDecision=3 / Resolved=4 |
| CurrentDecisionSequence | int | Yes | Latest effective append-only decision sequence |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`StocktakeVarianceDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeVarianceDecisionId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeVarianceCaseId | uniqueidentifier | No | FK → StocktakeVarianceCases |
| DecisionSequence | int | No | Positive immutable sequence within the variance case |
| Decision | tinyint | No | ApproveAdjustment=1 / RejectAdjustment=2 |
| ApprovedAdjustmentQuantity | decimal(18,3) | Yes | Absolute approved quantity in inventory base unit; required only when approved |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Stable idempotency identity for this decision |
| RowVersion | rowversion | No | Concurrency token |

**Decision history constraints:** UNIQUE (StocktakeVarianceCaseId, DecisionSequence) and UNIQUE OperationId; decision rows are append-only. `StocktakeVarianceCases.CurrentDecisionSequence` identifies the effective decision and is advanced in the same Central transaction as inserting the new decision.

### 7.5 `inventory.StocktakeSessionEvents`, `StocktakeFreezeAcknowledgements` — Central; `StocktakeLocks` — Branch

**`StocktakeSessionEvents`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeSessionEventId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | FK → Stocktakes |
| EventType | tinyint | No | Started=1 / Cancelled=2 / Closed=3 / FreezeRequested=4 / FreezeReleased=5 |
| ActorUserId | uniqueidentifier | No | Central actor |
| OccurredAtUtc | datetime2(3) | No | UTC |
| Reason | nvarchar(1000) | Yes | Required for cancellation and exception events |
| CorrelationId | uniqueidentifier | No | Workflow trace |
| OperationId | uniqueidentifier | No | Stable idempotent session-event identity |
| EventPayload | nvarchar(2000) | Yes | Validated JSON payload; no secrets |

**`StocktakeFreezeAcknowledgements`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeFreezeAcknowledgementId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | Central session GUID |
| BranchId | uniqueidentifier | No | Central Branch FK |
| RequestedAtUtc | datetime2(3) | No | UTC |
| AcknowledgedAtUtc | datetime2(3) | Yes | UTC; NULL while Pending |
| ReleasedAtUtc | datetime2(3) | Yes | UTC; set only after durable Branch release acknowledgement |
| AcknowledgementStatus | tinyint | No | Pending=1 / Frozen=2 / Failed=3 / Released=4 |
| BranchOperationId | uniqueidentifier | No | Branch operation correlation |
| ScopeHash | binary(32) | No | Hash of exact requested stocktake scope |
| InventorySnapshotHash | binary(32) | Yes | SHA-256 of exact Branch freeze snapshot; required for Frozen/Released |
| RejectionCode | nvarchar(80) | Yes | Required for Failed acknowledgement |
| RowVersion | rowversion | No | Concurrency token |

**`StocktakeLocks`** — Branch local enforcement

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeLockId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeId | uniqueidentifier | No | Central session GUID; no cross-db FK |
| StocktakeScopeLineId | uniqueidentifier | No | Central scope GUID; no cross-db FK |
| ProductId | uniqueidentifier | No | Product GUID; local NO ACTION FK → catalog.Products |
| WarehouseLocationId | uniqueidentifier | Yes | Location scope |
| LockedAtUtc | datetime2(3) | No | UTC |
| ReleasedAtUtc | datetime2(3) | Yes | UTC; set only after authorized central release command |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Stocktake → ScopeLines, Assignments, Lines, Events and FreezeAcknowledgements are 1:N; the current freeze acknowledgement is unique per (StocktakeId, BranchId) and BranchOperationId is unique within Branch. StocktakeFreezeAcknowledgements enforces AcknowledgementStatus IN (1,2,3,4) and the TD-32L status/time/hash CHECK matrix: Pending has no acknowledgement time/hash; Frozen requires acknowledgement time and snapshot hash; Failed requires acknowledgement time and rejection code but no snapshot hash; Released requires acknowledgement time, snapshot hash and release time.
- StocktakeScopeLines enforce unique (StocktakeId, ScopeSequence), unique (StocktakeId, StocktakeScopeLineId), and unique (StocktakeId, ProductId, ProductUnitId, WarehouseLocationId). ExpectedQuantitySnapshot is NULL until freeze acknowledgement and is populated only from the exact Branch snapshot.
- StocktakeAssignments expose alternate key (StocktakeId, StocktakeAssignmentId); active assignments are unique per session-wide employee or scoped employee/line. StocktakeLines and StocktakeRecounts use composite FKs to ensure the referenced scope/assignment belongs to the same Stocktake.
- StocktakeSessionEvents enforce EventType IN (1,2,3,4,5) and unique OperationId. StocktakeLines enforce one first count per StocktakeScopeLine, CountSequence=1, CountedQuantity >= 0 and unique OperationId. StocktakeRecounts enforce unique (StocktakeLineId, RecountSequence), RecountSequence >= 2, RecountedQuantity >= 0, Reason required when RecountSequence > 2, and unique OperationId.
- StocktakeVarianceCases enforce unique (StocktakeId, StocktakeScopeLineId), non-zero VarianceQuantity equal to FinalCountQuantity minus SystemQuantitySnapshot, and composite FK (StocktakeVarianceCaseId, CurrentDecisionSequence) to the same case's decision sequence. StocktakeVarianceDecisions enforce unique (StocktakeVarianceCaseId, DecisionSequence) and unique OperationId; decision rows are append-only and the current sequence advances in the same Central transaction as the new decision.
- StocktakeScopeLines are immutable after freeze acknowledgement; ExpectedQuantitySnapshot is NULL until the exact Branch freeze is durably confirmed and must be populated for every scope line before Counting.
- ScopeSequence is positive and unique within Stocktake; scope identity is unique by (StocktakeId, ProductId, ProductUnitId, WarehouseLocationId), with SQL Server NULL uniqueness semantics intentionally defining one all-location row per product/base unit. ProductUnitId must match the Product's inventory base unit.
- Each scope line receives one first count; recount attempts are separate rows. Count and recount rows carry immutable entered-unit and conversion evidence and store normalized quantities in the inventory base unit using ROUND(EnteredQuantity * BaseUnitConversionFactorSnapshot, 3) with the approved AwayFromZero midpoint rule. For base-unit entry the factor is exactly 1 and ConversionEffectiveFromUtc is NULL; otherwise the factor/effective timestamp are the exact values valid at count/recount time.
- Assignments may be session-wide or scope-line-specific; a count/recount must match an active assignment in the same Stocktake and Branch.
- Expected quantity is captured before counting and hidden from assigned counters.
- When first count differs from expected, second count is required. Matching first/second results proceed to Central review; differing counts require investigation and are not automatically resolved.
- Each variance is a separate case. The reason list includes damage, expiry, theft/loss, receiving error, sale error, transfer error and Other with description.
- Branch applies a durable scoped lock before acknowledging freeze. All stock-changing operations for locked product/location scope are rejected until a valid Central release command is applied.
- Partial stocktake locks only the defined product/location scope; products outside scope remain operational.
- Only Central may cancel or close a session. Freeze release occurs only after all counts/recounts, variance investigations and approve/reject decisions are complete; even a no-variance session requires Central closure.
- An approved adjustment is sent to Branch as a command; Branch posts the actual compensating InventoryMovement and returns its durable acknowledgement. Central never updates Branch stock directly.

### 7.6 `inventory.StocktakeScopeLineBatchSnapshots` — Central immutable freeze evidence

TD-32M adds one immutable batch/location snapshot row for every physical batch/location included in a frozen StocktakeScopeLine. The row stores StocktakeId, StocktakeScopeLineId, BranchId, CentralInventoryBatchId, CentralWarehouseLocationId, OnHandQuantitySnapshot, ReservedQuantitySnapshot, QuarantinedQuantitySnapshot and OtherUnavailableQuantitySnapshot (all decimal(18,3) in inventory base unit), UnitCostSnapshot (decimal(18,3) per inventory base unit), BatchStatusSnapshot (Active=1 / Quarantined=2 / Expired=3 / Depleted=4 / Closed=5), ExpiryDateSnapshot, SourceBalanceVersion and CapturedAtUtc.

- Unique (StocktakeScopeLineId, CentralInventoryBatchId, CentralWarehouseLocationId); composite FKs prove the scope, Branch, batch, Product/base unit and location belong together. Alternate key (StocktakeScopeLineId, StocktakeScopeLineBatchSnapshotId) supports exact variance-allocation FKs.
- OnHandQuantitySnapshot is total physically held quantity and includes reserved, quarantined and other unavailable goods; the unavailable buckets remain separately visible only to authorized reconciliation users.
- Apply Central CHECK `CK_StocktakeScopeLineBatchSnapshots_QuantityBuckets_NonNegative` (`OnHandQuantitySnapshot >= 0 AND ReservedQuantitySnapshot >= 0 AND QuarantinedQuantitySnapshot >= 0 AND OtherUnavailableQuantitySnapshot >= 0`) and `CK_StocktakeScopeLineBatchSnapshots_UnitCostSnapshot_NonNegative` (`UnitCostSnapshot >= 0`). Reserved + Quarantined + OtherUnavailable cannot exceed OnHand. The sum of OnHandQuantitySnapshot rows for a scope line must equal its ExpectedQuantitySnapshot exactly.
- Snapshot rows are immutable after freeze acknowledgement. Central validates the exact batch/location snapshot before moving the session to Counting. Blind counters never receive expected quantities or snapshot rows.

### 7.7 `inventory.StocktakeVarianceDecisionAllocations` — Central

Each approved variance decision has one or more immutable batch/location allocation rows; this is the authoritative allocation of a variance to exact stock and cost.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeVarianceDecisionAllocationId | uniqueidentifier | No | PK; UUID v4 |
| StocktakeVarianceDecisionId | uniqueidentifier | No | FK → StocktakeVarianceDecisions |
| StocktakeVarianceCaseId | uniqueidentifier | No | FK → StocktakeVarianceCases |
| StocktakeScopeLineId | uniqueidentifier | No | Same scope line as the variance case |
| StocktakeScopeLineBatchSnapshotId | uniqueidentifier | Yes | Required for existing-batch allocation; NULL for a new adjustment batch |
| AllocationSequence | int | No | Positive order within the decision |
| AllocationType | tinyint | No | DecreaseExistingBatch=1 / IncreaseExistingBatch=2 / IncreaseNewAdjustmentBatch=3 |
| CentralInventoryBatchId | uniqueidentifier | Yes | Required for types 1/2; NULL only for type 3 |
| CentralWarehouseLocationId | uniqueidentifier | No | Target location in the stocktake Branch |
| AllocatedQuantity | decimal(18,3) | No | Positive quantity in inventory base unit |
| UnitCostSnapshot | decimal(18,3) | No | Existing-batch frozen cost or explicitly approved new-batch cost per inventory base unit |
| CostBasisCode | tinyint | Yes | SupplierEvidence=1 / TransferEvidence=2 / CentralApprovedValuation=3; required for type 3 |
| CostBasisReference | nvarchar(300) | Yes | Supporting evidence reference |
| NewBatchExpiryDate | date | Yes | Required for expiry-tracked Product when type 3 |
| Reason | nvarchar(500) | Yes | Allocation-specific explanation |

- StocktakeVarianceCases exposes alternate key (StocktakeVarianceCaseId, StocktakeScopeLineId); StocktakeVarianceDecisions exposes alternate key (StocktakeVarianceDecisionId, StocktakeVarianceCaseId). Composite FKs bind each allocation to the same decision/case/scope and, for existing batches, to the exact frozen snapshot row.
- Unique (StocktakeVarianceDecisionId, AllocationSequence); unique (StocktakeVarianceDecisionId, CentralInventoryBatchId, CentralWarehouseLocationId) when CentralInventoryBatchId is not NULL.
- DecreaseExistingBatch applies only to negative variance; increase allocations apply only to positive variance. Decreases cannot reduce OnHand below Reserved + Quarantined + OtherUnavailable.
- For DecreaseExistingBatch and IncreaseExistingBatch, UnitCostSnapshot must equal the frozen snapshot cost for the referenced batch; existing batch cost is never overwritten. IncreaseExistingBatch retains immutable batch cost. IncreaseNewAdjustmentBatch creates a new Branch batch with OriginalQuantity equal to AllocatedQuantity and the explicitly approved UnitCostSnapshot; it carries unique SourceStocktakeVarianceDecisionAllocationId provenance.
- CostBasisCode and CostBasisReference are mandatory for a new adjustment batch; CHECK CostBasisCode IN (1,2,3). The cost basis must be approved in the Central decision. If expiry tracking applies, NewBatchExpiryDate is mandatory and cannot be bypassed.
- Allocation totals equal ApprovedAdjustmentQuantity. Cumulative posted quantity across decisions cannot exceed ABS(VarianceQuantity). Partial approval leaves the unapproved remainder open; the case resolves only after the full variance is posted or the remainder is explicitly rejected.
- Branch posts all allocation effects, batches, movements, balances, ProcessedOperations and Outbox records atomically. Central approval alone never changes stock.

## 8. Inter-branch stock transfers

### 8.1 `inventory.StockTransfers`, `StockTransferLines` and `StockTransferEvents` — Central

**`StockTransfers`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferId | uniqueidentifier | No | PK; UUID v4 |
| TransferNumber | nvarchar(50) | No | Unique Central reference |
| SourceBranchId | uniqueidentifier | No | FK → Central org.Branches |
| DestinationBranchId | uniqueidentifier | No | FK → Central org.Branches |
| RequestedByEmployeeId | uniqueidentifier | No | Central org.Employees FK; requester must have an effective assignment to SourceBranchId |
| RequestedAtUtc | datetime2(3) | No | UTC |
| TransferStatus | tinyint | No | Requested=1 / Approved=2 / Rejected=3 / Dispatched=4 / PartiallyReceived=5 / Received=6 / DifferenceReview=7 / Closed=8 |
| ApprovedByUserId | uniqueidentifier | Yes | Central auth.Users FK; approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RejectedByUserId | uniqueidentifier | Yes | Central auth.Users FK; rejection actor |
| RejectedAtUtc | datetime2(3) | Yes | UTC |
| DispatchedByUserId | uniqueidentifier | Yes | Central auth.Users FK; authorizes/executes physical dispatch |
| DispatchedAtUtc | datetime2(3) | Yes | UTC Branch event |
| ReceivedByUserId | uniqueidentifier | Yes | Central auth.Users FK; authorizes/executes physical receipt |
| ReceivedAtUtc | datetime2(3) | Yes | UTC Branch event |
| Reason | nvarchar(1000) | No | Required business reason |
| RowVersion | rowversion | No | Concurrency token |

**Header constraints:** UNIQUE TransferNumber; CHECK SourceBranchId <> DestinationBranchId and TransferStatus IN (1,2,3,4,5,6,7,8). Requested has no approval/rejection/dispatch/receipt actor or timestamp; Approved requires ApprovedByUserId/ApprovedAtUtc and excludes rejection fields; Rejected requires RejectedByUserId/RejectedAtUtc and excludes approval fields; dispatched/partially received/received/difference review/closed require approval and dispatch actor/time; PartiallyReceived/Received/DifferenceReview/Closed also require receipt actor/time. Index (SourceBranchId, TransferStatus) and (DestinationBranchId, TransferStatus). RequestedByEmployeeId must be a Central Employee effectively assigned to SourceBranchId; Central actors are auth.Users identities.

**`StockTransferLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferLineId | uniqueidentifier | No | PK; UUID v4 |
| StockTransferId | uniqueidentifier | No | FK → StockTransfers |
| LineNumber | int | No | Positive line order; unique within StockTransfer |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product inventory base-unit GUID |
| CentralSourceInventoryBatchId | uniqueidentifier | No | Local composite FK to Central InventoryBatches; must belong to SourceBranchId and match ProductId/ProductUnitId |
| RequestedQuantity | decimal(18,3) | No | Positive requested quantity in inventory base unit |
| ApprovedQuantity | decimal(18,3) | No | Central-approved dispatch quantity in inventory base unit |
| DispatchedQuantity | decimal(18,3) | Yes | Actual dispatch quantity in inventory base unit; cannot exceed ApprovedQuantity |
| UnitCostSnapshot | decimal(18,3) | No | Immutable source-batch cost per inventory base unit snapshot |
| RowVersion | rowversion | No | Concurrency token |

ReceivedQuantity, remaining quantity, destination batch identity and DifferenceQuantity are derived from the accepted StockTransferReceiptLines set; they are not authoritative columns on StockTransferLines.

**`StockTransferEvents`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferEventId | uniqueidentifier | No | PK; UUID v4 |
| StockTransferId | uniqueidentifier | No | FK → StockTransfers |
| EventType | tinyint | No | Requested=1 / Approved=2 / Rejected=3 / DispatchAuthorized=4 / Dispatched=5 / ReceiptAuthorized=6 / Received=7 / DifferenceRecorded=8 / Closed=9 |
| ActorUserId | uniqueidentifier | No | Central auth.Users FK |
| OccurredAtUtc | datetime2(3) | No | UTC |
| Reason | nvarchar(1000) | Yes | Reason/evidence |
| OperationId | uniqueidentifier | No | Stable event idempotency identity |
| EventPayload | nvarchar(2000) | Yes | Validated JSON payload; no secrets |
| RowVersion | rowversion | No | Concurrency token |

### 8.2 `inventory.StockTransferBranchEvents` — Branch source facts; Central synchronized projection

**Branch source fact**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferBranchEventId | uniqueidentifier | No | PK; UUID v4 generated by source/destination Branch |
| StockTransferId | uniqueidentifier | No | Central transfer GUID; no cross-db FK |
| StockTransferLineId | uniqueidentifier | No | Central line GUID; no cross-db FK |
| BranchEventType | tinyint | No | DispatchApplied=1 / ReceiptApplied=2 / DifferenceObserved=3 |
| InventoryMovementId | uniqueidentifier | No | Local Branch movement GUID |
| StockTransferReceiptLineId | uniqueidentifier | Yes | Local receipt-line FK; required for ReceiptApplied, NULL otherwise |
| OccurredAtUtc | datetime2(3) | No | UTC Branch event time |
| OperationId | uniqueidentifier | No | Stable Branch idempotency key |
| RowVersion | rowversion | No | Concurrency token |

Branch source constraints: UNIQUE OperationId; filtered UNIQUE StockTransferReceiptLineId WHERE it IS NOT NULL; filtered UNIQUE (StockTransferId, StockTransferLineId) WHERE BranchEventType=DispatchApplied. One receipt event is linked to exactly one receipt installment; multiple installments remain allowed for one transfer line.

**Central synchronized projection**

Central stores a read-only projection with CentralStockTransferBranchEventId Guid PK, StockTransferId FK, StockTransferLineId FK, SourceBranchId FK, SourceRecordId (Branch StockTransferBranchEventId), BranchRole (Source=1 / Destination=2), EventType, nullable CentralStockTransferReceiptLineId local FK to Central StockTransferReceiptLines (required for ReceiptApplied, NULL otherwise), CentralInventoryMovementId local composite FK to InventoryMovements (CentralInventoryMovementId, SourceBranchId), OccurredAtUtc, SourceOperationId, SourceVersion binary(8), SynchronizedAtUtc and RowVersion. Enforce unique (SourceBranchId, SourceRecordId), unique (SourceBranchId, SourceOperationId, StockTransferLineId, EventType), and filtered unique (SourceBranchId, StockTransferLineId) WHERE EventType=DispatchApplied. Multiple ReceiptApplied events are allowed for one transfer line but are unique per receipt authorization/operation. BranchRole must match the source/destination Branch on the Central StockTransfers header; no cross-database FK is introduced.

### 8.3 `inventory.StockTransferReceiptLines` — Branch authoritative fact; Central synchronized projection

A StockTransferLine may have multiple independently authorized receipt installments. Each accepted installment is one immutable Branch receipt fact and creates exactly one destination InventoryBatch and one BranchTransferIn InventoryMovementLine.

**Branch source row:** StockTransferReceiptLineId Guid PK; StockTransferId and StockTransferLineId Central correlation GUIDs; ProductId and ProductUnitId copied from the authorized Central StockTransferLine and validated by local Product/ProductUnit FKs; ReceiptAuthorizationId Guid; ReceivedQuantity decimal(18,3) in inventory base unit; InventoryBatchId local composite FK `(InventoryBatchId, ProductId, ProductUnitId)` to InventoryBatches; InventoryMovementId local FK; InventoryMovementLineId local FK to the exact BranchTransferIn line; ReceivedByEmployeeId Guid; ReceivedAtUtc datetime2(3); OperationId Guid. Enforce alternate key `(StockTransferReceiptLineId, ProductId, ProductUnitId)`. Enforce unique ReceiptAuthorizationId, OperationId, InventoryBatchId and InventoryMovementLineId. Receipt, destination batch, movement/line, balance, Inbox/ProcessedOperations and Outbox commit atomically. Batch OriginalQuantity equals this installment's ReceivedQuantity and remains immutable; UnitCost is copied from the authorized source batch cost snapshot.

**Central projection:** CentralStockTransferReceiptLineId Guid PK; StockTransferId FK; StockTransferLineId FK; DestinationBranchId FK; SourceRecordId (Branch StockTransferReceiptLineId); ProductId FK → Central catalog.Products; ProductUnitId composite FK `(ProductId, ProductUnitId)` → Central catalog.ProductUnits; ReceiptAuthorizationId; ReceivedQuantity; CentralDestinationInventoryBatchId composite FK `(CentralDestinationInventoryBatchId, DestinationBranchId, ProductId, ProductUnitId)` → Central InventoryBatches; CentralInventoryMovementId; CentralInventoryMovementLineId; SourceOperationId; ReceivedAtUtc; SynchronizedAtUtc; SourceVersion binary(8); RowVersion. Enforce unique (DestinationBranchId, SourceRecordId), (DestinationBranchId, SourceOperationId), ReceiptAuthorizationId, CentralInventoryMovementLineId and (StockTransferLineId, ReceiptAuthorizationId). The projection is read-only and advances only from a newer Branch source version.

The receipt installment cannot exceed the remaining authorized/dispatched quantity unless a separate Central over-receipt exception explicitly authorizes it. StockTransferLines received/remaining/difference values are derived from these rows. The exact composite-FK and replay contract is in TD-32M §5.


**Constraints and indexes**
- Transfer → lines/events is 1:N.
- StockTransferLines enforces unique (StockTransferId, LineNumber), alternate key (StockTransferId, StockTransferLineId) and alternate key (StockTransferLineId, ProductId, ProductUnitId). CentralSourceInventoryBatchId must belong to the transfer SourceBranchId and match ProductId/ProductUnitId.
- StockTransferEvents enforces unique (StockTransferId, OperationId); event rows are append-only and optional EventPayload is valid JSON.
- Central StockTransferBranchEvents enforces unique (SourceBranchId, SourceRecordId), unique (SourceBranchId, SourceOperationId, StockTransferLineId, EventType) and one DispatchApplied per (SourceBranchId, StockTransferLineId). ReceiptApplied may repeat for a transfer line but each receipt authorization/operation is unique and points to one receipt installment, destination batch and movement line.
- Source and destination branches must differ.
- Branch employees may submit a transfer request; only Central approves and executes the physical dispatch and physical receipt.
- At Central-recorded dispatch, the source Branch receives an authorized command and deducts the dispatched quantity from its stock ledger.
- Destination stock is not available while in transit. At Central-recorded physical receipt, destination Branch receives an authorized command and adds only the actually received quantity.
- Differences between dispatched and received quantities are recorded for Central review; unreceived quantities never become destination available stock.
- Each Branch records only its own physical stock movements and acknowledgement. There is no cross-branch or cross-database FK or distributed transaction.

## 9. Quarantine, disposal and reorder policies

### 9.1 `inventory.InventoryQuarantines` — Branch authoritative; Central projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryQuarantineId | uniqueidentifier | No | PK; UUID v4 |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches |
| WarehouseLocationId | uniqueidentifier | No | FK → local WarehouseLocations |
| Quantity | decimal(18,3) | No | Positive quarantined quantity |
| QuarantineReason | tinyint | No | Damaged=1 / Expired=2 / NearExpiryHold=3 / Other=4 |
| ReasonDescription | nvarchar(500) | Yes | Required for Other |
| RecordedByEmployeeId | uniqueidentifier | No | Branch employee |
| RecordedAtUtc | datetime2(3) | No | UTC |
| QuarantineStatus | tinyint | No | Active=1 / ReleasedToSellable=2 / DisposalRequested=3 / Disposed=4 |
| RowVersion | rowversion | No | Concurrency token |

**Quarantine rules:** Apply `CK_InventoryQuarantines_Quantity_Positive` (`Quantity > 0`) in Branch and Central copies. Quantity also cannot exceed the currently available quantity in the exact batch/location under an atomic Branch transaction. Quarantine affects only that quantity; a partial quarantine does not change the whole InventoryBatch status. ReleasedToSellable requires an authorized inspection/release outcome and restores only eligible, unexpired quantity to available. DisposalRequested is set atomically when the quarantine is included in a disposal request; Disposed is recorded only after approved physical destruction. Quarantine reason Other requires ReasonDescription.

**Referencing rule (F-48-01):** `fulfillment.DeliveryReturnInspections.InventoryQuarantineId` in the Branch database has an optional local NO ACTION FK to `InventoryQuarantines.InventoryQuarantineId` when returned goods are isolated. The Central projection is referenced only by same-database Central rows; no cross-database FK exists.

**Batch lifecycle rules (TD-32M):** BatchStatus describes the batch lifecycle, not an individual balance row. A partial quarantine does not change the whole batch status; Quarantined is set only when all remaining physical quantity across locations is quarantined. Expired is determined using the Branch local business date and blocks new issue from the day after ExpiryDate. Depleted requires total OnHand across all locations to be zero and Reserved/Quarantined/OtherUnavailable to be zero. Closed is explicit and terminal only after zero balances and all reservation, quarantine, disposal, return, transfer-receipt and stocktake workflows are reconciled. A later return/receipt creates a new batch with provenance to the original.

### 9.2 `inventory.InventoryDisposalRequests`, `InventoryDisposalRequestLines` — Branch origin; Central approval

**`InventoryDisposalRequests`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalRequestId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| SourceBranchId | uniqueidentifier | No | Branch identity; Central FK in synchronized copy |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee |
| RequestedAtUtc | datetime2(3) | No | UTC |
| RequestStatus | tinyint | No | Submitted=1 / UnderReview=2 / Approved=3 / Rejected=4 |
| Reason | nvarchar(1000) | No | Request reason |
| RowVersion | rowversion | No | Concurrency token |

**`InventoryDisposalRequestLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalRequestLineId | uniqueidentifier | No | PK; stable GUID across copies |
| InventoryDisposalRequestId | uniqueidentifier | No | FK to local request |
| InventoryQuarantineId | uniqueidentifier | No | FK to local quarantine |
| InventoryBatchId | uniqueidentifier | No | FK to local batch |
| RequestedQuantity | decimal(18,3) | No | Positive requested quantity; Branch/Central CHECK `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` (`RequestedQuantity > 0`); cannot exceed quarantined available quantity |

### 9.3 `inventory.InventoryDisposalDecisions` and `InventoryDisposalDecisionLines` — Central

**`InventoryDisposalDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalDecisionId | uniqueidentifier | No | PK; UUID v4 |
| InventoryDisposalRequestId | uniqueidentifier | No | Central request GUID; UNIQUE so one final decision per request |
| Decision | tinyint | No | Approve=1 / Reject=2 |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Stable decision idempotency identity |

Decision rows are append-only; enforce UNIQUE InventoryDisposalRequestId and UNIQUE OperationId. A rejected request requires a new request for resubmission.

**`InventoryDisposalDecisionLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| InventoryDisposalDecisionId | uniqueidentifier | No | FK → InventoryDisposalDecisions |
| InventoryDisposalRequestId | uniqueidentifier | No | Central request GUID; composite FK to decision |
| InventoryDisposalRequestLineId | uniqueidentifier | No | Central request-line GUID; composite FK to request lines |
| ApprovedQuantity | decimal(18,3) | No | Approved quantity in inventory base unit; zero when rejected |
| Reason | nvarchar(500) | Yes | Optional line-specific reason |

Unique (InventoryDisposalDecisionId, InventoryDisposalRequestLineId); composite FKs prove each decision line belongs to the same request and exact request line. A final decision includes one line for every request line.

### 9.4 `inventory.InventoryDisposals` and `InventoryDisposalLines` — Branch execution; Central synchronized evidence

**`InventoryDisposals`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalId | uniqueidentifier | No | PK; UUID v4 |
| InventoryDisposalRequestId | uniqueidentifier | No | Central approved request GUID |
| InventoryDisposalDecisionId | uniqueidentifier | No | Central approval GUID; no cross-db FK |
| ExecutedByEmployeeId | uniqueidentifier | No | Branch executor |
| ExecutedAtUtc | datetime2(3) | No | UTC |
| EvidenceReference | nvarchar(500) | Yes | Protected photo/document reference |
| RowVersion | rowversion | No | Concurrency token |

**`InventoryDisposalLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryDisposalLineId | uniqueidentifier | No | PK; UUID v4 |
| InventoryDisposalId | uniqueidentifier | No | FK → InventoryDisposals |
| InventoryDisposalRequestLineId | uniqueidentifier | No | FK → local InventoryDisposalRequestLines; exact requested quarantine/batch line |
| InventoryDisposalDecisionLineId | uniqueidentifier | No | Central approval decision-line GUID; no cross-database FK |
| InventoryBatchId | uniqueidentifier | No | FK → local InventoryBatches |
| InventoryQuarantineId | uniqueidentifier | No | FK → local InventoryQuarantines |
| DisposedQuantity | decimal(18,3) | No | Positive actual quantity; Branch/Central CHECK `CK_InventoryDisposalLines_DisposedQuantity_Positive` (`DisposedQuantity > 0`); not greater than approved quantity |
| UnitCostSnapshot | decimal(18,3) | No | Batch cost per inventory base unit snapshot |

**Constraints and indexes**
- Quarantine reduces sellable availability immediately; it does not remove physical quantity from the stock ledger.
- Disposal request → lines is 1:N; enforce unique (InventoryDisposalRequestId, InventoryQuarantineId) on request lines so a quarantine cannot be reserved twice in one request. Exactly one final Central decision (approve/reject) is allowed per request, with one decision line per request line. Enforce UNIQUE InventoryDisposalRequestId on InventoryDisposalDecisions and UNIQUE (InventoryDisposalDecisionId, InventoryDisposalRequestLineId) on decision lines.
- Each physical InventoryDisposalLine references the exact local request line and Central decision line; cumulative execution quantity across partial disposal runs cannot exceed that decision-line ApprovedQuantity. The Branch changes each quarantine to DisposalRequested atomically when opening the request; Central rejection returns it to Active, and completed execution updates the quarantine lifecycle in the same Branch stock transaction.
- Branch records actual destruction after approval, including product, quantity, batch, reason, executor, timestamp and evidence.
- Disposal posts an immutable inventory movement and reduces on-hand quantity only after physical execution is recorded.
- No Branch may self-approve or post an unapproved disposal.

### 9.5 `inventory.ReorderPolicies` and `ExpiryAlertPolicies` — Central; Branch projection

**`ReorderPolicies`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ReorderPolicyId | uniqueidentifier | No | PK; UUID v4 |
| BranchId | uniqueidentifier | Yes | Central Branch FK; NULL means company default |
| ProductId | uniqueidentifier | No | Central product GUID |
| ProductUnitId | uniqueidentifier | No | Product inventory base unit; composite FK with ProductId |
| CentralWarehouseId | uniqueidentifier | Yes | Optional Central warehouse scope; NULL means all locations in the selected Branch, or company default when BranchId is NULL |
| MinimumQuantity | decimal(18,3) | No | Non-negative minimum threshold in inventory base unit |
| TargetQuantity | decimal(18,3) | No | Must be >= MinimumQuantity; inventory base unit |
| ReorderQuantity | decimal(18,3) | No | Positive replenishment quantity in inventory base unit |
| IsActive | bit | No | Active policy version |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end; if supplied must be after EffectiveFromUtc |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedByUserId | uniqueidentifier | No | Central actor |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`ExpiryAlertPolicies`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpiryAlertPolicyId | uniqueidentifier | No | PK; UUID v4 |
| BranchId | uniqueidentifier | Yes | Central Branch FK; NULL means company default |
| ProductCategoryId | uniqueidentifier | Yes | Optional category scope |
| ProductId | uniqueidentifier | Yes | Optional product scope; cannot be combined with ProductCategoryId |
| AlertDaysBeforeExpiry | int | No | Non-negative alert threshold |
| MinimumRemainingQuantity | decimal(18,3) | No | Non-negative remaining-quantity threshold in inventory base unit |
| AlertImportance | tinyint | No | Info=1 / Low=2 / Medium=3 / High=4 / Critical=5 |
| IsActive | bit | No | Current policy version |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end; if supplied must be after EffectiveFromUtc |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedByUserId | uniqueidentifier | No | Central actor |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- ReorderPolicies use versioned unique starts by (BranchId, ProductId, ProductUnitId, CentralWarehouseId, EffectiveFromUtc) for Branch scope and (ProductId, ProductUnitId, EffectiveFromUtc) for company default; overlapping effective periods for the same scope are rejected transactionally.
- ExpiryAlertPolicies use separate versioned unique starts for Branch/Product, Branch/Category, Branch default, company Product, company Category and company default scopes; ProductId and ProductCategoryId cannot both be set. Overlapping effective periods at the same scope/specificity are rejected transactionally.
- Central owns thresholds and publishes approved versions to Branches.
- Branch monitors local stock and emits alert events when quantity reaches/breaches reorder threshold or a tracked batch reaches expiry threshold.
- Central may proactively determine replenishment. Branch stock-increase requests are supported as an additional input; Central is not dependent on them.

### 9.6 `inventory.StockIncreaseRequests` and `StockIncreaseRequestDecisions`

Branch-originated requests are optional inputs; Central proactively monitors thresholds and determines replenishment independently.

**`StockIncreaseRequests`** — Branch origin; Central review copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockIncreaseRequestId | uniqueidentifier | No | Branch source PK; Central copy uses CentralStockIncreaseRequestId and SourceRecordId |
| SourceBranchId | uniqueidentifier | No | Branch identity; Central FK only in Central copy |
| ProductId | uniqueidentifier | No | Product GUID; local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Product inventory base unit; local composite FK (ProductId, ProductUnitId) → catalog.ProductUnits |
| RequestedQuantity | decimal(18,3) | No | Positive requested quantity in inventory base unit |
| Reason | nvarchar(1000) | No | Required reason |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee |
| RequestedAtUtc | datetime2(3) | No | UTC |
| RequestStatus | tinyint | No | Submitted=1 / UnderReview=2 / Approved=3 / Rejected=4 / Cancelled=5 / Closed=6 |
| OperationId | uniqueidentifier | No | Stable Branch request operation identity; unique with SourceBranchId |
| ReceivedAtCentralUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`StockIncreaseRequestDecisions`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockIncreaseRequestDecisionId | uniqueidentifier | No | PK; UUID v4 |
| CentralStockIncreaseRequestId | uniqueidentifier | No | FK → Central StockIncreaseRequests |
| Decision | tinyint | No | Approve=1 / Reject=2 / Adjust=3 |
| ApprovedQuantity | decimal(18,3) | Yes | Required in inventory base unit when approved/adjusted; NULL when rejected |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| DecisionSequence | int | No | Positive immutable sequence within the request |
| OperationId | uniqueidentifier | No | Stable decision idempotency identity |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and rules**
- Product/unit must be valid and compatible through Branch-local Product and composite ProductUnit FKs; enforce `CK_StockIncreaseRequests_RequestedQuantity_Positive` (`RequestedQuantity > 0`) in Branch and Central copies. The Branch source row uses the Product inventory base unit and has a unique (SourceBranchId, OperationId); Central projection preserves SourceBranchId, SourceRecordId, SourceOperationId, SourceOccurredAtUtc, SynchronizedAtUtc and SourceVersion with unique (SourceBranchId, SourceRecordId) and (SourceBranchId, SourceOperationId).
- StockIncreaseRequestDecisions are append-only and unique by (CentralStockIncreaseRequestId, DecisionSequence) and OperationId; DecisionSequence is allocated transactionally and the latest effective decision is the highest sequence. Approve/Adjust requires ApprovedQuantity > 0; Reject requires ApprovedQuantity IS NULL. ApprovedQuantity cannot exceed RequestedQuantity.
- A decision does not create stock or a purchase order by itself.
- Stock changes only through approved procurement receiving or transfer workflows.

## 10. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| BRS-INV-001–007 | Branch Warehouses, Locations, InventoryBalances and Movement ledger |
| BRS-INV-008–016 / INV-01–INV-04 | InventoryBatches, batch cost, expiry and FIFO/FEFO issue references |
| BRS-INV-017–023 / INV-10 | Central StockTransfers, Branch movement events and source/destination posting |
| BRS-INV-024–031 / INV-07–INV-09, INV-12–INV-22 | Central stocktake scope/count/recount/variance/decision plus Branch scoped locks |
| BRS-INV-032–037 / INV-05–INV-06 | Quarantine, Central disposal approval, Branch disposal execution and expiry alerts |
| BRS-INV-038–042 / INV-11 | ReorderPolicies, alert events, StockIncreaseRequests and Central decisions |
| BRS-PUR-012–018 | Receipt lines create accepted batches with per-batch cost and optional expiry |
| WEB-04 and TD-04 reservation rule | Branch StockReservations and allocations, with atomic exclusion from POS sale |

## 11. Technical risks for review

1. Confirm inventory balance grain: this proposal uses Product + Unit + Location + Batch. Any aggregate product/location view should be a read model, not a competing authority.
2. Confirm whether batch-level reservation is always required or only when a reservation is allocated to a specific picking location; the schema supports optional exact batch allocation.
3. Define the exact atomic SQL technique for simultaneous POS sale and website reservation; TD-04 requires serialization against the same Branch state.
4. Define the recovery procedure for a Branch restart while a stocktake lock is active; a local lock must survive process restart and release only after Central command.
5. Define the precise event/command contract for Central-authorized transfer, stocktake adjustment, excess receiving and disposal.
6. Define how expired stock is automatically excluded at query/transaction time even if an expiry alert has not yet been processed.
7. Define the reconciliation algorithm between InventoryMovements and InventoryBalances, with a non-destructive discrepancy report.
8. Define the scope of location-to-location movement and its posting transaction for BRS-INV-007.
9. Define retention for inventory movement, batch, count, transfer and disposal evidence without deleting financial lineage.

## 12. Approval boundary and next step

TD-18 specifies Inventory & Stock only. It does not create SQL tables, EF Core entities, DDL or migrations. The historical group sequence above is superseded by the current TD-32 physical implementation register and the latest TD-24 reconciliation; use those documents to determine the next unclosed group.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 13. Approved inventory reconciliation supplement — TD-32M (2026-11-29)

The owner approved TD-32M as the binding reconciliation for the inventory design gates. Apply it together with this logical specification:

- Stock quantities and stocktake scope/count/variance use the Product inventory base unit. Commercial selling units are converted before stock effects and the conversion snapshot is retained.
- ExpectedQuantitySnapshot means physical OnHandQuantity, including reserved, quarantined and other-unavailable buckets. Central also stores immutable batch/location snapshot rows and verifies their sum against the scope line.
- Stocktake variance decisions require explicit batch/location allocations. A partial approval leaves the unapproved remainder open. Negative allocations cannot consume reserved/quarantined/unavailable quantity; positive unknown stock requires a separately costed adjustment batch.
- A StockTransferLine may have multiple receipt installments. Each accepted installment has its own Branch StockTransferReceiptLine, movement and destination batch; OriginalQuantity equals that installment quantity. SourceStockTransferLineId is non-unique lineage; SourceStockTransferReceiptLineId is the unique installment correlation.
- Partial quarantine is tracked by balance buckets and does not block unaffected stock. Batch lifecycle transitions are evaluated across all locations and using Branch local business date for expiry.
- Movement location semantics are defined for all existing types; QuarantineRelease is added as code 12. Reversal is a full, explicit reversal of one original movement.
- The detailed physical tables, indexes, transaction rules and SQL Server tests are defined in TD-32M. Where TD-32M conflicts with the earlier provisional transfer or movement mapping, TD-32M takes precedence.

TD-32M closes the corresponding inventory design questions; it does not by itself authorize EF Core migrations or database deployment.


## 14. TD-32E / TD-32L / TD-32M cross-document physical reconciliation — 2026-12-03

The TD-18 logical schema has been aligned with the owner-approved Branch/Central physical supplements:

- StockReservations preserve commercial order unit/quantity and the immutable decimal(18,6) conversion snapshot while all stock quantities use the Product inventory base unit.
- Stocktake scope/count/recount, freeze acknowledgement, immutable batch/location snapshots, decision sequencing and batch-level variance allocations now match TD-32L/TD-32M. ExpectedQuantitySnapshot is populated only after verified durable Branch freeze; partial decisions retain their remainder.
- StockTransferLines store only Central source-batch identity, line number and authorized/dispatched base-unit quantities. Accepted receipt installments are separate Branch StockTransferReceiptLines with one destination batch and one movement line each; received totals and differences are derived.
- Inventory batch and movement-line provenance includes SourceStocktakeVarianceDecisionAllocationId for stocktake adjustment allocations; transfer receipt provenance remains distinct from the non-unique SourceStockTransferLineId lineage.
- Disposal execution lines reference the exact request line and Central decision line; quarantine reservation and partial disposal caps are enforced transactionally.
- ReorderPolicies and ExpiryAlertPolicies now match the Central versioned scope model, including the shared AlertImportance field. StockIncreaseRequests use the six registered status values and append-only sequenced Central decisions.
- Numeric values and named CHECK contracts remain sourced from TD-34; no new code family or Domain enum is introduced.

TD-13 table inventory, TD-14 logical relationships and TD-34 numeric mappings already include the TD-32M snapshot, allocation and receipt-installment entities and relationships. TD-24 §14.8 records the closure of this documentation-level reconciliation.

SQL Server 2025 concurrency, unique-index, idempotency, snapshot integrity, projection ordering, transfer partial-receipt, quarantine/disposal and balance-ledger reconciliation tests remain implementation evidence gates. This section does not authorize EF Core entities, DbContexts, DDL or migrations.
