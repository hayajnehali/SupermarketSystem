# TD-32L — Central Inventory Governance and Branch Stock Projection Physical Schema

**Version:** 0.1  
**Status:** Owner-approved design clarification — physical mapping; final TD-32 package gate still applies.  
**Date:** 2026-11-29  
**Depends on:** TD-13, TD-14, TD-18, TD-24, TD-26, TD-30, TD-31 and TD-32.

## 1. Scope and authority

This supplement completes the Central-side physical mapping for inventory governance and Central read-only projections of Branch stock facts. It does not replace TD-18's detailed business rules for Branch inventory execution.

Central is authoritative for stocktake sessions, stock-transfer approval/orchestration, replenishment policies and stock-increase decisions. Each Branch remains authoritative for physical stock, batches, movement posting, reservation acceptance, quarantine/disposal execution and physical transfer receipt/dispatch facts.

Central projections are immutable synchronized facts or rebuildable read models. They are never a second editable Branch stock authority. No cross-database SQL foreign keys are permitted.

## 2. Shared projection identity and synchronization contract

Every Branch-originated Central projection header stores:
- SourceBranchId uniqueidentifier NOT NULL, FK to Central org.Branches.
- SourceRecordId uniqueidentifier NOT NULL, immutable source row GUID from Branch.
- SourceOperationId uniqueidentifier NOT NULL where the source event has an operation boundary.
- SourceOccurredAtUtc datetime2(3) NOT NULL.
- SynchronizedAtUtc datetime2(3) NOT NULL.
- SourceVersion binary(8) NULL only when the source contract exports a rowversion token; it is opaque and is not a Central rowversion.
- Unique (SourceBranchId, SourceRecordId); repeated delivery resolves to the existing projection.
- Central child rows have local FKs to their Central projection parent and preserve their source child GUID. Use a unique (SourceBranchId, SourceRecordId) per projected child.

A payload conflict for the same source identity is quarantined for reconciliation; it must not overwrite the existing projection silently. Cross-database correlation fields are GUIDs only.

## 3. Branch-originated inventory projections in Central\n\n**Compact column-list type legend:** Guid = uniqueidentifier; nullable Guid = uniqueidentifier NULL; datetime2(3) and decimal(18,3) are SQL Server types exactly as written; all other types are SQL Server types exactly as named. PK/FK references are Central-local unless explicitly identified as GUID correlations.

The following tables exist in both databases under the same logical names where required, but authority differs by table. Central copies are read-only and synchronized from Branch.

### 3.1 inventory.InventoryBatches — Branch authority; Central projection

Central preserves InventoryBatchId as the source GUID and adds the shared projection identity columns from section 2.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryBatchId | uniqueidentifier | No | PK; source GUID preserved |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| SourceRecordId | uniqueidentifier | No | Equals source InventoryBatchId |
| ProductId | uniqueidentifier | No | Central Product GUID correlation |
| ProductUnitId | uniqueidentifier | No | Central ProductUnit GUID correlation |
| PurchaseReceiptId | uniqueidentifier | Yes | Branch receipt GUID correlation |
| PurchaseReceiptLineId | uniqueidentifier | Yes | Branch receipt line GUID correlation |
| BatchNumber | nvarchar(100) | No | Branch batch reference |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| ExpiryDate | date | Yes | Product/batch expiry |
| OriginalQuantity | decimal(18,3) | No | Positive received quantity |
| UnitCost | decimal(18,3) | No | Actual batch cost snapshot |
| CurrencyCode | char(3) | No | JOD in first release |
| BatchStatus | tinyint | No | Stable source status code under TD-18 |
| SourceOccurredAtUtc | datetime2(3) | No | UTC |
| SynchronizedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Central projection concurrency token |

Indexes: unique (SourceBranchId, SourceRecordId); index (SourceBranchId, ProductId, ProductUnitId, ExpiryDate). Central does not edit batch quantities or costs.

### 3.2 inventory.InventoryMovements and inventory.InventoryMovementLines

Central stores immutable Branch movement history for reporting, cost lineage and reconciliation.

