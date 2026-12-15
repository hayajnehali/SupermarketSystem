# TD-32L — Central Inventory Governance and Branch Stock Projection Physical Schema

**Version:** 0.1  
**Status:** Draft physical mapping based on owner-approved scope; detailed schema review, 226-table field-level reconciliation and final TD-32 package approval remain pending.  
**Date:** 2026-11-29  
**Depends on:** TD-13, TD-14, TD-18, TD-24, TD-26, TD-30, TD-31 and TD-32.

## 1. Scope and authority

This supplement completes the Central-side physical mapping for inventory governance and Central read-only projections of Branch stock facts. It does not replace TD-18's detailed business rules for Branch inventory execution.

Central is authoritative for stocktake sessions, stock-transfer approval/orchestration, replenishment policies and stock-increase decisions. Each Branch remains authoritative for physical stock, batches, movement posting, reservation acceptance, quarantine/disposal execution and physical transfer receipt/dispatch facts.

Central projections are read-only to users and updated only by authenticated, ordered source synchronization. Immutable movement/disposal facts remain append-only; mutable Branch state (for example reservation/quarantine status) is represented by a versioned current-state projection; InventoryBalances is a rebuildable read model. None is a second editable Branch stock authority. No cross-database SQL foreign keys are permitted.

## 2. Shared projection identity and synchronization contract

Every Branch-originated Central projection header stores:
- SourceBranchId uniqueidentifier NOT NULL, FK to Central org.Branches.
- SourceRecordId uniqueidentifier NOT NULL, immutable source row GUID from Branch.
- SourceOperationId uniqueidentifier NOT NULL where the source event has an operation boundary.
- SourceOccurredAtUtc datetime2(3) NOT NULL.
- SynchronizedAtUtc datetime2(3) NOT NULL.
- SourceVersion binary(8) NOT NULL whenever the Branch source table exports rowversion; omit the column for a source table that has no rowversion. It is opaque, scoped to its originating Branch/source table, and is not a Central rowversion.
- Unique (SourceBranchId, SourceRecordId); repeated delivery resolves to the existing projection.
- Central child rows have local FKs to their Central projection parent and preserve their source child GUID. Use a unique (SourceBranchId, SourceRecordId) per projected child.
- The SourceBranchId, SourceRecordId, SourceOperationId (where applicable), SourceOccurredAtUtc, SynchronizedAtUtc and SourceVersion (where the source exports rowversion) fields are common projection metadata. They apply to every Branch-originated Central projection even when a compact column list below does not repeat them. SourceVersion is the Branch rowversion; Central RowVersion is a separate locally generated concurrency token.

A payload conflict for the same source identity is quarantined for reconciliation; it must not overwrite the existing projection silently. Cross-database correlation fields are GUIDs only.

## 3. Branch-originated inventory projections in Central

**Compact column-list type legend:** Guid = uniqueidentifier; nullable Guid = uniqueidentifier NULL; datetime2(3) and decimal(18,3) are SQL Server types exactly as written; all other types are SQL Server types exactly as named. PK/FK references are Central-local unless explicitly identified as GUID correlations.

The following tables exist in both databases under the same logical names where required, but authority differs by table. Central copies are read-only and synchronized from Branch.

### 3.1 inventory.InventoryBatches — Branch authority; Central projection

Central generates a local `CentralInventoryBatchId` Guid PK. `SourceRecordId` preserves the Branch `InventoryBatchId` GUID; it is not reused as the Central PK. This permits identical source GUIDs from different Branch databases without collision. Add alternate keys `(CentralInventoryBatchId, SourceBranchId)`, `(CentralInventoryBatchId, SourceBranchId, ProductId, ProductUnitId)`, `(CentralInventoryBatchId, ProductId, ProductUnitId)`, `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` and `(SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` so dependent projections enforce same-Branch, batch/product/unit and original supplier-receipt provenance consistency. The fourth key supports F-46-05 Central POS batch/component projection FKs that preserve original Branch batch GUIDs. The third key supports the Central StockTransferLines composite FK described in §5.2; the fifth key supports the Central SupplierReturnLines composite FK described in §20. The same-Branch validation for transfer lines remains against the parent transfer's SourceBranchId.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CentralInventoryBatchId | uniqueidentifier | No | Central projection PK; Guid v4 |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| SourceRecordId | uniqueidentifier | No | Equals source InventoryBatchId |
| ProductId | uniqueidentifier | No | FK → Central catalog.Products |
| ProductUnitId | uniqueidentifier | No | FK → Central catalog.ProductUnits; Product inventory base unit |
| CentralWarehouseId | uniqueidentifier | No | Local composite FK → Central Warehouses (CentralWarehouseId, SourceBranchId) |
| SourcePurchaseReceiptLineId | uniqueidentifier | Yes | Local composite FK → procurement.PurchaseReceiptLines (PurchaseReceiptLineId, ProductId, ProductUnitId); preserves original supplier receipt provenance |
| SourceStockTransferLineId | uniqueidentifier | Yes | Non-unique local composite FK → inventory.StockTransferLines (StockTransferLineId, ProductId, ProductUnitId); preserves transfer-line lineage |
| SourceStockTransferReceiptLineId | uniqueidentifier | Yes | Unique Branch receipt-line correlation; composite FK to Central StockTransferReceiptLines by destination Branch + source record identity |
| SourceStocktakeVarianceDecisionAllocationId | uniqueidentifier | Yes | Unique Central variance-allocation correlation for a newly created adjustment batch |
| BatchCode | nvarchar(80) | Yes | Supplier/manufacturer batch code when supplied |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| ExpiryDate | date | Yes | Product/batch expiry |
| OriginalQuantity | decimal(18,3) | No | Positive received quantity in inventory base unit |
| UnitCost | decimal(18,3) | No | Actual batch cost per inventory base unit |
| CurrencyCode | char(3) | No | JOD in first release |
| BatchStatus | tinyint | No | Active=1 / Quarantined=2 / Expired=3 / Depleted=4 / Closed=5 |
| SourceOccurredAtUtc | datetime2(3) | No | UTC |
| SynchronizedAtUtc | datetime2(3) | No | UTC |
| SourceVersion | binary(8) | No | Branch rowversion |
| RowVersion | rowversion | No | Central projection concurrency token |

CHECK OriginalQuantity > 0 and UnitCost >= 0; CHECK BatchStatus IN (1,2,3,4,5). ExpiryDate is mandatory only when the Product requires expiry tracking. Unique (SourceBranchId, SourceRecordId); unique UX_InventoryBatches_SourceReceiptProvenance on (SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId) to support the SupplierReturnLines composite FK; filtered unique UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine on (SourceBranchId, SourcePurchaseReceiptLineId) WHERE SourcePurchaseReceiptLineId IS NOT NULL; filtered unique (SourceBranchId, SourceStockTransferReceiptLineId) WHERE SourceStockTransferReceiptLineId IS NOT NULL; filtered unique (SourceBranchId, SourceStocktakeVarianceDecisionAllocationId) WHERE SourceStocktakeVarianceDecisionAllocationId IS NOT NULL; non-unique index (SourceBranchId, SourceStockTransferLineId) WHERE SourceStockTransferLineId IS NOT NULL; index (SourceBranchId, ProductId, ExpiryDate, ReceivedAtUtc). One receipt installment creates one destination batch; a transfer line may have multiple installments. Central does not edit batch quantities or costs.

### 3.2 inventory.InventoryMovements and inventory.InventoryMovementLines

Central stores immutable Branch movement history for reporting, cost lineage and reconciliation.

**InventoryMovements:** CentralInventoryMovementId uniqueidentifier Guid PK generated by Central; SourceBranchId; SourceRecordId (source InventoryMovementId); alternate key (CentralInventoryMovementId, SourceBranchId); MovementNumber nvarchar(50) NOT NULL; MovementType tinyint; SourceTransactionType nvarchar(80); SourceTransactionId Guid; SourceOperationId Guid; OccurredAtUtc datetime2(3); RecordedAtUtc datetime2(3); ActorEmployeeId Guid FK → Central org.Employees (must have an effective assignment to SourceBranchId at OccurredAtUtc); nullable DeviceId Guid; nullable ReasonCode nvarchar(50); nullable ReasonDescription nvarchar(500); CorrelationId Guid; nullable ReversesInventoryMovementId Guid local FK to the original projected movement; SourceOccurredAtUtc and SynchronizedAtUtc datetime2(3); SourceVersion binary(8) NOT NULL; RowVersion. Preserve TD-18 movement type semantics: Receipt=1, SaleIssue=2, SaleReturn=3, LocationTransfer=4, BranchTransferOut=5, BranchTransferIn=6, Quarantine=7, Disposal=8, StocktakeAdjustment=9, ManualAdjustment=10, Reversal=11, QuarantineRelease=12. CHECK MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12). ReversesInventoryMovementId is required only for Reversal and unique per Branch/original movement.

**InventoryMovementLines:** CentralInventoryMovementLineId uniqueidentifier Guid PK generated by Central; CentralInventoryMovementId Guid; SourceBranchId; composite FK (CentralInventoryMovementId, SourceBranchId) → InventoryMovements; SourceRecordId (source InventoryMovementLineId); ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits and must be Product inventory base unit; composite FK (ProductId, ProductUnitId) → catalog.ProductUnits alternate key; CentralInventoryBatchId Guid local composite FK to Central InventoryBatches (CentralInventoryBatchId, SourceBranchId, ProductId, ProductUnitId); nullable CentralSourceWarehouseLocationId and CentralDestinationWarehouseLocationId local composite FKs → Central WarehouseLocations (CentralWarehouseLocationId, SourceBranchId); Quantity decimal(18,3) in inventory base unit; UnitCostSnapshot decimal(18,3) per inventory base unit; LineValue decimal(18,3); nullable SourceStocktakeVarianceDecisionAllocationId Guid correlation (required for StocktakeAdjustment); SourceVersion binary(8) NOT NULL; RowVersion.

Constraints:
- Unique (SourceBranchId, SourceRecordId) on movement headers and lines; filtered unique (SourceBranchId, SourceStocktakeVarianceDecisionAllocationId) on movement lines WHERE SourceStocktakeVarianceDecisionAllocationId IS NOT NULL.
- Branch `fulfillment.DeliveryReturnInspections.InventoryMovementId`/`InventoryQuarantineId` reference inventory rows only in the Branch database through optional local NO ACTION FKs to the Branch PKs (F-48-01); no Central copy of DeliveryReturnInspections exists, and these Central projections are referenced only by same-database Central rows through `(SourceBranchId, SourceRecordId)` keys — never cross-database.
- Unique (SourceBranchId, SourceOperationId, SourceTransactionType) for each movement posting purpose; this allows one operation to produce distinct explicitly typed stock effects without duplicate replay.
- Movement header → lines is 1:N using a local FK.
- Positive line quantity; non-negative cost/value; source/destination requirements follow the TD-32M movement matrix. StocktakeAdjustment lines require one unique SourceStocktakeVarianceDecisionAllocationId. Unique (SourceBranchId, MovementNumber).
- Central projections are append-only. Corrections arrive as new compensating movement records, never UPDATE/DELETE of posted movement facts.
- Central does not create a second InventoryMovement for its own stocktake decision; Branch posts the physical adjustment and synchronizes the resulting source movement.

### 3.3 inventory.InventoryBalances — Branch authoritative projection; Central reporting projection

