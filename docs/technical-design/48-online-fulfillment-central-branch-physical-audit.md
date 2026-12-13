# TD-48 — Online Orders and Fulfillment Central/Branch Physical Audit (Batch 8)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #246 merge (`1512ab37c141ce732e716f6fd1e801e4aebee59d`)  
**Scope:** TD-13 §§3.8–3.9 Online Store and Fulfillment; TD-14 §8 relationships; TD-22 logical specifications; TD-32I Central/Branch physical mapping, code constraints and FK/delete audit.  
**Status:** Source crosswalk and targeted physical-integrity review completed; findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles all online-order and fulfillment candidate tables against TD-22 and TD-32I. It checks Central order authority, Branch operational execution, order/branch/customer tuple consistency, delivery city/area identity, reservation correlation, picking/delivery/pickup task cardinality, failed-delivery returns, inspection/disposition inventory links and local FK/delete behavior.

A documented relationship is not proof of deployed SQL enforcement. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 36 entries in TD-13 §§3.8–3.9 have identifiable logical and physical source locations: 17 Online tables and 19 Fulfillment tables.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `online.Carts` | TD-22 §3.1 | TD-32I §§2.2, 8.1 |
| 2 | `online.CartLines` | TD-22 §3.1 | TD-32I §§2.2, 8.1 |
| 3 | `online.Orders` | TD-22 §3.2 | TD-32I §§2.2, 8.1 |
| 4 | `online.OrderLines` | TD-22 §3.2 | TD-32I §§2.2, 8.1 |
| 5 | `online.OrderStatusHistory` | TD-22 §3.3 | TD-32I §§2.2, 8.1 |
| 6 | `online.OrderReservations` | TD-22 §4.1 | TD-32I §§2.2, 5, 8.1 |
| 7 | `online.OrderDeliveryDetails` | TD-22 §4.2 | TD-32I §§2.2, 8.1 |
| 8 | `online.DeliveryCities` | TD-22 §4.3 | TD-32I §§2.2, 8.1 |
| 9 | `online.DeliveryAreas` | TD-22 §4.3 | TD-32I §§2.2, 8.1 |
| 10 | `online.DeliveryFeeRules` | TD-22 §4.3 | TD-32I §§2.2, 8.1 |
| 11 | `online.FreeDeliveryRules` | TD-22 §4.3 | TD-32I §§2.2, 8.1 |
| 12 | `online.StorePolicies` | TD-22 §4.4 | TD-32I §§2.2, 8.1 |
| 13 | `online.OrderCancellationRequests` | TD-22 §5.1 | TD-32I §§2.2, 8.2 |
| 14 | `online.OrderCancellationDecisions` | TD-22 §5.1 | TD-32I §§2.2, 8.2 |
| 15 | `online.OrderCancellationDecisionLines` | TD-22 §5.1 | TD-32I §§2.2, 8.2 |
| 16 | `online.OrderNotifications` | TD-22 §6.1 | TD-32I §8.2 |
| 17 | `online.NotificationDeliveryAttempts` | TD-22 §6.1 | TD-32I §8.2 |
| 18 | `fulfillment.FulfillmentTasks` | TD-22 §5.2 | TD-32I §§2.4, 8.2 |
| 19 | `fulfillment.FulfillmentExceptions` | TD-22 §5.2 | TD-32I §§3.2, 8 |
| 20 | `fulfillment.FulfillmentExceptionDecisions` | TD-22 §5.2 | TD-32I §§2.4, 8.2 |
| 21 | `fulfillment.FulfillmentExceptionDecisionLines` | TD-22 §5.2 | TD-32I §§2.4, 8.2 |
| 22 | `fulfillment.PickingSessions` | TD-22 §9.1 | TD-32I §§3.2, 8.4 |
| 23 | `fulfillment.PickingLines` | TD-22 §9.1 | TD-32I §§3.2, 8.4 |
| 24 | `fulfillment.PickingLineScans` | TD-22 §9.2 | TD-32I §§3.2, 8.4 |
| 25 | `fulfillment.DeliveryShiftCoordinators` | TD-22 §10.1 | TD-32I §§2.4, 8.2 |
| 26 | `fulfillment.DeliveryAssignments` | TD-22 §10.2 | TD-32I §§2.4, 8.2 |
| 27 | `fulfillment.DeliveryAttempts` | TD-22 §10.3 | TD-32I §§3.2, 8.4 |
| 28 | `fulfillment.FailedDeliveryReturns` | TD-22 §11.2 | TD-32I §§3.2, 8.4 |
| 29 | `fulfillment.FailedDeliveryReturnLines` | TD-22 §11.2 | TD-32I §§3.2, 8.4 |
| 30 | `fulfillment.DeliveryReturnInspections` | TD-22 §11.2 | TD-32I §§3.2, 8.4, 8.5 |
| 31 | `fulfillment.PickupHandovers` | TD-22 §11.1 | TD-32I §§3.2, 8.4 |
| 32 | `fulfillment.PickupRetentionPolicies` | TD-22 §12.1 | TD-32I §§2.4, 8.3 |
| 33 | `fulfillment.PickupNonCollectionCases` | TD-22 §12.2 | TD-32I §§2.4, 8.3 |
| 34 | `fulfillment.PickupNonCollectionDecisions` | TD-22 §12.2 | TD-32I §§2.4, 8.3 |
| 35 | `fulfillment.DeliveryDisputes` | TD-22 §11.3 | TD-32I §§2.4, 8.3 |
| 36 | `fulfillment.DeliveryDisputeDecisions` | TD-22 §11.3 | TD-32I §§2.4, 8.3 |