**InventoryMovements:** InventoryMovementId Guid PK/source GUID; SourceBranchId; SourceRecordId; MovementNumber nvarchar(50); MovementType tinyint; SourceTransactionType nvarchar(80); SourceTransactionId Guid; OperationId Guid; OccurredAtUtc datetime2(3); RecordedAtUtc datetime2(3); ActorEmployeeId Guid; nullable DeviceId Guid; nullable ReasonCode nvarchar(50); nullable ReasonDescription nvarchar(500); CorrelationId Guid; SourceOccurredAtUtc and SynchronizedAtUtc datetime2(3); RowVersion.

**InventoryMovementLines:** InventoryMovementLineId Guid PK/source GUID; InventoryMovementId Guid local Central FK; SourceBranchId; SourceRecordId; ProductId Guid; ProductUnitId Guid; InventoryBatchId Guid local FK to Central InventoryBatches where projected; nullable SourceLocationId and DestinationLocationId Guid correlations; Quantity decimal(18,3); UnitCostSnapshot decimal(18,3); LineValue decimal(18,3); RowVersion.

Constraints:
- Unique (SourceBranchId, SourceRecordId) on movement headers and lines.
- Unique (SourceBranchId, OperationId, SourceTransactionType) for each movement posting purpose; this allows one operation to produce distinct explicitly typed stock effects without duplicate replay.
- Movement header → lines is 1:N using a local FK.
- Positive line quantity; non-negative cost/value; source/destination requirements follow MovementType in TD-18.
- Central projections are append-only. Corrections arrive as new compensating movement records, never UPDATE/DELETE of posted movement facts.
- Central does not create a second InventoryMovement for its own stocktake decision; Branch posts the physical adjustment and synchronizes the resulting source movement.

### 3.3 inventory.InventoryBalances — Branch authoritative projection; Central reporting projection

Central projection grain is one Branch + Product + ProductUnit + WarehouseLocation + InventoryBatch.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| InventoryBalanceId | uniqueidentifier | No | PK; source GUID preserved |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| SourceRecordId | uniqueidentifier | No | Source balance GUID |
| ProductId | uniqueidentifier | No | Central Product GUID correlation |
| ProductUnitId | uniqueidentifier | No | Central ProductUnit GUID correlation |
| WarehouseLocationId | uniqueidentifier | No | Branch location GUID correlation; no Central FK unless a location projection exists |
| InventoryBatchId | uniqueidentifier | No | Local Central FK to projected batch |
| OnHandQuantity | decimal(18,3) | No | >= 0 |
| ReservedQuantity | decimal(18,3) | No | >= 0 |
| QuarantinedQuantity | decimal(18,3) | No | >= 0 |
| OtherUnavailableQuantity | decimal(18,3) | No | >= 0 |
| SourceUpdatedAtUtc | datetime2(3) | No | Branch source update time |
| SynchronizedAtUtc | datetime2(3) | No | Central receipt time |
| RowVersion | rowversion | No | Central projection concurrency |

Unique (SourceBranchId, SourceRecordId) and unique (SourceBranchId, ProductId, ProductUnitId, WarehouseLocationId, InventoryBatchId). Reserved + Quarantined + OtherUnavailable cannot exceed OnHandQuantity. Available quantity is derived, never stored as a second mutable total. This table is reporting-only; it cannot reserve, issue or adjust stock.

### 3.4 Other synchronized Branch facts

Central may retain read-only copies of inventory.StockReservations, StockReservationAllocations, InventoryQuarantines, InventoryDisposals and InventoryDisposalLines for reporting and coordination. Source GUIDs and SourceBranchId are preserved; each source identity is unique; child rows use local Central FKs. Reservation acceptance/release, quarantine state changes and disposal posting remain Branch-authoritative and follow TD-18/TD-31. Central commands are durable and acknowledged under TD-12; they are not direct writes to these projection tables.

## 4. Central stocktake governance