Central projection grain is one Branch + Product + ProductUnit + WarehouseLocation + InventoryBatch. It retains the Branch's required batch relationship from TD-18.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CentralInventoryBalanceId | uniqueidentifier | No | Central projection PK; Guid v4 |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| SourceRecordId | uniqueidentifier | No | Source balance GUID |
| ProductId | uniqueidentifier | No | FK → Central catalog.Products |
| ProductUnitId | uniqueidentifier | No | FK → Central catalog.ProductUnits; Product inventory base unit |
| CentralWarehouseLocationId | uniqueidentifier | No | Local composite FK → Central WarehouseLocations (CentralWarehouseLocationId, SourceBranchId) |
| CentralInventoryBatchId | uniqueidentifier | No | Local composite FK to projected batch matching SourceBranchId + ProductId + ProductUnitId |
| OnHandQuantity | decimal(18,3) | No | >= 0; inventory base unit |
| ReservedQuantity | decimal(18,3) | No | >= 0; inventory base unit |
| QuarantinedQuantity | decimal(18,3) | No | >= 0; inventory base unit |
| OtherUnavailableQuantity | decimal(18,3) | No | >= 0; inventory base unit |
| SourceUpdatedAtUtc | datetime2(3) | No | Branch source update time |
| SynchronizedAtUtc | datetime2(3) | No | Central receipt time |
| SourceVersion | binary(8) | No | Branch rowversion |
| RowVersion | rowversion | No | Central projection concurrency |

SourceVersion binary(8) NOT NULL; Unique (SourceBranchId, SourceRecordId) and unique (SourceBranchId, ProductId, ProductUnitId, CentralWarehouseLocationId, CentralInventoryBatchId). The source `InventoryBalanceId` is stored only as SourceRecordId; it is not the Central PK. The balance-to-batch FK also verifies same Branch, Product and ProductUnit. Reserved, quarantined and other-unavailable buckets are mutually exclusive and cannot double-count the same physical quantity. Reserved + Quarantined + OtherUnavailable cannot exceed OnHandQuantity. Available quantity is derived, never stored as a second mutable total. This table is reporting-only; it cannot reserve, issue or adjust stock.

### 3.4 Other synchronized Branch facts

Central stores read-only synchronized projections of Branch-authoritative `StockReservations`, `InventoryQuarantines`, `InventoryDisposalRequests` and request lines, and completed `InventoryDisposals` and disposal lines. Mutable source-state projections are advanced only by a newer source version; completed disposal facts are append-only. `StockReservationAllocations` remain Branch-only under TD-13/TD-18; Central does not duplicate batch-allocation authority.

All Branch-originated headers and children use a Central-generated Guid PK, retain the source GUID in SourceRecordId, and enforce unique (SourceBranchId, SourceRecordId). Child rows use local Central FKs. SourceVersion is retained separately from Central RowVersion. No cross-database FK is created.

**StockReservations projection:** `CentralStockReservationId` Guid PK; SourceBranchId FK → org.Branches; SourceRecordId (source StockReservationId); OnlineOrderReservationId Guid; OnlineOrderId Guid; OnlineOrderLineId Guid; ProductId FK → catalog.Products; ProductUnitId Guid = inventory base unit FK → catalog.ProductUnits; RequestedProductUnitId Guid = commercial order-line unit with composite FK (ProductId, RequestedProductUnitId) → catalog.ProductUnits; RequestedQuantity decimal(18,3); BaseUnitConversionFactorSnapshot decimal(18,6); ConversionEffectiveFromUtc datetime2(3); Quantity decimal(18,3) = base-unit reserved quantity; composite FKs (OnlineOrderId, SourceBranchId) → online.Orders(OrderId, BranchId), (OnlineOrderReservationId, OnlineOrderId) → online.OrderReservations(OrderReservationId, OrderId), and (OnlineOrderId, OnlineOrderLineId, ProductId, RequestedProductUnitId) → online.OrderLines(OrderId, OrderLineId, ProductId, ProductUnitId); composite FK (ProductId, ProductUnitId) → catalog.ProductUnits and (ProductId, RequestedProductUnitId) → catalog.ProductUnits; ReservationStatus tinyint (Pending=1 / Accepted=2 / Released=3 / Consumed=4 / Rejected=5 / Expired=6); RequestedAtUtc; nullable AcceptedAtUtc; nullable ReleasedAtUtc; nullable ReleaseReason tinyint (OrderCancelled=1 / PaymentExpired=2 / FulfillmentComplete=3 / CentralCommand=4); SourceOperationId; SourceOccurredAtUtc; SynchronizedAtUtc; SourceVersion binary(8) NOT NULL; RowVersion. Unique (SourceBranchId, SourceRecordId), unique (OnlineOrderReservationId, OnlineOrderLineId) and unique (SourceBranchId, SourceOperationId, OnlineOrderLineId). CHECK RequestedQuantity > 0, BaseUnitConversionFactorSnapshot > 0 and Quantity = ROUND(RequestedQuantity * BaseUnitConversionFactorSnapshot,3); CHECK ReservationStatus IN (1,2,3,4,5,6); CHECK ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4); Quantity > 0. This is a coordination/read projection only; Branch acceptance, base-unit allocation and stock exclusion remain authoritative.

**InventoryQuarantines projection:** `CentralInventoryQuarantineId` Guid PK; SourceBranchId FK → org.Branches; SourceRecordId (source InventoryQuarantineId); CentralInventoryBatchId local composite FK → projected InventoryBatches (CentralInventoryBatchId, SourceBranchId); CentralWarehouseLocationId local FK → Central WarehouseLocations (CentralWarehouseLocationId, SourceBranchId); Quantity decimal(18,3) in inventory base unit; QuarantineReason tinyint (Damaged=1 / Expired=2 / NearExpiryHold=3 / Other=4); nullable ReasonDescription nvarchar(500); RecordedByEmployeeId FK → org.Employees (must have an effective assignment to SourceBranchId); RecordedAtUtc; QuarantineStatus tinyint (Active=1 / ReleasedToSellable=2 / DisposalRequested=3 / Disposed=4); SourceOccurredAtUtc; SynchronizedAtUtc; SourceVersion binary(8) NOT NULL; RowVersion. Unique (SourceBranchId, SourceRecordId) and alternate key (CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId). CHECK QuarantineReason IN (1,2,3,4) AND QuarantineStatus IN (1,2,3,4); Quantity > 0; ReasonDescription is required for Other.

**InventoryDisposalRequests projection:** `CentralInventoryDisposalRequestId` Guid PK; SourceBranchId FK → org.Branches; SourceRecordId (source InventoryDisposalRequestId); RequestedByEmployeeId FK → org.Employees (must have an effective assignment to SourceBranchId); RequestedAtUtc; RequestStatus tinyint (Submitted=1 / UnderReview=2 / Approved=3 / Rejected=4); Reason nvarchar(1000); SourceOccurredAtUtc; SynchronizedAtUtc; SourceVersion binary(8) NOT NULL; RowVersion. Unique (SourceBranchId, SourceRecordId) and alternate key (CentralInventoryDisposalRequestId, SourceBranchId). CHECK RequestStatus IN (1,2,3,4). Central decision authority is stored separately in InventoryDisposalDecisions.

**InventoryDisposalRequestLines projection:** `CentralInventoryDisposalRequestLineId` Guid PK; CentralInventoryDisposalRequestId Guid; SourceBranchId FK → org.Branches; SourceRecordId (source InventoryDisposalRequestLineId); CentralInventoryQuarantineId Guid; CentralInventoryBatchId Guid; composite FKs (CentralInventoryDisposalRequestId, SourceBranchId) → InventoryDisposalRequests and (CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId) → InventoryQuarantines; RequestedQuantity decimal(18,3) in inventory base unit; SynchronizedAtUtc datetime2(3). Unique (SourceBranchId, SourceRecordId); unique (CentralInventoryDisposalRequestId, CentralInventoryQuarantineId) and alternate keys (CentralInventoryDisposalRequestId, CentralInventoryDisposalRequestLineId) and (CentralInventoryDisposalRequestLineId, SourceBranchId, CentralInventoryQuarantineId, CentralInventoryBatchId); RequestedQuantity > 0; the Branch validates that the requested quantity does not exceed the currently quarantined, not-yet-disposed quantity for that exact batch/quarantine at request creation.

**Disposal request concurrency and remaining-quantity contract:** At Branch request creation, each referenced InventoryQuarantine must be Active. In the same Branch transaction as inserting the request and lines, atomically change QuarantineStatus from Active to DisposalRequested using its RowVersion (or an equivalent conditional update); if any row is not updated, reject the entire request. This guarantees at most one open disposal request per quarantine and prevents concurrent requests from reserving the same quarantined quantity. RequestedQuantity must not exceed the remaining quarantined quantity: original quarantine Quantity minus completed InventoryDisposalLines quantities for that quarantine. On Central rejection, the durable rejection command returns the quarantine to Active. After approval, it remains DisposalRequested until the full approved quantity has been physically executed and acknowledged; then Branch returns it to Active if any quarantined quantity remains, otherwise to Disposed. Partial executions are allowed, but cumulative executed quantity across all InventoryDisposals must never exceed the approved decision-line quantity. All quantity checks, disposal-line posting, quarantine status transitions and corresponding inventory movement commit in one Branch transaction with rowversion/conditional-update protection.


**Central InventoryDisposalDecisions:** InventoryDisposalDecisionId Guid PK; CentralInventoryDisposalRequestId Guid; Decision tinyint (Approve=1 / Reject=2); Reason nvarchar(1000); DecidedByUserId FK → auth.Users; DecidedAtUtc; OperationId Guid. Unique OperationId and unique (CentralInventoryDisposalRequestId) (one final decision per request) and alternate key (InventoryDisposalDecisionId, CentralInventoryDisposalRequestId); CHECK Decision IN (1,2). Decision rows are append-only. **InventoryDisposalDecisionLines:** InventoryDisposalDecisionLineId Guid PK; InventoryDisposalDecisionId Guid; CentralInventoryDisposalRequestId Guid; CentralInventoryDisposalRequestLineId Guid; composite FKs (InventoryDisposalDecisionId, CentralInventoryDisposalRequestId) → InventoryDisposalDecisions and (CentralInventoryDisposalRequestId, CentralInventoryDisposalRequestLineId) → InventoryDisposalRequestLines; ApprovedQuantity decimal(18,3) in inventory base unit; nullable Reason nvarchar(500). Unique (InventoryDisposalDecisionId, CentralInventoryDisposalRequestLineId) (composite FK target); ApprovedQuantity >= 0. The Application Layer transaction validates ApprovedQuantity <= RequestedQuantity, requires zero for rejected decisions, and requires a decision line for every request line before finalizing the parent decision.

**InventoryDisposals projection:** `CentralInventoryDisposalId` Guid PK; SourceBranchId FK → org.Branches; SourceRecordId (source InventoryDisposalId); CentralInventoryDisposalRequestId Guid; InventoryDisposalDecisionId Guid; alternate keys (CentralInventoryDisposalId, SourceBranchId), (CentralInventoryDisposalId, CentralInventoryDisposalRequestId) and (CentralInventoryDisposalId, InventoryDisposalDecisionId); composite FKs (CentralInventoryDisposalRequestId, SourceBranchId) → InventoryDisposalRequests and (InventoryDisposalDecisionId, CentralInventoryDisposalRequestId) → InventoryDisposalDecisions; ExecutedByEmployeeId FK → org.Employees (must have an effective assignment to SourceBranchId); ExecutedAtUtc; nullable EvidenceReference nvarchar(500); SourceOccurredAtUtc; SynchronizedAtUtc; SourceVersion binary(8) NOT NULL; RowVersion. Unique (SourceBranchId, SourceRecordId).