**Crosswalk result:** 36/36 Online/Fulfillment inventory entries have identifiable logical and physical source locations. This is source coverage, not final composite-key or SQL Server verification.

## 3. Reconciliations confirmed

1. **Order authority:** Central owns cart/order confirmation, payment state, delivery fees, cancellation decisions and fulfillment assignment. Branch owns picking, scans, delivery/pickup execution, failed-delivery return facts and physical inspection.
2. **Reservation lifecycle:** Central creates one OrderReservation per confirmed order and owns the 15-minute OnlineStore payment window or five-hour BranchCreatedUnpaidPickup window. Branch accepts/rejects the physical StockReservation atomically. Late payment never reactivates an expired/cancelled order or stock reservation.
3. **Order snapshots:** Confirmed OrderLines retain immutable product/unit/name/price/discount/quantity values. No post-confirmation customer content edit, split fulfillment, substitution or delivery-time selection is introduced.
4. **Delivery rules:** Customer selects a Central DeliveryCity/DeliveryArea and enters per-order free-text address. Exactly one effective DeliveryFeeRule applies unless a valid FreeDeliveryRule makes the fee zero. Overlapping fee rules block checkout.
5. **Cancellation:** Customer requests are Central-reviewed. Branch cannot cancel a confirmed website order independently. Decision lines record per-line outcomes; order/payment/fulfillment states remain separate.
6. **Fulfillment tasks:** Each paid order has one Picking task and one terminal Delivery/Pickup task, both scoped to its assigned Branch. Picking/Pickup tasks cannot be assigned to delivery employees.
7. **Picking:** Branch stores picking sessions, line quantities and every barcode scan attempt. Shortages/unavailability are reported to Central; no substitute is proposed or applied.
8. **Delivery:** Central assigns a coordinator and delivery employee. Branch records exactly one permitted customer delivery attempt; technical retries do not create another attempt. Delivery disputes are Central-owned and have no invented objection deadline.
9. **Failed delivery:** A failed attempt returns goods to the responsible Branch. Each returned line is inspected before stock disposition. Return/inspection and inventory movement facts remain separate and traceable.
10. **Pickup:** Branch records one PickupHandover. Paid uncollected pickup orders are retained under a Central policy and require an explicit Central non-collection decision; stock is never automatically released.
11. **Cross-database identity:** Central Order/OrderLine/FulfillmentTask/DeliveryAssignment/customer GUIDs in Branch execution records are correlation identities, not cross-database FKs.
12. **Delete behavior:** TD-32I §8 enumerates same-database Central and Branch-local NO ACTION relationships. Explicitly unresolved local inventory references and composite tuple parity remain open.

## 4. Findings requiring resolution

### F-48-01 — DeliveryReturnInspections inventory movement/quarantine references remain unresolved

**Severity:** High — failed-delivery stock disposition integrity.

TD-22 §11.2 and TD-32I §8.5 explicitly leave DeliveryReturnInspections.InventoryMovementId and InventoryQuarantineId pending confirmation of the exact local composite key/ownership contract in the Inventory physical documents. These fields identify Branch-local inventory execution facts, and the Branch database already contains InventoryMovements and InventoryQuarantines.

**Required reconciliation:** define Branch-local NO ACTION FKs to the exact InventoryMovement and InventoryQuarantine keys when populated. If a composite key is required to prove the movement/quarantine belongs to the same returned item, specify that tuple. Central synchronized copies must reference only same-database Central projections when present; never create cross-database FKs. Reconcile TD-18, TD-32E/TD-32L, TD-22 and TD-32I §§8.4–8.5.