### 4.1 inventory.Stocktakes

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StocktakeId | uniqueidentifier | No | PK; Guid v4 |
| StocktakeNumber | nvarchar(50) | No | Unique Central reference |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| StocktakeType | tinyint | No | Full=1 / Partial=2 / Cycle=3 |
| StocktakeStatus | tinyint | No | Draft=1 / Approved=2 / FreezePending=3 / Counting=4 / Recount=5 / Review=6 / Closed=7 / Cancelled=8 |
| PlannedAtUtc | datetime2(3) | No | UTC |
| FreezeRequestedAtUtc | datetime2(3) | Yes | UTC |
| StartedAtUtc | datetime2(3) | Yes | UTC after durable Branch freeze acknowledgement |
| ClosedAtUtc | datetime2(3) | Yes | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor FK → auth.Users |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| Reason | nvarchar(500) | No | Business reason |
| RowVersion | rowversion | No | Concurrency token |

Indexes: unique StocktakeNumber; index (BranchId, StocktakeStatus, PlannedAtUtc). Only one active stocktake with an overlapping scope may run for the same Branch; overlap is checked transactionally against scope lines and active sessions.

### 4.2 inventory.StocktakeScopeLines

Columns: StocktakeScopeLineId Guid PK; StocktakeId Guid FK; ProductId Guid; ProductUnitId Guid; nullable WarehouseLocationId Guid; nullable InventoryBatchId Guid; ScopeSequence int; CreatedAtUtc datetime2(3); RowVersion.

- Scope is explicit and immutable after freeze acknowledgement.
- Unique (StocktakeId, ScopeSequence) and unique scope tuple within StocktakeId.
- NULL location/batch means all eligible locations/batches for that product/unit in the Branch, according to approved scope rules.
- Expected quantity is never exposed to the counter.

### 4.3 inventory.StocktakeFreezeAcknowledgements

Columns: StocktakeFreezeAcknowledgementId Guid PK; StocktakeId Guid FK; BranchId Guid FK; OperationId Guid; ScopeHash binary(32); AcknowledgementStatus tinyint (Pending=1 / Applied=2 / Rejected=3 / Released=4); RequestedAtUtc datetime2(3); nullable AcknowledgedAtUtc; nullable ReleasedAtUtc; nullable RejectionCode nvarchar(80); RowVersion.

Unique (StocktakeId, BranchId) and unique OperationId. Stocktake may enter Counting only after Applied acknowledgement for the exact scope hash. Release is a separate durable Central command and Branch acknowledgement. Restart or elapsed local time never releases a stocktake lock.

### 4.4 inventory.StocktakeAssignments

Columns: StocktakeAssignmentId Guid PK; StocktakeId Guid FK; EmployeeId Guid FK → org.Employees; nullable StocktakeScopeLineId Guid FK; AssignmentRole tinyint; AssignedByUserId Guid FK → auth.Users; AssignedAtUtc datetime2(3); nullable CompletedAtUtc; AssignmentStatus tinyint; RowVersion.

A unique active assignment per Stocktake/Employee/scope is enforced with a filtered unique index. Only assigned authorized employees can submit counts/recounts.

### 4.5 inventory.StocktakeLines and inventory.StocktakeRecounts

StocktakeLines: StocktakeLineId Guid PK; StocktakeId Guid FK; StocktakeScopeLineId Guid FK; CountSequence int; CountedQuantity decimal(18,3); CountedByEmployeeId Guid FK → org.Employees; CountedAtUtc datetime2(3); nullable DeviceId Guid; OperationId Guid; RowVersion.

StocktakeRecounts: StocktakeRecountId Guid PK; StocktakeLineId Guid FK; RecountSequence int; RecountedQuantity decimal(18,3); RecountedByEmployeeId Guid FK; RecountedAtUtc datetime2(3); Reason nvarchar(500); OperationId Guid; RowVersion.

Unique (StocktakeId, StocktakeScopeLineId, CountSequence), unique (StocktakeLineId, RecountSequence), and unique OperationId within the relevant table. Quantities are >= 0. Count submissions are immutable; corrections create a recount row.

### 4.6 inventory.StocktakeVarianceCases, StocktakeVarianceDecisions and StocktakeSessionEvents