**InventoryDisposalLines projection:** `CentralInventoryDisposalLineId` Guid PK; CentralInventoryDisposalId Guid; SourceBranchId Guid FK → org.Branches; CentralInventoryDisposalRequestId Guid; CentralInventoryDisposalRequestLineId Guid; InventoryDisposalDecisionId Guid; composite FKs (CentralInventoryDisposalId, SourceBranchId) → InventoryDisposals and (CentralInventoryDisposalId, CentralInventoryDisposalRequestId) → InventoryDisposals and (CentralInventoryDisposalId, InventoryDisposalDecisionId) → InventoryDisposals and (CentralInventoryDisposalRequestId, CentralInventoryDisposalRequestLineId) → InventoryDisposalRequestLines and (CentralInventoryDisposalRequestLineId, SourceBranchId, CentralInventoryQuarantineId, CentralInventoryBatchId) → InventoryDisposalRequestLines and (InventoryDisposalDecisionId, CentralInventoryDisposalRequestLineId) → InventoryDisposalDecisionLines; SourceRecordId (source InventoryDisposalLineId); CentralInventoryBatchId Guid; CentralInventoryQuarantineId Guid; composite FK (CentralInventoryBatchId, SourceBranchId) → InventoryBatches and (CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId) → InventoryQuarantines; DisposedQuantity decimal(18,3) in inventory base unit; UnitCostSnapshot decimal(18,3) per inventory base unit; SynchronizedAtUtc datetime2(3). Unique (SourceBranchId, SourceRecordId); DisposedQuantity > 0; UnitCostSnapshot >= 0. Cumulative disposed quantity across all executions cannot exceed the approved quantity for the corresponding request line; enforce transactionally.



### 3.5 Warehouse and location reference projections

For Central reporting, inventory facts and stocktake planning, Central maintains read-only projections of Branch inventory.Warehouses and inventory.WarehouseLocations. These are required reference projections because Central stock facts and stocktake scopes use their local Central keys; Branch remains authoritative for warehouse/location configuration and sellability.

- Warehouses projection: CentralWarehouseId uniqueidentifier PK generated by Central; SourceBranchId FK → org.Branches; SourceRecordId (source WarehouseId); WarehouseCode nvarchar(30); Name nvarchar(120); IsDefault bit; IsActive bit; SourceVersion binary(8) NOT NULL; SourceOccurredAtUtc datetime2(3); SynchronizedAtUtc datetime2(3); RowVersion. Alternate key (CentralWarehouseId, SourceBranchId); unique (SourceBranchId, SourceRecordId), unique (SourceBranchId, WarehouseCode), and filtered unique (SourceBranchId) WHERE IsDefault=1 AND IsActive=1.
- WarehouseLocations projection: CentralWarehouseLocationId uniqueidentifier PK generated by Central; SourceBranchId FK → org.Branches; SourceRecordId (source WarehouseLocationId); SourceWarehouseId Branch GUID correlation; CentralWarehouseId local composite FK → Warehouses (CentralWarehouseId, SourceBranchId); SourceParentLocationId nullable Branch GUID correlation; nullable CentralParentLocationId local composite self-FK (CentralParentLocationId, SourceBranchId, CentralWarehouseId); LocationCode nvarchar(40); Name nvarchar(120); LocationType tinyint (SalesFloor=1 / Backroom=2 / Refrigerator=3 / Other=4); IsSellableLocation bit; IsActive bit; SourceVersion binary(8) NOT NULL; SourceOccurredAtUtc datetime2(3); SynchronizedAtUtc datetime2(3); RowVersion. Alternate keys (CentralWarehouseLocationId, SourceBranchId) and (CentralWarehouseLocationId, SourceBranchId, CentralWarehouseId); unique (SourceBranchId, SourceRecordId) and unique (SourceBranchId, CentralWarehouseId, LocationCode); CHECK LocationType IN (1,2,3,4). Parent location must be in the same Branch and Warehouse; self-parenting and cycles are rejected transactionally.
- Parent locations are synchronized before children; a child with an unavailable parent projection is deferred/retried. Stock facts store the matching CentralWarehouseId/CentralWarehouseLocationId local FK together with SourceBranchId. Source Branch warehouse/location GUIDs remain recoverable through the projection SourceRecordId mapping; no source identity is rewritten.
- Central reference rows are retained while referenced by any batch, balance, movement, quarantine, reorder policy or stocktake scope. Branch deactivation is synchronized as IsActive=0; hard deletion is restricted once historical stock facts reference the row.
- No cross-database FK is created. Dependent stock facts and stocktake scope rows are deferred until the matching warehouse/location projection exists; these reference projections are part of the required Central physical package.

Reservation acceptance/release, quarantine state changes and disposal execution remain Branch-authoritative under TD-18/TD-31. Central decisions are durable commands under TD-12; they never directly mutate Branch projection/source facts. A rejected disposal request is final; resubmission requires a new Branch request. A disposal execution is projected only after the Branch has committed the actual stock movement and acknowledgement.

## 4. Central stocktake governance

### 4.1 inventory.Stocktakes

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeId | uniqueidentifier | No | PK; Guid v4 |
| StocktakeCode | nvarchar(50) | No | Unique Central reference, preserving TD-18 name |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| StocktakeType | tinyint | No | Full=1 / Partial=2 / Surprise=3, preserving TD-18 semantics |
| StocktakeStatus | tinyint | No | Draft=1 / Freezing=2 / Counting=3 / Recount=4 / Investigation=5 / AwaitingClosure=6 / Closed=7 / Cancelled=8, preserving TD-18 lifecycle |
| CreatedAtUtc | datetime2(3) | No | UTC |
| FreezeRequestedAtUtc | datetime2(3) | Yes | UTC |
| StartedAtUtc | datetime2(3) | Yes | UTC after durable Branch freeze acknowledgement |
| ClosedAtUtc | datetime2(3) | Yes | UTC |
| CancelledAtUtc | datetime2(3) | Yes | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor FK → auth.Users |
| CancellationReason | nvarchar(1000) | Yes | Required when cancelled |
| RowVersion | rowversion | No | Concurrency token |

Indexes: unique StocktakeCode; alternate key (StocktakeId, BranchId); index (BranchId, StocktakeStatus, CreatedAtUtc). CHECK StocktakeType IN (1,2,3) and StocktakeStatus IN (1,2,3,4,5,6,7,8); CHECK (StocktakeStatus=1 AND StartedAtUtc IS NULL AND ClosedAtUtc IS NULL) OR (StocktakeStatus=2 AND FreezeRequestedAtUtc IS NOT NULL AND StartedAtUtc IS NULL AND ClosedAtUtc IS NULL) OR (StocktakeStatus IN (3,4,5,6) AND StartedAtUtc IS NOT NULL AND ClosedAtUtc IS NULL) OR (StocktakeStatus=7 AND StartedAtUtc IS NOT NULL AND ClosedAtUtc IS NOT NULL) OR StocktakeStatus=8; CHECK (StocktakeStatus=8 AND CancelledAtUtc IS NOT NULL AND CancellationReason IS NOT NULL) OR (StocktakeStatus<>8 AND CancelledAtUtc IS NULL AND CancellationReason IS NULL). Only one active stocktake with an overlapping scope may run for the same Branch; overlap is checked transactionally against scope lines and active sessions.

### 4.2 inventory.StocktakeScopeLines

Columns: StocktakeScopeLineId Guid PK; StocktakeId Guid; BranchId Guid; composite FK (StocktakeId, BranchId) → Stocktakes alternate key; ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits (must be the Product inventory base unit); composite FK (ProductId, ProductUnitId) → catalog.ProductUnits alternate key; nullable CentralWarehouseLocationId Guid local composite FK → Central WarehouseLocations (CentralWarehouseLocationId, BranchId); nullable ExpectedQuantitySnapshot decimal(18,3); ScopeSequence int; CreatedAtUtc datetime2(3); RowVersion. CHECK ScopeSequence > 0; CHECK ExpectedQuantitySnapshot IS NULL OR ExpectedQuantitySnapshot >= 0. Scope rows are created before the freeze request so their exact immutable scope can be hashed and sent to Branch. ExpectedQuantitySnapshot is populated only after the Branch confirms that the exact-scope freeze is durably applied; it is never shown to counters.

- Scope is explicit and immutable after freeze acknowledgement.
- Unique (StocktakeId, ScopeSequence), unique (StocktakeId, StocktakeScopeLineId) for composite child FKs, and unique (StocktakeId, ProductId, ProductUnitId, CentralWarehouseLocationId). SQL Server NULL uniqueness semantics are intentional for the nullable location scope.
- NULL CentralWarehouseLocationId means all eligible locations for that product/unit in the Branch, according to approved scope rules. ExpectedQuantitySnapshot remains NULL before a successful freeze acknowledgement and is populated for every scope row in the same Central transaction that records the verified acknowledgement.
- Expected quantity is never exposed to the counter.

### 4.3 inventory.StocktakeFreezeAcknowledgements

Columns: StocktakeFreezeAcknowledgementId Guid PK; StocktakeId Guid; BranchId Guid; composite FK (StocktakeId, BranchId) → Stocktakes alternate key (StocktakeId, BranchId); BranchOperationId Guid; ScopeHash binary(32); nullable InventorySnapshotHash binary(32); AcknowledgementStatus tinyint (Pending=1 / Frozen=2 / Failed=3 / Released=4); RequestedAtUtc datetime2(3); nullable AcknowledgedAtUtc; nullable ReleasedAtUtc; nullable RejectionCode nvarchar(80); RowVersion.

Unique (StocktakeId, BranchId) and unique (BranchId, BranchOperationId). CHECK AcknowledgementStatus IN (1,2,3,4). CHECK (AcknowledgementStatus=1 AND AcknowledgedAtUtc IS NULL AND InventorySnapshotHash IS NULL AND ReleasedAtUtc IS NULL AND RejectionCode IS NULL) OR (AcknowledgementStatus=2 AND AcknowledgedAtUtc IS NOT NULL AND InventorySnapshotHash IS NOT NULL AND ReleasedAtUtc IS NULL AND RejectionCode IS NULL) OR (AcknowledgementStatus=3 AND AcknowledgedAtUtc IS NOT NULL AND InventorySnapshotHash IS NULL AND ReleasedAtUtc IS NULL AND RejectionCode IS NOT NULL) OR (AcknowledgementStatus=4 AND AcknowledgedAtUtc IS NOT NULL AND InventorySnapshotHash IS NOT NULL AND ReleasedAtUtc IS NOT NULL AND RejectionCode IS NULL). Status values are Pending=1, Frozen=2, Failed=3, Released=4. Stocktake may enter Counting only after Frozen acknowledgement for the exact scope hash. Release is a separate durable Central command and Branch acknowledgement. Restart or elapsed local time never releases a stocktake lock.

### 4.3.1 Exact stock snapshot capture boundary

The Central freeze command carries the immutable requested scope, not a quantity inferred from a possibly stale Central InventoryBalances projection. The Branch applies the stocktake lock and returns the exact expected quantity for every requested scope line together with ScopeHash and InventorySnapshotHash. Central verifies both hashes, then persists StocktakeScopeLines with their non-null ExpectedQuantitySnapshot values and records both hashes plus the Branch operation identity in StocktakeFreezeAcknowledgements as Frozen. Only after all scope rows have non-null ExpectedQuantitySnapshot values and the acknowledgement are committed may StocktakeStatus advance to Counting. If the Branch cannot return a complete exact-scope snapshot, the acknowledgement is Failed and counting does not start.

InventorySnapshotHash is required when the acknowledgement reaches Frozen or Released; it remains NULL while Pending or Failed. The status/time/hash CHECK requires AcknowledgedAtUtc and InventorySnapshotHash for Frozen/Released, requires RejectionCode for Failed, and requires ReleasedAtUtc only for Released. It is the SHA-256 hash of the canonical ordered scope plus Branch quantities at the durable freeze boundary. The snapshot payload itself is validated and persisted as the individual StocktakeScopeLines; the hash is retained for integrity/replay verification. A duplicate acknowledgement with the same BranchOperationId and matching hashes returns the original result; a conflicting hash is quarantined and cannot replace the frozen snapshot.


### 4.4 inventory.StocktakeAssignments