**Disposition — design reconciled (2026-12-09):** `DeliveryReturnInspections.InventoryMovementId` and `InventoryQuarantineId` now carry optional Branch-local `ON DELETE NO ACTION` FKs to the exact Branch PKs `inventory.InventoryMovements.InventoryMovementId` and `inventory.InventoryQuarantines.InventoryQuarantineId` — single-column Branch PK targets; no composite tuple is needed because the inspection row is already tied to the returned line through `FailedDeliveryReturnLineId`. Recorded in TD-18 §5.1/§9.1, TD-32E Appendix A, TD-22 §11.2 and TD-32I §8.4; TD-32I §8.5 no longer lists these fields as unresolved. No Central synchronized copy of `DeliveryReturnInspections` exists; any future copy must reference only same-database Central projections by `(SourceBranchId, SourceRecordId)` (TD-32L) and never a cross-database FK. No column or table is added; SQL Server 2025 evidence recorded in PR #295 (2026-12-12): both optional FKs accept NULL and valid Branch parents and reject missing parents (error 547), `ON DELETE NO ACTION`, enabled and trusted in `sys.foreign_keys`.

### F-48-02 — Composite tuple integrity is incomplete for order, customer, Branch and delivery-area relationships

**Severity:** High — cross-parent consistency risk.

TD-32I §8 lists separate single-column FKs for several relationships whose business invariants require matching tuples:

- OrderDeliveryDetails.DeliveryCityId and DeliveryAreaId each reference a valid row, but separate FKs do not prove the selected area belongs to the selected city.
- FulfillmentTasks.OrderId and BranchId each reference valid rows, but separate FKs do not prove the task Branch is the same Branch assigned to the Order.
- OrderNotifications.OrderId and CustomerId each reference valid rows, but separate FKs do not prove the notification customer is the order customer.
- DeliveryDisputes.OrderId and CustomerId each reference valid rows, but separate FKs do not prove the dispute customer is the order customer.
- OrderCancellationDecisionLines.OrderLineId must belong to the order identified by the parent cancellation request/decision; TD-14 currently delegates this to Application validation.
- DeliveryAssignments.FulfillmentTaskId and DeliveryShiftCoordinatorId must belong to the same Branch; the individual FKs do not prove this tuple.

**Required reconciliation:** define the needed alternate keys and composite FKs where practical, including DeliveryAreas(DeliveryAreaId, DeliveryCityId), Orders(OrderId, BranchId), Orders(OrderId, CustomerId), and matching order-line tuples. For any invariant intentionally left to Application validation, document the atomic transaction boundary and negative/concurrency tests. Do not add a generic FK that crosses Central/Branch.