- VarianceCases: VarianceCaseId Guid PK; StocktakeId Guid FK; StocktakeScopeLineId Guid FK; ExpectedQuantity decimal(18,3); FinalCountedQuantity decimal(18,3); VarianceQuantity decimal(18,3); VarianceValue decimal(18,3); VarianceStatus tinyint; CreatedAtUtc datetime2(3); RowVersion. Unique (StocktakeId, StocktakeScopeLineId).
- VarianceDecisions: VarianceDecisionId Guid PK; VarianceCaseId Guid FK; Decision tinyint (Accept=1 / Recount=2 / Reject=3); DecidedByUserId Guid FK → auth.Users; DecidedAtUtc datetime2(3); Reason nvarchar(1000); OperationId Guid; RowVersion. Decisions are append-only; one effective final decision per variance case is enforced transactionally.
- SessionEvents: StocktakeSessionEventId Guid PK; StocktakeId Guid FK; EventType tinyint; nullable ActorUserId Guid; OccurredAtUtc datetime2(3); OperationId Guid; nullable EventPayload nvarchar(2000); unique OperationId. Payload is validated and contains no secrets.

Central decision acceptance does not itself post inventory. It sends a durable adjustment command to Branch; Branch posts the stocktake adjustment movement and acknowledges it. Stocktake closes only after all required adjustments and freeze-release acknowledgements are durably confirmed.

## 5. Central stock transfer authority

### 5.1 inventory.StockTransfers

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| StockTransferId | uniqueidentifier | No | PK; Guid v4 |
| TransferNumber | nvarchar(50) | No | Unique Central reference |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| DestinationBranchId | uniqueidentifier | No | FK → org.Branches; different from source |
| TransferStatus | tinyint | No | Draft=1 / PendingApproval=2 / Approved=3 / DispatchPending=4 / InTransit=5 / PartiallyReceived=6 / Received=7 / Rejected=8 / Cancelled=9 / Exception=10 |
| RequestedByUserId | uniqueidentifier | No | Central actor |
| RequestedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ExpectedDispatchAtUtc | datetime2(3) | Yes | UTC |
| DispatchedAtUtc | datetime2(3) | Yes | UTC Branch event |
| ReceivedAtUtc | datetime2(3) | Yes | UTC Branch event |
| Reason | nvarchar(1000) | No | Business reason |
| RowVersion | rowversion | No | Concurrency token |

Unique TransferNumber; CHECK SourceBranchId <> DestinationBranchId; index (SourceBranchId, TransferStatus) and (DestinationBranchId, TransferStatus).

### 5.2 inventory.StockTransferLines

Columns: StockTransferLineId Guid PK; StockTransferId Guid FK; LineNumber int NOT NULL (>0); ProductId Guid; ProductUnitId Guid; RequestedQuantity decimal(18,3); ApprovedQuantity decimal(18,3); DispatchedQuantity decimal(18,3); ReceivedQuantity decimal(18,3); nullable SourceInventoryBatchId Guid; nullable DestinationInventoryBatchId Guid; LineStatus tinyint; RowVersion.

- RequestedQuantity > 0; ApprovedQuantity/DispatchedQuantity/ReceivedQuantity >= 0.
- DispatchedQuantity <= ApprovedQuantity; ReceivedQuantity <= DispatchedQuantity unless a separately approved over/short receipt exception is recorded.
- Batch IDs are Branch correlation GUIDs; no cross-database FK.

### 5.3 inventory.StockTransferEvents and StockTransferBranchEvents

Central StockTransferEvents: StockTransferEventId Guid PK; StockTransferId Guid FK; EventType tinyint; nullable ActorUserId Guid; OccurredAtUtc datetime2(3); OperationId Guid; nullable EventPayload nvarchar(2000); RowVersion. Unique OperationId within the transfer event authority.

StockTransferBranchEvents is a Central synchronized projection of source/destination Branch dispatch/receipt facts: StockTransferBranchEventId Guid PK/source GUID; StockTransferId Guid local FK; SourceBranchId Guid FK; SourceRecordId Guid; BranchRole tinyint (Source=1 / Destination=2); EventType tinyint; OccurredAtUtc datetime2(3); OperationId Guid; SynchronizedAtUtc datetime2(3); unique (SourceBranchId, SourceRecordId) and unique (SourceBranchId, OperationId).