Columns: StocktakeAssignmentId Guid PK; StocktakeId Guid FK; AssignedEmployeeId Guid FK → org.Employees; nullable StocktakeScopeLineId Guid; composite FK (StocktakeId, StocktakeScopeLineId) → StocktakeScopeLines when scoped; AssignedByUserId Guid FK → auth.Users; AssignedAtUtc datetime2(3); nullable CompletedAtUtc; AssignmentStatus tinyint (Active=1 / Completed=2 / Revoked=3); RowVersion. CHECK AssignmentStatus IN (1,2,3).

Add alternate key (StocktakeId, StocktakeAssignmentId) for count/recount composite FKs. When StocktakeScopeLineId is non-null, enforce composite FK (StocktakeId, StocktakeScopeLineId) → StocktakeScopeLines so a scoped assignment cannot point to another stocktake's scope. A unique active assignment per Stocktake/AssignedEmployee/scope is enforced with filtered unique indexes. For session-wide assignments use unique (StocktakeId, AssignedEmployeeId) WHERE StocktakeScopeLineId IS NULL AND AssignmentStatus=1; for scoped assignments use unique (StocktakeId, AssignedEmployeeId, StocktakeScopeLineId) WHERE StocktakeScopeLineId IS NOT NULL AND AssignmentStatus=1. Only assigned authorized employees with an effective assignment to the Stocktake.BranchId can submit counts/recounts.

### 4.5 inventory.StocktakeLines and inventory.StocktakeRecounts

StocktakeLines: StocktakeLineId Guid PK; StocktakeId Guid FK; StocktakeScopeLineId Guid; StocktakeAssignmentId Guid; composite FKs (StocktakeId, StocktakeScopeLineId) → StocktakeScopeLines and (StocktakeId, StocktakeAssignmentId) → StocktakeAssignments; CountedQuantity decimal(18,3) in inventory base unit; CountedByEmployeeId Guid FK → org.Employees; CountedAtUtc datetime2(3); CountSequence tinyint (1 for first count); nullable DeviceId Guid; OperationId Guid; RowVersion. Exactly one first-count row is allowed per scope line; subsequent counts are StocktakeRecounts. CHECK CountSequence=1; CHECK CountedQuantity >= 0.

StocktakeRecounts: StocktakeRecountId Guid PK; StocktakeId Guid; StocktakeLineId Guid; StocktakeAssignmentId Guid; composite FKs (StocktakeId, StocktakeLineId) → StocktakeLines and (StocktakeId, StocktakeAssignmentId) → StocktakeAssignments; RecountSequence tinyint (starts at 2); RecountedQuantity decimal(18,3) in inventory base unit; RecountedByEmployeeId Guid FK → org.Employees; RecountedAtUtc datetime2(3); nullable Reason nvarchar(500); OperationId Guid; RowVersion. CHECK RecountSequence >= 2; Reason is required for RecountSequence > 2.

Unique StocktakeLines.StocktakeScopeLineId (one first count per scope line), alternate key (StocktakeId, StocktakeLineId), unique (StocktakeLineId, RecountSequence), and unique OperationId in each table. CountedByEmployeeId must equal the AssignedEmployeeId on StocktakeAssignmentId and the assignment must be active at submission time. RecountedByEmployeeId must likewise match the referenced active StocktakeAssignmentId. For both count and recount, the assignment must be session-wide (StocktakeScopeLineId IS NULL) or its StocktakeScopeLineId must exactly match the counted line's scope. Validate this in the same submission transaction. Quantities are >= 0. Count submissions are immutable; corrections create a recount row.

### 4.6 inventory.StocktakeVarianceCases, StocktakeVarianceDecisions and StocktakeSessionEvents

- VarianceCases: StocktakeVarianceCaseId Guid PK; StocktakeId Guid; StocktakeScopeLineId Guid; composite FK (StocktakeId, StocktakeScopeLineId) → StocktakeScopeLines; SystemQuantitySnapshot decimal(18,3) in inventory base unit; FinalCountQuantity decimal(18,3) in inventory base unit; VarianceQuantity decimal(18,3) in inventory base unit; nullable VarianceReasonCode tinyint (Damage=1 / Expiry=2 / TheftOrLoss=3 / ReceivingError=4 / SaleError=5 / TransferError=6 / Other=7); nullable OtherReasonDescription nvarchar(1000); nullable InvestigationNotes nvarchar(2000); CaseStatus tinyint (Open=1 / UnderInvestigation=2 / AwaitingDecision=3 / Resolved=4); nullable CurrentDecisionSequence int; CreatedAtUtc datetime2(3); RowVersion. Unique (StocktakeId, StocktakeScopeLineId). CHECK CaseStatus IN (1,2,3,4); CHECK SystemQuantitySnapshot >= 0 AND FinalCountQuantity >= 0; CHECK VarianceQuantity = FinalCountQuantity - SystemQuantitySnapshot AND VarianceQuantity <> 0; CHECK VarianceReasonCode IS NULL OR VarianceReasonCode IN (1,2,3,4,5,6,7); OtherReasonDescription is required when VarianceReasonCode=7. SystemQuantitySnapshot must equal the frozen StocktakeScopeLines.ExpectedQuantitySnapshot for the same scope; the Application Layer validates this inside the variance-creation transaction and never recomputes it from the current Central balance. CurrentDecisionSequence identifies the currently effective decision without mutating historical decision rows; add composite FK (StocktakeVarianceCaseId, CurrentDecisionSequence) to StocktakeVarianceDecisions after both tables are created.
- VarianceDecisions: StocktakeVarianceDecisionId Guid PK; StocktakeVarianceCaseId Guid FK; Decision tinyint (ApproveAdjustment=1 / RejectAdjustment=2); nullable ApprovedAdjustmentQuantity decimal(18,3) in inventory base unit; DecidedByUserId Guid FK → auth.Users; DecidedAtUtc datetime2(3); Reason nvarchar(1000); OperationId Guid; DecisionSequence int; RowVersion. Unique (StocktakeVarianceCaseId, DecisionSequence) and unique OperationId. Decision rows are append-only; inserting a new decision and updating the parent VarianceCase.CurrentDecisionSequence occur in one Central transaction. CHECK Decision IN (1,2); CHECK DecisionSequence >= 1; ApprovedAdjustmentQuantity is required and > 0 for ApproveAdjustment and must be NULL for RejectAdjustment; it is an absolute quantity, and the stock movement direction is derived from the sign of VarianceQuantity. The approved quantity cannot exceed ABS(VarianceQuantity).
- SessionEvents: StocktakeSessionEventId Guid PK; StocktakeId Guid FK; EventType tinyint (Started=1 / Cancelled=2 / Closed=3 / FreezeRequested=4 / FreezeReleased=5); ActorUserId Guid NOT NULL FK → auth.Users; OccurredAtUtc datetime2(3); Reason nvarchar(1000) NULL; CorrelationId Guid; OperationId Guid; nullable EventPayload nvarchar(2000); unique OperationId. CHECK EventType IN (1,2,3,4,5); Payload is validated and contains no secrets.

When the first count differs from the frozen expected quantity, a second count is required. Matching first/second counts proceed to Central review; differing counts require investigation and are not automatically resolved. Central decision acceptance does not itself post inventory. It sends a durable adjustment command to Branch; Branch posts the stocktake adjustment movement and acknowledges it. Stocktake closes only after all required adjustments and freeze-release acknowledgements are durably confirmed.

## 5. Central stock transfer authority

### 5.1 inventory.StockTransfers

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferId | uniqueidentifier | No | PK; Guid v4 |
| TransferNumber | nvarchar(50) | No | Unique Central reference |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| DestinationBranchId | uniqueidentifier | No | FK → org.Branches; different from source |
| TransferStatus | tinyint | No | Requested=1 / Approved=2 / Rejected=3 / Dispatched=4 / PartiallyReceived=5 (active transfer-level status when some lines are received and others remain pending) / Received=6 / DifferenceReview=7 / Closed=8, preserving TD-18 lifecycle |
| RequestedByEmployeeId | uniqueidentifier | No | FK → Central org.Employees; requester must have an effective assignment to SourceBranchId |
| RequestedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver; FK → auth.Users |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RejectedByUserId | uniqueidentifier | Yes | Central decision actor FK → auth.Users |
| RejectedAtUtc | datetime2(3) | Yes | UTC |
| DispatchedByUserId | uniqueidentifier | Yes | Central employee authorizing/executing physical dispatch; FK → auth.Users |
| DispatchedAtUtc | datetime2(3) | Yes | UTC Branch event |
| ReceivedByUserId | uniqueidentifier | Yes | Central employee authorizing/executing physical receipt; FK → auth.Users |
| ReceivedAtUtc | datetime2(3) | Yes | UTC Branch event |
| Reason | nvarchar(1000) | No | Business reason |
| RowVersion | rowversion | No | Concurrency token |