**Disposition — design reconciled (2026-12-09):** the owner approved the composite-key package on existing columns only (same pattern as the 2026-12-09 FK/tuple workstream). New alternate keys and composite Central `NO ACTION` FKs: `DeliveryAreas (DeliveryAreaId, DeliveryCityId)` with `OrderDeliveryDetails (DeliveryCityId, DeliveryAreaId)` (both populated); `Orders (OrderId, BranchId)` with `FulfillmentTasks (OrderId, BranchId)` (task Branch equals the order's assigned Branch); `Orders (OrderId, CustomerId)` with `OrderNotifications (OrderId, CustomerId)` and `DeliveryDisputes (OrderId, CustomerId)` (notification/dispute customer equals the order customer). Recorded in TD-22 §3.2/§4.3/§6.1/§11.3, TD-32I §4/§8.1–§8.3 and TD-14 §8. Two tuples cannot be expressed by the existing rows and remain documented atomic Application contracts with negative and concurrency tests: `OrderCancellationDecisionLines.OrderLineId` must belong to the order identified by the parent decision chain (neither the decision nor the line carries an `OrderId` column), and `DeliveryAssignments` task/coordinator same-Branch ownership (the assignment row carries no `BranchId`); both are recorded in TD-22 §5.1/§10.2 and TD-14 §8. No column is added and no FK crosses Central/Branch; SQL Server 2025 positive/negative tuple evidence recorded in PR #295 (2026-12-12) for the four expressible composites (task order/branch, notification order/customer, dispute order/customer, city/area) with wrong-parent rejection (547), NO ACTION delete blocking, and the `Orders`/`DeliveryAreas` alternate keys rejecting duplicates (2601/2627); the two non-expressible tuples above remain Application runtime gates.

### F-48-03 — Fulfillment task cardinality and task-type invariants need explicit transaction proof

**Severity:** Medium — order fulfillment lifecycle integrity.

TD-32I §2.4 requires exactly one Picking task and one terminal Delivery/Pickup task per paid order, with UNIQUE(OrderId, TaskType). The unique index guarantees at most one task for each type, but does not by itself guarantee that both required tasks exist or that the terminal type matches Orders.FulfillmentType. The same task-type restriction applies to PickingSessions, DeliveryAssignments/Attempts and PickupHandovers.

**Required reconciliation:** document the atomic task-creation transaction that creates exactly the two required task rows when the paid order is accepted for fulfillment. Add negative tests for missing/duplicate tasks and mismatched Delivery/Pickup task type. Preserve unique (OrderId, TaskType) and one active delivery assignment semantics.

**Disposition — design reconciled (2026-12-09):** the owner approved the atomic task-creation transaction contract: when a paid order is accepted for fulfillment, one Central transaction creates exactly the two required task rows — one `Picking` task and one terminal `Delivery` or `Pickup` task matching `Orders.FulfillmentType` — both scoped to the order's single assigned Branch. Negative tests cover a missing Picking task, a missing terminal task, duplicate tasks and a terminal task type that mismatches `FulfillmentType`; `UNIQUE (OrderId, TaskType)` and the one-active-delivery-assignment semantics are preserved. Required-task existence and type matching are not expressible as row-local CHECKs (a row cannot inspect sibling rows) and remain an Application/transaction invariant recorded in TD-32I §2.4 and TD-14 §8. No column, table or index is added; SQL Server 2025 evidence remains pending.

**Owner classification recorded (2026-12-13):** the remaining F-48-03 proof of atomic creation of exactly one Picking task and one matching Delivery/Pickup task is an Application/transaction implementation gate. It does not block physical-schema review solely because it requires runtime evidence; it remains mandatory and the finding stays open until tested.

### F-48-04 — Several row-local Online/Fulfillment CHECK predicates lack stable names

**Severity:** Medium — physical constraint/source-manifest traceability gap.

TD-26 §2 defines stable CHECK naming. TD-22/TD-32I describe row-local predicates without deterministic names in the source, including:

- CartLines.Quantity > 0 and ProductUnit precision.
- DeliveryFeeRules.FeeAmount >= 0 and valid effective period.
- FreeDeliveryRules valid effective period and structured ConditionPayload validity.
- StorePolicies.MinimumOrderAmount >= 0.
- NotificationDeliveryAttempts.AttemptNumber > 0.
- PickingLines picked quantity bounds and positive/valid scan data.
- FailedDeliveryReturnLines returned quantity > 0.
- DeliveryReturnInspections inspected quantity > 0.
- PickupRetentionPolicies positive retention period.

**Required reconciliation:** assign deterministic names following TD-26 §2, record exact predicates and owning databases, and add them to TD-36/TD-37. Keep cross-row quantity caps, task cardinality, active assignment overlap, delivery-fee overlap and order/customer/Branch tuple rules in their explicit transaction or composite-FK contracts.

**Disposition — design reconciled (2026-12-08):** 10 deterministic names are assigned per TD-26 §2 in TD-32I §17 — seven Central Online CHECKs in §17.1 (`CK_CartLines_Quantity_Positive`, `CK_DeliveryFeeRules_FeeAmount_NonNegative`, `CK_DeliveryFeeRules_EffectivePeriod_Valid`, `CK_FreeDeliveryRules_EffectivePeriod_Valid`, `CK_StorePolicies_MinimumOrderAmount_NonNegative`, `CK_NotificationDeliveryAttempts_AttemptNumber_Positive`, `CK_PickupRetentionPolicies_RetentionDurationValue_Positive`) and three Branch Fulfillment CHECKs in §17.2 (`CK_PickingLines_PickedQuantity_Bounded`, `CK_PickingLineScans_ScannedBarcode_NotEmpty`, `CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive`) — each with its exact predicate and owning database; TD-22 records each name at its table and all 10 are indexed in TD-36 §15 and TD-37. `CK_PickingLines_PickedQuantity_Bounded` (`PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity`) was owner-confirmed on 2026-12-08; shortage/overage and LineStatus transitions stay Application/transaction contracts. CartLine ProductUnit precision, DeliveryFeeRules period overlap, `ConditionPayload` semantic validity and cumulative returned-quantity inspection coverage remain transaction contracts because a row-local CHECK cannot inspect another row. `fulfillment.DeliveryReturnInspections` has no inspected-quantity column, so that predicate maps to the already named `CK_SalesReturnInspections_InspectedQuantity_Positive` (TD-32G §20) with full coverage enforced transactionally; the resolution is recorded in TD-22 §11.2 and TD-32I §17.3. SQL Server 2025 positive/negative tests recorded in PR #295 (2026-12-12): all seven Central and three Branch row-local CHECKs accept approved values and reject violations with error 547, and the catalog asserts exactly these 10 names plus the §13/§5 additions are present, enabled and trusted in `sys.check_constraints`; no column, table, DDL or migration is introduced.

### F-48-05 — FreeDeliveryRules.ConditionPayload needs an explicit serialization/version contract

**Severity:** Medium — rule evolution and validation ambiguity.

TD-22 §4.3 defines ConditionPayload as structured condition data; TD-32I §2.2 describes it as versioned structured data validated against a closed allowlist. The source does not explicitly identify the serialization format, schema-version field, maximum payload size or exact SQL validation predicate.

**Required reconciliation:** specify whether ConditionPayload is JSON. If JSON, define schema version, allowed shape/size, an ISJSON CHECK with stable name and versioned Application validation. If it is not JSON, specify the serialization format and strict validation/rejection behavior. The payload must remain data, never executable code, SQL or arbitrary expressions.

**Disposition — design reconciled (2026-12-08):** `ConditionPayload` is designated JSON. The existing `CK_FreeDeliveryRules_ConditionPayload_IsJson` (TD-32I §7) is completed by `CK_FreeDeliveryRules_ConditionPayload_Size` (`DATALENGTH(ConditionPayload) <= 8192`) declared in TD-32I §16.1 and indexed in TD-36 §13/TD-37. The payload is a version-1 JSON object (`schemaVersion`, `conditionType`, `condition`) validated by the strict `free-delivery-rule/v1` Application schema against the selected `ConditionType` closed allowlist; it is never executable code, SQL or an arbitrary expression. TD-22 §4.3 records the same contract. SQL Server 2025 positive/negative JSON, size and semantic-validation tests recorded in PR #295 (2026-12-12): the exact 8192-byte boundary is accepted, oversize payloads and non-JSON text are rejected with error 547, and both CHECKs are enabled and trusted (semantic validation against `ConditionType` remains an Application contract); no column, table, DDL or migration is introduced.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for same-city/area, same-order customer, same-order Branch, order-line ownership and local InventoryMovement/InventoryQuarantine references — **recorded in PR #295 (2026-12-12) for same-city/area, same-order customer, same-order Branch and both local inventory references (547 rejections, NO ACTION delete blocking, enabled and trusted); order-line ownership (`OrderCancellationDecisionLines`) remains an Application runtime gate (non-DDL)**.
- Atomic checkout tests covering order, order lines, delivery details, OrderReservation, Outbox and Branch stock-reservation command.
- Expiry/late-payment tests for 15-minute OnlineStore and five-hour BranchCreatedUnpaidPickup windows, including delayed and duplicate release commands.
- Fulfillment tests proving exactly one Picking and one terminal task, one delivery attempt, one pickup handover and one active delivery assignment.
- Picking tests for scan replay, wrong barcode, partial pick, shortage decision and employee/session authorization.
- Failed-delivery return tests proving every returned quantity is inspected and every stock movement/quarantine is linked to the correct returned line.
- Delivery dispute and pickup non-collection tests proving Central decisions do not independently mutate stock/payment facts.
- Whole-package Central/Branch sign-off and SQL Server runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Online/Fulfillment source crosswalk: **36/36 located**.
- Central order authority and Branch fulfillment execution boundaries: **documented at source level; SQL/runtime proof pending**.
- F-48-01: **design reconciled 2026-12-09; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** (Branch-local movement/quarantine FKs positive/negative, NO ACTION, enabled and trusted). F-48-02: **design reconciled 2026-12-09; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** for the four expressible composite tuples and the Orders/DeliveryAreas alternate keys (the `OrderCancellationDecisionLines` and `DeliveryAssignments` tuples remain Application runtime gates). F-48-03: **design reconciled 2026-12-09** (atomic task-creation transaction contract; phase 5d; non-DDL — SQL Server 2025 evidence pending as a runtime gate). F-48-04 and F-48-05: **design reconciled 2026-12-08; SQL Server 2025 contract evidence recorded in PR #295 2026-12-12** (ten row-local CHECKs and the ConditionPayload JSON/8192-byte contract respectively). No schema shape was changed by this audit.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Customer CRM, loyalty and complaints using TD-13 §3.10, TD-14 §9, TD-22 §§2, 7–8 and the applicable TD-32I physical supplements. Findings must be recorded before any physical mapping is changed.