Central approval/commands never mutate Branch inventory directly. Source Branch dispatch and destination Branch receipt each post their own immutable inventory movements in local transactions. In-transit stock is not counted as available at either Branch. Partial receipt/shortage/damage is represented as explicit Branch event evidence and a Central exception decision.

## 6. Central replenishment and expiry policies

### 6.1 inventory.ReorderPolicies

Columns: ReorderPolicyId Guid PK; nullable BranchId Guid FK → org.Branches (NULL means company default); ProductId Guid FK → catalog.Products; ProductUnitId Guid FK → catalog.ProductUnits; nullable WarehouseId Guid correlation/reference; MinimumQuantity decimal(18,3); TargetQuantity decimal(18,3); ReorderQuantity decimal(18,3); IsActive bit; EffectiveFromUtc datetime2(3); nullable EffectiveToUtc; CreatedByUserId Guid FK → auth.Users; CreatedAtUtc datetime2(3); RowVersion.

CHECK quantities >= 0; TargetQuantity >= MinimumQuantity; ReorderQuantity > 0; EffectiveToUtc > EffectiveFromUtc when supplied. Filtered unique active policy per Branch/Product/Unit, with separate company-default index for BranchId IS NULL. Branch receives approved read-only versioned projection; Central alone changes policy.

### 6.2 inventory.ExpiryAlertPolicies

Columns: ExpiryAlertPolicyId Guid PK; nullable BranchId Guid FK; nullable ProductCategoryId Guid FK; nullable ProductId Guid FK; AlertDaysBeforeExpiry int; MinimumRemainingQuantity decimal(18,3); IsActive bit; EffectiveFromUtc datetime2(3); nullable EffectiveToUtc; CreatedByUserId Guid; CreatedAtUtc datetime2(3); RowVersion.

CHECK AlertDaysBeforeExpiry >= 0 and MinimumRemainingQuantity >= 0. Exactly one of ProductId, ProductCategoryId or configured default scope is selected. Overlapping active policies at the same specificity are rejected transactionally. Branch receives approved policy projection.

### 6.3 inventory.StockIncreaseRequests and StockIncreaseRequestDecisions

StockIncreaseRequests: StockIncreaseRequestId Guid PK; BranchId Guid FK; ProductId Guid; ProductUnitId Guid; RequestedQuantity decimal(18,3); RequestReason nvarchar(500); RequestedByEmployeeId Guid; RequestedAtUtc datetime2(3); RequestStatus tinyint; OperationId Guid; RowVersion.

StockIncreaseRequestDecisions: StockIncreaseRequestDecisionId Guid PK; StockIncreaseRequestId Guid FK; Decision tinyint (Approved=1 / Rejected=2 / MoreInformation=3); nullable ApprovedQuantity decimal(18,3); DecidedByUserId Guid FK → auth.Users; DecidedAtUtc datetime2(3); Reason nvarchar(1000); OperationId Guid; RowVersion.

Unique (BranchId, OperationId) for request creation; decisions are append-only and idempotent. Approval authorizes the relevant procurement/replenishment workflow but does not create stock or a receipt by itself.

## 7. Constraints, indexes and transaction boundaries

- Every Central mutable governance header has rowversion. Every Branch-originated projection has a unique source identity and is read-only.
- All quantities use decimal(18,3); monetary rounding is never reused for stock quantity or unit conversion.
- All status/type codes are tinyint with named CHECK constraints and a documented stable code mapping. Unknown values are rejected.
- Product/ProductUnit/Branch references are Central-local FKs where the master exists in Central. Branch-specific location/batch/source transaction references remain GUID correlations unless a corresponding Central projection exists.
- No cascade delete for financial/stock history. Referenced masters are deactivated, not hard-deleted.
- Stocktake approval/freeze, count/recount, variance decision, adjustment command, Branch movement and freeze release are separate durable state transitions.
- Transfer approval, source dispatch, destination receipt, movement posting and exception handling are separate durable state transitions. Each Branch commits its local movement before acknowledging Central.
- Central projection writes, Inbox/ProcessedOperations and acknowledgement Outbox effects follow TD-12 transaction/idempotency boundaries.
- Central reporting never uses projected balances as stock authority for a sale or reservation; the responsible Branch validates and commits availability atomically.