Unique TransferNumber; CHECK SourceBranchId <> DestinationBranchId; CHECK TransferStatus IN (1,2,3,4,5,6,7,8). CHECK (TransferStatus=1 AND ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL AND RejectedByUserId IS NULL AND RejectedAtUtc IS NULL) OR (TransferStatus=2 AND ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL AND RejectedByUserId IS NULL AND RejectedAtUtc IS NULL) OR (TransferStatus=3 AND RejectedByUserId IS NOT NULL AND RejectedAtUtc IS NOT NULL AND ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR (TransferStatus IN (4,5,6,7,8) AND ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL AND RejectedByUserId IS NULL AND RejectedAtUtc IS NULL); CHECK (TransferStatus IN (4,5,6,7,8) AND DispatchedByUserId IS NOT NULL AND DispatchedAtUtc IS NOT NULL) OR (TransferStatus IN (1,2,3) AND DispatchedByUserId IS NULL AND DispatchedAtUtc IS NULL); CHECK (TransferStatus IN (5,6,7,8) AND ReceivedByUserId IS NOT NULL AND ReceivedAtUtc IS NOT NULL) OR (TransferStatus IN (1,2,3,4) AND ReceivedByUserId IS NULL AND ReceivedAtUtc IS NULL); index (SourceBranchId, TransferStatus) and (DestinationBranchId, TransferStatus).

### 5.2 inventory.StockTransferLines

Columns: StockTransferLineId Guid PK; StockTransferId Guid FK; LineNumber int NOT NULL (>0); ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits (inventory base unit); composite FK (ProductId, ProductUnitId) → catalog.ProductUnits alternate key; CentralSourceInventoryBatchId Guid NOT NULL local composite FK → InventoryBatches (CentralInventoryBatchId, ProductId, ProductUnitId); RequestedQuantity decimal(18,3) in inventory base unit; ApprovedQuantity decimal(18,3) in inventory base unit; nullable DispatchedQuantity decimal(18,3) in inventory base unit; UnitCostSnapshot decimal(18,3) per inventory base unit; RowVersion. ReceivedQuantity, remaining quantity and DifferenceQuantity are derived from the StockTransferReceiptLines set and are not authoritative columns on this row.

- RequestedQuantity > 0; ApprovedQuantity/DispatchedQuantity/ReceivedQuantity >= 0; ApprovedQuantity <= RequestedQuantity.
- DispatchedQuantity <= ApprovedQuantity; CHECK UnitCostSnapshot >= 0. Application validation ensures CentralSourceInventoryBatchId belongs to the transfer SourceBranchId and matches the line ProductId/ProductUnitId. Receipt totals, remaining quantity and difference are derived from the authorized/accepted StockTransferReceiptLines set. An over-receipt requires a separate Central exception authorization; no unapproved excess enters destination stock.
- Unique (StockTransferId, LineNumber), alternate key (StockTransferId, StockTransferLineId), and alternate key (StockTransferLineId, ProductId, ProductUnitId) support deterministic line identity and same-transfer composite FKs. There is no destination-batch FK on this line. Each accepted installment is represented by one StockTransferReceiptLine projection and one destination batch; OriginalQuantity equals the installment quantity and is immutable. Cumulative received quantity is SUM(StockTransferReceiptLines.ReceivedQuantity); remaining quantity and difference are derived.

### 5.3 inventory.StockTransferEvents and StockTransferBranchEvents

Central StockTransferEvents: StockTransferEventId Guid PK; StockTransferId Guid FK; EventType tinyint (Requested=1 / Approved=2 / Rejected=3 / DispatchAuthorized=4 / Dispatched=5 / ReceiptAuthorized=6 / Received=7 / DifferenceRecorded=8 / Closed=9); ActorUserId Guid NOT NULL FK → auth.Users; OccurredAtUtc datetime2(3); nullable Reason nvarchar(1000); OperationId Guid; nullable EventPayload nvarchar(2000); RowVersion. Unique (StockTransferId, OperationId) within the transfer event authority; CHECK EventType IN (1,2,3,4,5,6,7,8,9).

StockTransferBranchEvents is a Central synchronized projection of source/destination Branch dispatch/receipt facts: CentralStockTransferBranchEventId Guid PK generated by Central; StockTransferId Guid local FK; StockTransferLineId Guid local FK → Central StockTransferLines; SourceBranchId Guid FK → org.Branches; SourceRecordId Guid (source StockTransferBranchEventId); BranchRole tinyint (Source=1 / Destination=2); EventType tinyint (DispatchApplied=1 / ReceiptApplied=2 / DifferenceObserved=3); nullable CentralStockTransferReceiptLineId Guid local FK → Central StockTransferReceiptLines (required for ReceiptApplied and NULL otherwise); CentralInventoryMovementId Guid local composite FK → InventoryMovements (CentralInventoryMovementId, SourceBranchId); OccurredAtUtc datetime2(3); SourceOperationId Guid; SourceVersion binary(8) NOT NULL; SynchronizedAtUtc datetime2(3); RowVersion rowversion; unique (SourceBranchId, SourceRecordId), unique (SourceBranchId, SourceOperationId, StockTransferLineId, EventType); filtered unique (SourceBranchId, StockTransferLineId) WHERE EventType=DispatchApplied. ReceiptApplied is idempotent per receipt authorization/operation and may occur multiple times for one transfer line. CHECK BranchRole IN (1,2) AND EventType IN (1,2,3); composite FK (StockTransferId, StockTransferLineId) → StockTransferLines; BranchRole=Source requires SourceBranchId=StockTransfers.SourceBranchId and BranchRole=Destination requires SourceBranchId=StockTransfers.DestinationBranchId (validated transactionally). BranchRole must match the SourceBranchId/DestinationBranchId on StockTransfers; the source Branch InventoryMovementId is resolved to CentralInventoryMovementId using (SourceBranchId, SourceRecordId) before this projection row is persisted.

`PartiallyReceived=5` remains an active transfer-level status while any dispatched quantity remains unreceived. TD-32M also permits multiple separately authorized receipt installments for the same StockTransferLine; the transfer-line total is derived from its receipt-line projection.

Central approval/commands never mutate Branch inventory directly. Source Branch dispatch and destination Branch receipt each post their own immutable inventory movements in local transactions. In-transit stock is not counted as available at either Branch. Partial receipt/shortage/damage is represented as explicit Branch event evidence and a Central exception decision. The append-only Central DifferenceRecorded StockTransferEvent carries a validated JSON payload identifying each affected StockTransferLineId, actual dispatched/received quantities, the Central resolution/authorized quantity, decision reason and correlation to the durable Branch command. An unapproved overage is not added to sellable destination stock; it remains an explicit exception until a Central decision is applied by Branch command.

## 6. Central replenishment and expiry policies

### 6.1 inventory.ReorderPolicies

Columns: ReorderPolicyId Guid PK; nullable BranchId Guid FK → org.Branches (NULL means company default); ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits and must be the Product inventory base unit; composite FK (ProductId, ProductUnitId) → catalog.ProductUnits alternate key; MinimumQuantity, TargetQuantity and ReorderQuantity are all expressed in that base unit; nullable CentralWarehouseId Guid local composite FK → Central Warehouses (CentralWarehouseId, BranchId); MinimumQuantity decimal(18,3); TargetQuantity decimal(18,3); ReorderQuantity decimal(18,3); IsActive bit; EffectiveFromUtc datetime2(3); nullable EffectiveToUtc; CreatedByUserId Guid FK → auth.Users; CreatedAtUtc datetime2(3); UpdatedByUserId Guid FK → auth.Users; UpdatedAtUtc datetime2(3); RowVersion.

CHECK quantities >= 0; TargetQuantity >= MinimumQuantity; ReorderQuantity > 0; EffectiveToUtc > EffectiveFromUtc when supplied. Use unique indexes on (BranchId, ProductId, ProductUnitId, CentralWarehouseId, EffectiveFromUtc) WHERE BranchId IS NOT NULL and on (ProductId, ProductUnitId, EffectiveFromUtc) WHERE BranchId IS NULL. These prevent duplicate version starts while allowing current, historical and future-dated versions. Overlapping effective periods for the same scope are rejected transactionally. CHECK BranchId IS NOT NULL OR CentralWarehouseId IS NULL. Branch receives approved read-only versioned projection; Central alone changes policy.

### 6.2 inventory.ExpiryAlertPolicies

Columns: ExpiryAlertPolicyId Guid PK; nullable BranchId Guid FK → org.Branches; nullable ProductCategoryId Guid FK → catalog.ProductCategories; nullable ProductId Guid FK → catalog.Products; AlertDaysBeforeExpiry int; MinimumRemainingQuantity decimal(18,3) in Product inventory base unit; AlertImportance tinyint (Info=1 / Low=2 / Medium=3 / High=4 / Critical=5); IsActive bit; EffectiveFromUtc datetime2(3); nullable EffectiveToUtc; CreatedByUserId Guid FK → auth.Users; CreatedAtUtc datetime2(3); UpdatedByUserId Guid FK → auth.Users; UpdatedAtUtc datetime2(3); RowVersion.

CHECK AlertDaysBeforeExpiry >= 0 and MinimumRemainingQuantity >= 0; CHECK EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc; CHECK NOT (ProductId IS NOT NULL AND ProductCategoryId IS NOT NULL). NULL/NULL represents the configured default scope. Exactly one of ProductId, ProductCategoryId or configured default scope is selected. Use separate unique indexes by scope and EffectiveFromUtc: (BranchId, ProductId, EffectiveFromUtc) WHERE BranchId IS NOT NULL AND ProductId IS NOT NULL; (BranchId, ProductCategoryId, EffectiveFromUtc) WHERE BranchId IS NOT NULL AND ProductCategoryId IS NOT NULL; (BranchId, EffectiveFromUtc) WHERE BranchId IS NOT NULL AND ProductId IS NULL AND ProductCategoryId IS NULL; and corresponding company-default indexes: (ProductId, EffectiveFromUtc) WHERE BranchId IS NULL AND ProductId IS NOT NULL; (ProductCategoryId, EffectiveFromUtc) WHERE BranchId IS NULL AND ProductCategoryId IS NOT NULL; and (EffectiveFromUtc) WHERE BranchId IS NULL AND ProductId IS NULL AND ProductCategoryId IS NULL. These prevent duplicate version starts while allowing historical/future versions. Overlapping effective periods at the same scope/specificity are rejected transactionally. Branch receives approved policy projection.

### 6.3 inventory.StockIncreaseRequests and StockIncreaseRequestDecisions

StockIncreaseRequests: CentralStockIncreaseRequestId Guid PK (Central-generated); SourceBranchId Guid FK → org.Branches; SourceRecordId Guid (source Branch StockIncreaseRequestId); ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits and must be the Product inventory base unit; composite FK (ProductId, ProductUnitId) → catalog.ProductUnits alternate key; RequestedQuantity decimal(18,3) in inventory base unit; Reason nvarchar(1000); RequestedByEmployeeId Guid FK → org.Employees (must have an effective assignment to SourceBranchId); RequestedAtUtc datetime2(3); RequestStatus tinyint (Submitted=1 / UnderReview=2 / Approved=3 / Rejected=4 / Cancelled=5 / Closed=6); SourceOperationId Guid; SourceOccurredAtUtc datetime2(3); SynchronizedAtUtc datetime2(3); SourceVersion binary(8) NOT NULL; RowVersion.

StockIncreaseRequestDecisions: StockIncreaseRequestDecisionId Guid PK; CentralStockIncreaseRequestId Guid FK → Central StockIncreaseRequests; Decision tinyint (Approve=1 / Reject=2 / Adjust=3); nullable ApprovedQuantity decimal(18,3) in inventory base unit; DecidedByUserId Guid FK → auth.Users; DecidedAtUtc datetime2(3); Reason nvarchar(1000); DecisionSequence int; OperationId Guid; RowVersion. Unique (CentralStockIncreaseRequestId, DecisionSequence) and unique OperationId. Decision rows are append-only; allocate DecisionSequence in a Central transaction using a serializable/range lock over the unique (CentralStockIncreaseRequestId, DecisionSequence) index, with the unique constraint as the final duplicate guard. The latest effective decision is the row with the highest DecisionSequence. No Central-owned mutable decision pointer is stored on the Branch-originated projection. CHECK Decision IN (1,2,3); CHECK DecisionSequence >= 1; ApprovedQuantity is required and > 0 for Approve/Adjust, and NULL for Reject. Adjusted/approved quantity is capped by the requested quantity; Central approval alone does not create stock. 

Unique (SourceBranchId, SourceRecordId) and unique (SourceBranchId, SourceOperationId) for request creation; CHECK RequestedQuantity > 0; CHECK RequestStatus IN (1,2,3,4,5,6); decisions are append-only and idempotent with unique OperationId. Branch status changes to Approved/Rejected only after applying the corresponding durable Central decision command. Approval authorizes the relevant procurement/replenishment workflow but does not create stock or a receipt by itself.

## 7. Constraints, indexes and transaction boundaries

- Every Central mutable governance header has rowversion. Every Branch-originated projection has a unique source identity and is read-only.
- All quantities use decimal(18,3); monetary rounding is never reused for stock quantity or unit conversion.
- All status/type codes are tinyint with named CHECK constraints and a documented stable code mapping. Unknown values are rejected.
- Every ProductId/ProductUnitId pair uses the composite FK to the approved `catalog.ProductUnits(ProductId, ProductUnitId)` alternate key; separate FKs alone are insufficient because they could pair a product with another product's unit. Branch-specific location/source transaction references remain GUID correlations unless a corresponding Central projection exists. Where a projected batch exists, child projections must use a Central-local composite FK that verifies the batch belongs to the same SourceBranchId and ProductId/ProductUnitId. Where a projection has only a batch GUID and no product/unit columns, it uses the batch alternate key `(CentralInventoryBatchId, SourceBranchId)`.
- No cascade delete for financial/stock history. Referenced masters are deactivated, not hard-deleted.
- Stocktake approval/freeze, count/recount, variance decision, adjustment command, Branch movement and freeze release are separate durable state transitions.
- Transfer approval, source dispatch, destination receipt, movement posting and exception handling are separate durable state transitions. Each Branch commits its local movement before acknowledging Central.
- Central projection writes, Inbox/ProcessedOperations and acknowledgement Outbox effects follow TD-12 transaction/idempotency boundaries.
- Central reporting never uses projected balances as stock authority for a sale or reservation; the responsible Branch validates and commits availability atomically.

## 8. Required SQL Server integration tests

- Duplicate source projection replay and same source identity with conflicting payload.
- One Central OrderReservation correlates to multiple Branch StockReservations, exactly one per OrderLine; same-line retries are idempotent, and mismatched OrderId/BranchId/OrderLineId/ProductId/ProductUnitId composite references are rejected.
- Two Branches projecting same source record GUID without collision because SourceBranchId is part of the unique key.
- Stocktake scope overlap and concurrent freeze attempts.
- Stocktake cannot enter Counting before exact-scope Branch freeze acknowledgement.
- Process restart does not release stocktake lock; release requires durable Central command/Branch acknowledgement.
- Blind counts do not expose expected quantity; duplicate count OperationId is idempotent.
- Concurrent variance decisions and adjustment command replay do not post duplicate stock movements; count/assignment/variance rows cannot cross Stocktake sessions or Branch scope.
- Disposal execution lines must match the approved decision line, request, quarantine and batch; concurrent partial executions cannot exceed the approved quantity.
- Transfer cannot target the same Branch; duplicate dispatch/receipt messages do not duplicate movements; actor/status constraints and BranchRole-to-source/destination correlation are enforced. DispatchApplied is unique once per Branch/StockTransferLine. Multiple ReceiptApplied events are allowed for one transfer line but are unique per ReceiptAuthorizationId/OperationId and each must reference one receipt-line projection, one destination batch and one movement. PartiallyReceived=5 remains active while dispatched quantity remains unreceived.
- Partial receipt, shortage and damaged quantity remain traceable and do not overstate destination stock.
- Reorder policy overlapping validity and duplicate active scope are rejected.
- Branch projection rows cannot be edited through ordinary Central application paths.
- InventoryBalances projection can be reconciled against immutable movement/reservation/quarantine facts without mutating history.

## 9. Approval boundary

This supplement defines Central inventory physical mapping and synchronized read-only projections. It does not create SQL DDL, EF Core entities, migrations or implementation code. The complete Central and Branch physical packages must still pass cross-document reconciliation and owner approval before migration generation.


## 10. Physical index clarifications and source ownership

### 10.1 Count and variance history

- StocktakeScopeLines uses unique (StocktakeId, ProductId, ProductUnitId, CentralWarehouseLocationId). SQL Server NULL semantics are intentional: one scope row exists for each exact product/unit and nullable location combination. ExpectedQuantitySnapshot is nullable only during Draft/Freezing and must be populated for every scope row before the session enters Counting. ScopeSequence is separately unique within a Stocktake. Application validation also rejects overlapping broad (NULL location) and narrower scopes within the same session.
- StocktakeAssignments has alternate key (StocktakeId, StocktakeAssignmentId) and two filtered unique indexes: (StocktakeId, AssignedEmployeeId) WHERE StocktakeScopeLineId IS NULL AND AssignmentStatus=1; and (StocktakeId, AssignedEmployeeId, StocktakeScopeLineId) WHERE StocktakeScopeLineId IS NOT NULL AND AssignmentStatus=1.
- StocktakeVarianceDecisions includes DecisionSequence int NOT NULL (>=1), unique (StocktakeVarianceCaseId, DecisionSequence), and unique OperationId. ApprovedAdjustmentQuantity is the absolute quantity; its posting direction follows the sign of VarianceQuantity and cannot exceed ABS(VarianceQuantity). The parent StocktakeVarianceCases.CurrentDecisionSequence points to the effective decision. Historical decision rows are never updated or deleted.
- StocktakeSessionEvents and StockTransferEvents use validated JSON payloads where payload is present (CHECK EventPayload IS NULL OR ISJSON(EventPayload)=1). Event rows are append-only and OperationId is unique within the parent aggregate.

### 10.2 Stock transfer line identity

StockTransferLines includes LineNumber int NOT NULL, unique (StockTransferId, LineNumber), alternate key (StockTransferId, StockTransferLineId), and alternate key (StockTransferLineId, ProductId, ProductUnitId); LineNumber > 0. Application validation ensures CentralSourceInventoryBatchId belongs to the transfer's SourceBranchId and the same ProductId/ProductUnitId. Multiple lines may reference the same Product/Unit when they represent different source batches; CentralSourceInventoryBatchId is required; the Branch batch GUID is resolved from the projection SourceRecordId only when constructing the durable Branch command. Do not rely on a unique index containing nullable batch IDs to identify transfer lines.

### 10.3 Branch-originated StockIncreaseRequests

The authoritative StockIncreaseRequests row is created in the Branch DB. Its Central synchronized copy is read-only and has a Central-generated CentralStockIncreaseRequestId Guid PK; SourceRecordId preserves the Branch StockIncreaseRequestId. It adds SourceBranchId, SourceOperationId, SourceOccurredAtUtc and SynchronizedAtUtc. Unique (SourceBranchId, SourceRecordId) prevents duplicate copies. Central StockIncreaseRequestDecisions references CentralStockIncreaseRequestId through a Central FK; the decision is returned to Branch through a durable TD-12 command. SourceBranchId is required in both copies; the Central copy also has an FK to org.Branches. There is no cross-database FK.

### 10.4 Projection write ordering

Apply projection dependencies parent-before-child. Product/ProductUnit and Branch Warehouses/WarehouseLocations must exist before InventoryBatches; the referenced Central PurchaseReceiptLines and StockTransferLines must exist before an InventoryBatch that carries those provenance FKs. InventoryBatches and WarehouseLocations must exist before InventoryMovementLines, InventoryBalances, InventoryQuarantines, and StocktakeScopeLines; InventoryBatches must exist before disposal request lines. Central Orders, OrderLines and OrderReservations must exist before StockReservations projections. ReorderPolicies require ProductUnits and any referenced Warehouse; StockIncreaseRequests require ProductUnits. Disposal request/decision parents must exist before their lines, and decisions/requests must exist before projected disposal executions/lines. The synchronization consumer retains Inbox/ProcessedOperations idempotency. Dependent projections are rejected/quarantined if parent Branch, product/unit or source version does not match. If a parent is missing or its source version is ahead, the dependent projection is deferred/retried; it is not written with a dangling GUID or silently dropped.


### 10.5 Composite-key integrity across Central inventory projections

- Online order correlation FKs used by StockReservations require these Central alternate keys: `online.Orders(OrderId, BranchId)`, `online.OrderReservations(OrderReservationId, OrderId)`, and `online.OrderLines(OrderId, OrderLineId)`. These ensure a Branch stock reservation cannot be linked to an order line or reservation from another order/Branch.
- InventoryBatches exposes optional composite FKs (SourcePurchaseReceiptLineId, ProductId, ProductUnitId) to procurement.PurchaseReceiptLines and (SourceStockTransferLineId, ProductId, ProductUnitId) to inventory.StockTransferLines. Its optional SourceStockTransferReceiptLineId remains a unique filtered source correlation; the exact destination batch/product/unit is enforced in the opposite direction by StockTransferReceiptLines → InventoryBatches, avoiding a circular FK. The filtered unique index UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine on (SourceBranchId, SourcePurchaseReceiptLineId) WHERE SourcePurchaseReceiptLineId IS NOT NULL enforces at most one projected batch for a given source receipt line within its Branch; the same source GUID may legitimately occur in another Branch. SourceStockTransferLineId is non-unique lineage. SourceStockTransferReceiptLineId uniquely identifies one installment and references the Central StockTransferReceiptLines projection by destination Branch + source record identity. SourceStocktakeVarianceDecisionAllocationId is a filtered-unique provenance FK to the Central StocktakeVarianceDecisionAllocations projection for a newly created adjustment batch. Both supplier-receipt and latest transfer-in lineage may be retained.
- Warehouses exposes alternate key `(CentralWarehouseId, SourceBranchId)`; WarehouseLocations exposes alternate keys `(CentralWarehouseLocationId, SourceBranchId)` and `(CentralWarehouseLocationId, SourceBranchId, CentralWarehouseId)`. It uses composite FK `(CentralWarehouseId, SourceBranchId)` to Warehouses and `(CentralParentLocationId, SourceBranchId, CentralWarehouseId)` to its parent location, enforcing same-Branch and same-Warehouse hierarchy.
- InventoryBatches uses composite FK `(CentralWarehouseId, SourceBranchId)` to Warehouses. InventoryBalances, InventoryMovementLines and InventoryQuarantines use composite FKs `(CentralWarehouseLocationId, SourceBranchId)` to WarehouseLocations; StocktakeScopeLines uses `(CentralWarehouseLocationId, BranchId)`. ReorderPolicies uses `(CentralWarehouseId, BranchId)` when both values are non-NULL. Because InventoryBalances and InventoryQuarantines each reference both a batch and a location, the Application Layer also validates that the location's CentralWarehouseId equals the referenced batch's CentralWarehouseId; the current child shapes do not duplicate CentralWarehouseId for a four-column SQL composite FK.
- The existing TD-32B alternate key `catalog.ProductUnits(ProductId, ProductUnitId)` is the required composite FK target wherever both IDs are stored. Apply it to InventoryBatches, InventoryMovementLines, InventoryBalances, StockReservations (both base ProductUnitId and RequestedProductUnitId), StocktakeScopeLines, StockTransferLines, StockTransferReceiptLines, ReorderPolicies and StockIncreaseRequests. Separate single-column FKs do not prevent a ProductId from being paired with another product's unit. Branch-only StockReservationAllocations additionally carries ProductId/ProductUnitId helper columns and composite FKs to its reservation and exact batch.
- InventoryBatches exposes alternate keys `(CentralInventoryBatchId, SourceBranchId)`, `(CentralInventoryBatchId, SourceBranchId, ProductId, ProductUnitId)` and `(CentralInventoryBatchId, ProductId, ProductUnitId)`. InventoryMovementLines and InventoryBalances reference the batch through the composite key that includes SourceBranchId and ProductId/ProductUnitId; Central StockTransferReceiptLines reference the destination batch through `(CentralDestinationInventoryBatchId, DestinationBranchId, ProductId, ProductUnitId); StockTransferLines reference source/destination batches through `(CentralInventoryBatchId, ProductId, ProductUnitId)` and validate the corresponding Branch against the transfer header. InventoryQuarantines reference the batch through `(CentralInventoryBatchId, SourceBranchId)`.
- InventoryMovements exposes alternate key `(CentralInventoryMovementId, SourceBranchId)`; InventoryMovementLines use that composite FK so a line cannot attach to a movement from another Branch. Each stocktake adjustment movement line also carries a unique SourceStocktakeVarianceDecisionAllocationId, required for StocktakeAdjustment and mapped to exactly one Central decision allocation; the same allocation maps to one new batch only for IncreaseNewAdjustmentBatch.
- InventoryQuarantines exposes alternate key `(CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId)`. InventoryDisposalRequestLines and InventoryDisposalLines use composite FKs `(CentralInventoryBatchId, SourceBranchId)` to InventoryBatches and `(CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId)` to InventoryQuarantines; this prevents a disposal line from pairing a quarantine from one batch/Branch with another batch.
- InventoryDisposalRequests exposes alternate key `(CentralInventoryDisposalRequestId, SourceBranchId)`; InventoryDisposals exposes alternate keys `(CentralInventoryDisposalId, SourceBranchId)`, `(CentralInventoryDisposalId, CentralInventoryDisposalRequestId)` and `(CentralInventoryDisposalId, InventoryDisposalDecisionId)`. Their child projection rows carry SourceBranchId and use composite parent FKs, in addition to the source-identity unique key.
- StockTransferLines store only CentralSourceInventoryBatchId as a local composite FK to the Central InventoryBatches projection. The command adapter resolves the source Central ID to the Branch SourceRecordId GUID. Destination batch identity is stored per receipt installment in Central StockTransferReceiptLines; its Branch source GUID is correlated through (DestinationBranchId, SourceRecordId). StocktakeScopeLines use the inventory base ProductUnitId and Product/location scope; the Branch lock is ProductId + location (or all locations), so alternative commercial units cannot bypass a stocktake lock.
- StockTransferBranchEvents resolve the Branch source InventoryMovementId to CentralInventoryMovementId by `(SourceBranchId, SourceRecordId)` and enforce composite FK `(CentralInventoryMovementId, SourceBranchId)` to InventoryMovements. The transfer-line relationship uses composite FK `(StockTransferId, StockTransferLineId)` to the StockTransferLines alternate key. BranchRole must match the source/destination Branch on the Central transfer.


## 11. Reconciliation with TD-18 and source identity clarification

This section resolves physical naming and lifecycle precedence against the established inventory execution contract in TD-18:

- Branch-originated projection primary keys are generated Central GUIDs (`CentralInventoryBatchId`, `CentralInventoryMovementId`, `CentralInventoryMovementLineId`, `CentralInventoryBalanceId`, `CentralStockReservationId`, `CentralInventoryQuarantineId`, `CentralInventoryDisposalRequestId`, `CentralInventoryDisposalRequestLineId`, `CentralInventoryDisposalId`, `CentralInventoryDisposalLineId`, `CentralStockTransferBranchEventId`, and `CentralStockIncreaseRequestId`). The original Branch GUID is retained in `SourceRecordId`; uniqueness is always `(SourceBranchId, SourceRecordId)`. No Branch source GUID is used as a Central primary key. Child foreign keys point to the Central-generated parent projection key.
- Inventory batch, movement and balance projections preserve the Branch source facts and TD-18 semantics. The Central `InventoryBalances` projection remains reporting-only; it never becomes the authority for sale/reservation/stock movement.
- Stocktake status and type codes, product/unit/location scope, count/recount structure, variance reason and decision semantics, and freeze acknowledgements retain TD-18 lifecycle meaning. In particular, a first count is stored once in `StocktakeLines`; all subsequent counts are `StocktakeRecounts`; an approved variance adjustment is executed only by a durable Branch command and Branch movement acknowledgement.
- A Branch stocktake freeze lock remains a Branch-local enforcement record. Central `StocktakeFreezeAcknowledgements` records the Branch's durable result; a restart or timeout never releases the lock.
- Stock transfer requests originate from Branch employee evidence; Central remains approval/orchestration authority. Dispatch and receipt are executed by Branch commands and Branch-local movements; Central does not directly post Branch inventory.

Where TD-32L provides additional physical metadata (source identity, synchronization timestamps, concurrency, idempotency and Central projection keys), it supplements TD-18. Where a field or lifecycle is not explicitly changed here, TD-18 remains authoritative. These mappings remain design-only and do not authorize DDL or migrations.



## 12. TD-32M reconciliation — 2026-11-29

The owner-approved TD-32M supplement supersedes the provisional one-destination-batch-per-transfer-line model and the associated single ReceiptApplied uniqueness rule. Central stores a synchronized receipt-line projection for each accepted Branch installment; each maps to one destination batch and one movement. StockTransferLines received quantity and difference are derived from the receipt-line set.

TD-32M also adds Central StocktakeScopeLineBatchSnapshots and StocktakeVarianceDecisionAllocations, defines inventory-base-unit scope, explicit batch cost allocations, partial-approval remainder handling, Branch batch lifecycle semantics, and the full movement matrix including QuarantineRelease=12. These details are binding for physical mapping. Central InventoryBalances remain read-only reporting projections.

The TD-24 partial-receipt gate is closed by TD-32M. Other schema gates remain subject to the implementation register. This remains design-only and does not authorize DDL, EF Core entities or migrations.


## 13. TD-32M physical mapping reconciliation

Apply the exact Central and Branch table additions and supersessions defined in TD-32M. In particular:
- InventoryBatches has non-unique SourceStockTransferLineId lineage and unique SourceStockTransferReceiptLineId installment identity. The Central batch projection retains the source receipt-line identity and links it to the corresponding Central receipt-line projection.
- StockTransferLines no longer store one authoritative destination batch or received quantity. Central StockTransferReceiptLines stores one row per accepted Branch installment; StockTransferBranchEvents.ReceiptApplied references that receipt row.
- StockReservations and their Central projection store ProductUnitId as inventory base unit, plus RequestedProductUnitId, RequestedQuantity, conversion factor and conversion effective time. The Central order-line FK uses RequestedProductUnitId.
- StocktakeScopeLines use the inventory base unit; StocktakeLines/Recounts retain entered-unit and conversion evidence. StocktakeScopeLineBatchSnapshots stores the exact Branch batch/location quantities and costs.
- StocktakeVarianceDecisionAllocations identify each affected batch/location and the approved cost basis. Partial approvals keep the remaining variance open.
- Batch lifecycle and movement semantics, including QuarantineRelease=12 and full Reversal, follow TD-32M.


## 14. Owner-approved conversion precision alignment — 2026-12-01

All `BaseUnitConversionFactorSnapshot` fields in this Central projection mapping use `decimal(18,6)`, aligned with TD-16, TD-20 and the canonical TD-26 conversion-factor standard. Quantity remains `decimal(18,3)`. This replaces the provisional `decimal(18,9)` snapshot precision; no higher-precision exception is permitted.

## 17. Central inventory projection code constraints

Central read-only projections must enforce the same numeric allowlists as their Branch source contracts. Use the following named constraints in the Central database (names are database-local and may match the Branch source constraints):

- `inventory.WarehouseLocations.LocationType`: `CK_WarehouseLocations_LocationType_Code`, `LocationType IN (1,2,3,4)`.
- `inventory.InventoryBatches.BatchStatus`: `CK_InventoryBatches_BatchStatus_Code`, `BatchStatus IN (1,2,3,4,5)`.
- `inventory.InventoryMovements.MovementType`: `CK_InventoryMovements_MovementType_Code`, `MovementType IN (1,2,3,4,5,6,7,8,9,10,11,12)`.
- Central `inventory.StockReservations.ReservationStatus`: `CK_StockReservations_ReservationStatus_Code`, `ReservationStatus IN (1,2,3,4,5,6)`.
- Nullable Central `inventory.StockReservations.ReleaseReason`: `CK_StockReservations_ReleaseReason_Code`, `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)`.

Projection ingestion must reject unknown source codes before advancing the source version. A valid source version is applied atomically with all required children; invalid code data must not partially advance a projection.


## 18. Central stocktake, transfer, quarantine and replenishment code constraints

The following named CHECK constraints complete the numeric code allowlists for the Central inventory governance tables and their Branch-originated projections. Apply each constraint in every database that persists the specified copy.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Central | `inventory.Stocktakes.StocktakeType` | StocktakeType | `CK_Stocktakes_StocktakeType_Code` | `StocktakeType IN (1,2,3)` |
| Central | `inventory.Stocktakes.StocktakeStatus` | StocktakeStatus | `CK_Stocktakes_StocktakeStatus_Code` | `StocktakeStatus IN (1,2,3,4,5,6,7,8)` |
| Central | `inventory.StocktakeFreezeAcknowledgements.AcknowledgementStatus` | StocktakeFreezeAcknowledgementStatus | `CK_StocktakeFreezeAcknowledgements_AcknowledgementStatus_Code` | `AcknowledgementStatus IN (1,2,3,4)` |
| Central | `inventory.StocktakeAssignments.AssignmentStatus` | StocktakeAssignmentStatus | `CK_StocktakeAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3)` |
| Central | `inventory.StocktakeVarianceCases.VarianceReasonCode` (nullable) | VarianceReasonCode | `CK_StocktakeVarianceCases_VarianceReasonCode_Code` | `VarianceReasonCode IS NULL OR VarianceReasonCode IN (1,2,3,4,5,6,7)` |
| Central | `inventory.StocktakeVarianceCases.CaseStatus` | VarianceCaseStatus | `CK_StocktakeVarianceCases_CaseStatus_Code` | `CaseStatus IN (1,2,3,4)` |
| Central | `inventory.StocktakeVarianceDecisions.Decision` | VarianceDecision | `CK_StocktakeVarianceDecisions_Decision_Code` | `Decision IN (1,2)` |
| Central | `inventory.StocktakeSessionEvents.EventType` | StocktakeSessionEventType | `CK_StocktakeSessionEvents_EventType_Code` | `EventType IN (1,2,3,4,5)` |
| Central | `inventory.StockTransfers.TransferStatus` | TransferStatus | `CK_StockTransfers_TransferStatus_Code` | `TransferStatus IN (1,2,3,4,5,6,7,8)` |
| Central | `inventory.StockTransferEvents.EventType` | StockTransferEventType | `CK_StockTransferEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6,7,8,9)` |
| Central synchronized Branch facts | `inventory.StockTransferBranchEvents.BranchRole` | StockTransferBranchRole | `CK_StockTransferBranchEvents_BranchRole_Code` | `BranchRole IN (1,2)` |
| Central synchronized Branch facts | `inventory.StockTransferBranchEvents.EventType` | StockTransferBranchEventType | `CK_StockTransferBranchEvents_EventType_Code` | `EventType IN (1,2,3)` |
| Branch and Central projection | `inventory.InventoryQuarantines.QuarantineReason` | QuarantineReason | `CK_InventoryQuarantines_QuarantineReason_Code` | `QuarantineReason IN (1,2,3,4)` |
| Branch and Central projection | `inventory.InventoryQuarantines.QuarantineStatus` | QuarantineStatus | `CK_InventoryQuarantines_QuarantineStatus_Code` | `QuarantineStatus IN (1,2,3,4)` |
| Branch origin and Central copy | `inventory.InventoryDisposalRequests.RequestStatus` | InventoryDisposalRequestStatus | `CK_InventoryDisposalRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4)` |
| Central | `inventory.InventoryDisposalDecisions.Decision` | InventoryDisposalDecision | `CK_InventoryDisposalDecisions_Decision_Code` | `Decision IN (1,2)` |
| Central and Branch policy projection | `inventory.ExpiryAlertPolicies.AlertImportance` | AlertImportance | `CK_ExpiryAlertPolicies_AlertImportance_Code` | `AlertImportance IN (1,2,3,4,5)` |
| Branch origin and Central copy | `inventory.StockIncreaseRequests.RequestStatus` | StockIncreaseRequestStatus | `CK_StockIncreaseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6)` |
| Central | `inventory.StockIncreaseRequestDecisions.Decision` | StockIncreaseRequestDecision | `CK_StockIncreaseRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |

### 18.1 Sequence fields are not enum catalogues

`StocktakeLines.CountSequence` is fixed to 1 and `StocktakeRecounts.RecountSequence` starts at 2; they are sequence/count fields, not enum code families. Keep their numeric sequence checks separate from the code allowlists above.

### 18.2 Semantic safeguards

1. StocktakeStatus and StocktakeFreezeAcknowledgementStatus are separate lifecycles. A freeze acknowledgement is not the stocktake session status.
2. VarianceReasonCode, VarianceCaseStatus and VarianceDecision are separate code families.
3. StockTransferStatus, StockTransferEventType, StockTransferBranchRole and StockTransferBranchEventType are separate code families. BranchRole describes which endpoint emitted the Branch fact; it is not a transfer status.
4. QuarantineReason and QuarantineStatus are separate. Quarantine does not mean physical disposal or stock-ledger removal.
5. InventoryDisposalRequestStatus and InventoryDisposalDecision are separate; a Central decision does not mean Branch physical disposal has been executed.
6. AlertImportance reuses the approved shared TD-18/TD-23 family and must not be mapped to SecuritySeverity.
7. StockIncreaseRequestStatus and StockIncreaseRequestDecision are separate. A decision does not itself create stock, a purchase order or a receipt.



## 19. Central Inventory FK delete-behavior audit — 2026-12-03