## 8. Required SQL Server integration tests

- Duplicate source projection replay and same source identity with conflicting payload.
- Two Branches projecting same source record GUID without collision because SourceBranchId is part of the unique key.
- Stocktake scope overlap and concurrent freeze attempts.
- Stocktake cannot enter Counting before exact-scope Branch freeze acknowledgement.
- Process restart does not release stocktake lock; release requires durable Central command/Branch acknowledgement.
- Blind counts do not expose expected quantity; duplicate count OperationId is idempotent.
- Concurrent variance decisions and adjustment command replay do not post duplicate stock movements.
- Transfer cannot target the same Branch; duplicate dispatch/receipt messages do not duplicate movements.
- Partial receipt, shortage and damaged quantity remain traceable and do not overstate destination stock.
- Reorder policy overlapping validity and duplicate active scope are rejected.
- Branch projection rows cannot be edited through ordinary Central application paths.
- InventoryBalances projection can be reconciled against immutable movement/reservation/quarantine facts without mutating history.

## 9. Approval boundary

This supplement defines Central inventory physical mapping and synchronized read-only projections. It does not create SQL DDL, EF Core entities, migrations or implementation code. The complete Central and Branch physical packages must still pass cross-document reconciliation and owner approval before migration generation.


## 10. Physical index clarifications and source ownership

### 10.1 Count and variance history

- StocktakeScopeLines uses unique (StocktakeId, ProductId, ProductUnitId, WarehouseLocationId, InventoryBatchId). SQL Server NULL semantics are intentional: one scope row exists for each exact product/unit and nullable location/batch combination. ScopeSequence is separately unique within a Stocktake.
- StocktakeAssignments has two filtered unique indexes: (StocktakeId, EmployeeId) WHERE StocktakeScopeLineId IS NULL AND AssignmentStatus is active; and (StocktakeId, EmployeeId, StocktakeScopeLineId) WHERE StocktakeScopeLineId IS NOT NULL AND AssignmentStatus is active.
- StocktakeVarianceDecisions includes DecisionSequence int NOT NULL (>=1), unique (VarianceCaseId, DecisionSequence), and IsFinal bit NOT NULL. A filtered unique index on VarianceCaseId WHERE IsFinal = 1 permits one effective final decision while retaining append-only review history. A new decision supersedes the prior final decision in one Central transaction; prior rows remain unchanged.
- StocktakeSessionEvents and StockTransferEvents use validated JSON payloads where payload is present (CHECK EventPayload IS NULL OR ISJSON(EventPayload)=1). Event rows are append-only and OperationId is unique within the parent aggregate.

### 10.2 Stock transfer line identity

StockTransferLines includes LineNumber int NOT NULL, unique (StockTransferId, LineNumber), and LineNumber > 0. Multiple lines may reference the same Product/Unit when they represent different source batches; optional SourceInventoryBatchId is preserved as a Branch GUID correlation. Do not rely on a unique index containing nullable batch IDs to identify transfer lines.

### 10.3 Branch-originated StockIncreaseRequests

The authoritative StockIncreaseRequests row is created in the Branch DB. Its Central synchronized copy is read-only, retains the same StockIncreaseRequestId and adds SourceBranchId, SourceRecordId, SourceOperationId, SourceOccurredAtUtc and SynchronizedAtUtc. Unique (SourceBranchId, SourceRecordId) prevents duplicate copies. Central StockIncreaseRequestDecisions references the local Central copy through a Central FK; the decision is returned to Branch through a durable TD-12 command. BranchId is required in both copies; the Central copy also has an FK to org.Branches. There is no cross-database FK.

### 10.4 Projection write ordering

InventoryBatch projection must be available before a dependent InventoryMovementLine or InventoryBalance projection that uses its local Central FK. The synchronization consumer applies parent-before-child ordering within the same source stream and retains Inbox/ProcessedOperations idempotency. If a parent is missing or its source version is ahead, the dependent projection is deferred/retried; it is not written with a dangling GUID or silently dropped.