This matrix enumerates the Central-local relationships explicitly specified by TD-32L and TD-32M. Every enumerated FK uses SQL Server `ON DELETE NO ACTION`; future EF Core configurations must explicitly set `DeleteBehavior.NoAction`. No enumerated FK uses cascade, set-null or set-default. Central projection rows are retained as historical evidence and never FK to Branch source databases.

| Central dependent table / FK group | Central referenced table / key | Delete behavior |
|---|---|---|
| `inventory.InventoryBatches`: SourceBranchId; ProductId; ProductUnitId; CentralWarehouseId; SourcePurchaseReceiptLineId + ProductId + ProductUnitId; SourceStockTransferLineId + ProductId + ProductUnitId; SourceStockTransferReceiptLineId | `org.Branches`; `catalog.Products`; `catalog.ProductUnits`; `inventory.Warehouses(CentralWarehouseId, SourceBranchId)`; `procurement.PurchaseReceiptLines(PurchaseReceiptLineId, ProductId, ProductUnitId)`; `inventory.StockTransferLines(StockTransferLineId, ProductId, ProductUnitId)`; Central StockTransferReceiptLines projection | NO ACTION |
| `inventory.InventoryMovements`: ActorEmployeeId; ReversesInventoryMovementId | `org.Employees`; same-table original InventoryMovements row | NO ACTION |
| `inventory.InventoryMovementLines`: (CentralInventoryMovementId, SourceBranchId); ProductId; (ProductId, ProductUnitId); (CentralInventoryBatchId, SourceBranchId, ProductId, ProductUnitId); optional source/destination location + SourceBranchId | Central InventoryMovements; `catalog.Products`; `catalog.ProductUnits`; Central InventoryBatches; Central WarehouseLocations | NO ACTION |
| `inventory.InventoryBalances`: SourceBranchId; ProductId; ProductUnitId; CentralWarehouseLocationId + SourceBranchId; CentralInventoryBatchId + SourceBranchId + ProductId + ProductUnitId | `org.Branches`; `catalog.Products`; `catalog.ProductUnits`; Central WarehouseLocations; Central InventoryBatches | NO ACTION |
| `inventory.StockReservations`: SourceBranchId; ProductId; ProductUnitId; (OnlineOrderId, SourceBranchId); (OnlineOrderReservationId, OnlineOrderId); (OnlineOrderId, OnlineOrderLineId, ProductId, RequestedProductUnitId); (ProductId, ProductUnitId) | `org.Branches`; `catalog.Products`; `catalog.ProductUnits`; Central `online.Orders`; `online.OrderReservations`; `online.OrderLines`; ProductUnits alternate key | NO ACTION |
| `inventory.InventoryQuarantines`: SourceBranchId; batch + SourceBranchId; location + SourceBranchId; RecordedByEmployeeId | `org.Branches`; Central InventoryBatches; Central WarehouseLocations; `org.Employees` | NO ACTION |
| `inventory.InventoryDisposalRequests`: SourceBranchId; RequestedByEmployeeId | `org.Branches`; `org.Employees` | NO ACTION |
| `inventory.InventoryDisposalRequestLines`: (CentralInventoryDisposalRequestId, SourceBranchId); (CentralInventoryQuarantineId, SourceBranchId, CentralInventoryBatchId) | Central InventoryDisposalRequests; Central InventoryQuarantines | NO ACTION |
| `inventory.InventoryDisposalDecisions`: CentralInventoryDisposalRequestId; DecidedByUserId | Central InventoryDisposalRequests; `auth.Users` | NO ACTION |
| `inventory.InventoryDisposalDecisionLines`: (InventoryDisposalDecisionId, CentralInventoryDisposalRequestId); (CentralInventoryDisposalRequestId, CentralInventoryDisposalRequestLineId) | Central InventoryDisposalDecisions; Central InventoryDisposalRequestLines | NO ACTION |
| `inventory.InventoryDisposals`: (CentralInventoryDisposalRequestId, SourceBranchId); (InventoryDisposalDecisionId, CentralInventoryDisposalRequestId); ExecutedByEmployeeId; SourceBranchId | Central InventoryDisposalRequests; Central InventoryDisposalDecisions; `org.Employees`; `org.Branches` | NO ACTION |
| `inventory.InventoryDisposalLines`: disposal + SourceBranchId; disposal + request; disposal + decision; request + request-line; decision + request-line; batch + SourceBranchId; quarantine + SourceBranchId + batch | Central InventoryDisposals; Central InventoryDisposalRequestLines; Central InventoryDisposalDecisionLines; Central InventoryBatches; Central InventoryQuarantines | NO ACTION |
| `inventory.Warehouses`: SourceBranchId | `org.Branches` | NO ACTION |
| `inventory.WarehouseLocations`: SourceBranchId; (CentralWarehouseId, SourceBranchId); optional self-parent (CentralParentLocationId, SourceBranchId, CentralWarehouseId) | `org.Branches`; Central Warehouses; same-table parent WarehouseLocations | NO ACTION |
| `inventory.Stocktakes`: BranchId; CreatedByUserId | `org.Branches`; `auth.Users` | NO ACTION |
| `inventory.StocktakeScopeLines`: (StocktakeId, BranchId); ProductId; (ProductId, ProductUnitId); optional CentralWarehouseLocationId + BranchId | Central Stocktakes; `catalog.Products`; `catalog.ProductUnits`; Central WarehouseLocations | NO ACTION |
| `inventory.StocktakeFreezeAcknowledgements`: (StocktakeId, BranchId) | Central Stocktakes alternate key | NO ACTION |
| `inventory.StocktakeAssignments`: StocktakeId; AssignedEmployeeId; optional (StocktakeId, StocktakeScopeLineId); AssignedByUserId | Central Stocktakes; `org.Employees`; Central StocktakeScopeLines; `auth.Users` | NO ACTION |
| `inventory.StocktakeLines`: StocktakeId; (StocktakeId, StocktakeScopeLineId); (StocktakeId, StocktakeAssignmentId); CountedByEmployeeId | Central Stocktakes; Central StocktakeScopeLines; Central StocktakeAssignments; `org.Employees` | NO ACTION |
| `inventory.StocktakeRecounts`: StocktakeId; (StocktakeId, StocktakeLineId); (StocktakeId, StocktakeAssignmentId); RecountedByEmployeeId | Central Stocktakes; Central StocktakeLines; Central StocktakeAssignments; `org.Employees` | NO ACTION |
| `inventory.StocktakeScopeLineBatchSnapshots`: StocktakeId; StocktakeScopeLineId; BranchId; CentralInventoryBatchId; CentralWarehouseLocationId | Central Stocktakes; Central StocktakeScopeLines; `org.Branches`; Central InventoryBatches; Central WarehouseLocations | NO ACTION |
| `inventory.StocktakeVarianceCases`: (StocktakeId, StocktakeScopeLineId); optional (StocktakeVarianceCaseId, CurrentDecisionSequence) | Central StocktakeScopeLines; same-case StocktakeVarianceDecisions | NO ACTION |
| `inventory.StocktakeVarianceDecisions`: StocktakeVarianceCaseId; DecidedByUserId | Central StocktakeVarianceCases; `auth.Users` | NO ACTION |
| `inventory.StocktakeVarianceDecisionAllocations`: (StocktakeVarianceDecisionId, StocktakeVarianceCaseId); (StocktakeVarianceCaseId, StocktakeScopeLineId); optional snapshot composite FK; batch/location targets where present | Central StocktakeVarianceDecisions; Central StocktakeVarianceCases; Central StocktakeScopeLineBatchSnapshots; Central InventoryBatches/WarehouseLocations | NO ACTION |
| `inventory.StocktakeSessionEvents`: StocktakeId; ActorUserId | Central Stocktakes; `auth.Users` | NO ACTION |
| `inventory.StockTransfers`: SourceBranchId; DestinationBranchId; RequestedByEmployeeId; optional ApprovedByUserId, RejectedByUserId, DispatchedByUserId, ReceivedByUserId | `org.Branches`; `org.Employees`; `auth.Users` | NO ACTION |
| `inventory.StockTransferLines`: StockTransferId; ProductId; (ProductId, ProductUnitId); CentralSourceInventoryBatchId + ProductId + ProductUnitId | Central StockTransfers; `catalog.Products`; `catalog.ProductUnits`; Central InventoryBatches | NO ACTION |
| `inventory.StockTransferEvents`: StockTransferId; ActorUserId | Central StockTransfers; `auth.Users` | NO ACTION |
| `inventory.StockTransferBranchEvents`: StockTransferId; StockTransferLineId; SourceBranchId; optional CentralStockTransferReceiptLineId; (CentralInventoryMovementId, SourceBranchId); (StockTransferId, StockTransferLineId) | Central StockTransfers; Central StockTransferLines; `org.Branches`; Central StockTransferReceiptLines; Central InventoryMovements; StockTransferLines alternate key | NO ACTION |
| `inventory.ReorderPolicies`: optional BranchId; ProductId; (ProductId, ProductUnitId); optional (CentralWarehouseId, BranchId); CreatedByUserId; optional UpdatedByUserId | `org.Branches`; `catalog.Products`; `catalog.ProductUnits`; Central Warehouses; `auth.Users` | NO ACTION |
| `inventory.ExpiryAlertPolicies`: optional BranchId, ProductCategoryId, ProductId; CreatedByUserId; optional UpdatedByUserId | `org.Branches`; `catalog.ProductCategories`; `catalog.Products`; `auth.Users` | NO ACTION |
| `inventory.StockIncreaseRequests`: SourceBranchId; ProductId; (ProductId, ProductUnitId); RequestedByEmployeeId | `org.Branches`; `catalog.Products`; `catalog.ProductUnits`; `org.Employees` | NO ACTION |
| `inventory.StockIncreaseRequestDecisions`: CentralStockIncreaseRequestId; DecidedByUserId | Central StockIncreaseRequests; `auth.Users` | NO ACTION |

Central Branch-origin projection IDs and Branch source GUIDs remain distinct. All SourceRecordId, Branch-origin movement/reservation/quarantine/disposal identifiers, and transfer receipt identities are synchronization correlations; they are not cross-database FKs. The table above lists local Central targets only. For optional relationships, null remains permitted when the business scenario does not populate the reference.

### 19.1 Inventory retention and implementation boundary

Inventory batches, stock movements/lines, balances, reservation/quarantine/disposal projections, stocktake snapshots/counts/decisions/allocations, transfer events/receipt installments and replenishment decisions are retained. Corrections use compensating movements, append-only decisions or a new synchronized version; they do not physically delete posted stock history. NO ACTION is a relational safeguard and does not replace transaction-level quantity caps, same-Branch composite-key validation, concurrency controls or source-version ordering.

This closes only the documentation-level delete-action mapping for the enumerated Central inventory relationships. It does not prove generated SQL, deployed constraints, EF Core mappings, synchronization projection parity or SQL Server integration behavior. Final Central/Branch package reconciliation and explicit owner sign-off remain open. No EF Core mapping, DbContext, DDL or migration is authorized by this section.


## 20. Supplier-return projection provenance and quantity-reservation alignment

The Central inventory.InventoryBatches projection exposes alternate key (SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId). Central procurement.SupplierReturnLines uses the composite FK (SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) to this key. This proves that the synchronized return line points to the exact projected batch and its original receipt line, without a cross-database FK. The Branch source independently enforces (InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) against its Branch InventoryBatches alternate key.

The projection remains read-only; Central never updates Branch balances or posts stock movements. Supplier-return quantity reservation is a Branch transaction contract and is not independently recomputed from stale Central projections. The Central one-to-zero-or-one receipt-provenance cardinality is enforced by `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine`, documented in §§3.1/10.5 and reconciled in TD-24 §14.32.


## 21. Central inventory projection row-local quantity CHECK contracts

The Central synchronized copies enforce the same row-local invariants as Branch for each replicated table. Central does not mutate Branch stock; these checks protect the local reporting/projection copy from malformed synchronization data. Aggregate quantity caps and lifecycle transitions remain transaction/workflow rules.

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
| `InventoryQuarantines` | `CK_InventoryQuarantines_Quantity_Positive` | `Quantity > 0` |
| `InventoryDisposalRequestLines` | `CK_InventoryDisposalRequestLines_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
| `InventoryDisposalLines` | `CK_InventoryDisposalLines_DisposedQuantity_Positive` | `DisposedQuantity > 0` |
| `StockIncreaseRequests` | `CK_StockIncreaseRequests_RequestedQuantity_Positive` | `RequestedQuantity > 0` |
