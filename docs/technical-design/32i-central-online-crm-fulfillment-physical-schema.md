# TD-32I — Central Online Commerce, Customer, Loyalty and Fulfillment Physical Mapping

**Version:** 0.1  
**Status:** Implementation baseline — aligned to approved TD-22/TD-32; final cross-schema reconciliation and 226-table field-level review pending  
**Date:** 2026-11-28  
**Depends on:** TD-12, TD-19, TD-20, TD-21, TD-22, TD-26, TD-29, TD-30, TD-31 and TD-32.

> This document translates the already-approved TD-22 rules into the Central/Branch physical implementation boundary. It does not authorize migrations until the full register and cross-module review are complete.

## 1. Authority and database placement

| Area | Central authority | Branch responsibility |
|---|---|---|
| Customer identity/profile | `crm.Customers`, phone verification and duplicate resolution | No customer master maintenance |
| Cart and online order | `online.*` authoritative | Assigned-order projection only |
| Checkout reservation | Central lifecycle; OnlineStore 15-minute deadline and BranchCreatedUnpaidPickup 5-hour deadline | Branch accepts/rejects physical stock reservation atomically |
| Delivery policy | Central cities, areas, fee/free-delivery rules and store policy | Consumes approved assignment details |
| Loyalty | Central rules, accounts, lots, ledger and redemption authority | May submit permitted earning facts; no redemption |
| Complaints/disputes | Central workflow and decision | Supplies execution facts when requested |
| Fulfillment | Central task creation, assignment, exception decisions and dispute authority | Physical picking, packing, handover, pickup and delivery execution |

All cross-database identifiers are correlation GUIDs only. Do not create cross-database foreign keys or attempt distributed SQL transactions.

## 2. Central table groups

The following TD-22 tables are Central-owned. The existing TD-22 column definitions remain authoritative unless this physical mapping explicitly clarifies an implementation constraint.

### 2.1 Customer and verification

- `crm.Customers`
- `crm.CustomerPhoneVerifications`
- `crm.CustomerDuplicateResolutions`

Physical requirements:
- `Customers.UserId` is a unique FK to `auth.Users.UserId`; `AccountType=Customer` is validated in the application layer per TD-29.
- Unique indexes: `CustomerNumber`, normalized phone, and `UserId`.
- Normalize phone to one canonical international representation before uniqueness checks; do not store multiple formatting variants as distinct customers.
- Verification rows store only OTP hashes, expiry, attempt state and provider reference. OTP plaintext is never persisted.
- Concurrent verification attempts use rowversion plus a conditional status/expiry update; a code can be consumed successfully only once.
- Duplicate resolution preserves both customer identities and historical transaction references. A canonical-customer lookup resolves the duplicate; no destructive reassignment of historical order/payment records.

### 2.2 Cart and online order

- `online.Carts`, `online.CartLines`
- `online.Orders`, `online.OrderLines`, `online.OrderStatusHistory`
- `online.OrderReservations`, `online.OrderDeliveryDetails`
- `online.DeliveryCities`, `online.DeliveryAreas`, `online.DeliveryFeeRules`, `online.FreeDeliveryRules`, `online.StorePolicies`
- `online.OrderCancellationRequests`, `online.OrderCancellationDecisions`, `online.OrderCancellationDecisionLines`

Physical requirements:
- Unique indexes: `Orders.OrderNumber`; `OrderReservations.OrderId`; `OrderReservations.OperationId`; `Carts` may have at most one Active cart per customer (filtered unique index).
- `CartLines` unique by CartId + ProductId + ProductUnitId; quantity is positive and validated against the product unit precision.
- The order header and all order lines, price/promotion snapshots, delivery detail, reservation intent and Outbox message are committed in one Central transaction. The physical stock reservation itself is accepted in the Branch database and acknowledged asynchronously through TD-12.
- A checkout OperationId is stable across retries. Replaying it returns the original order/reservation result and must not create another order or reservation.
- The Central reservation expiry is source-specific: OnlineStore is exactly 15 minutes; BranchCreatedUnpaidPickup is exactly 5 hours from the persisted reservation start. Expiry processing is idempotent and sends a release command through `sync.BranchCommands`; a delayed command cannot release a different/newer reservation.
- BranchCreatedUnpaidPickup is initiated by an authenticated Branch employee. Central owns the order/reservation lifecycle; the assigned Branch owns atomic physical stock exclusion. On five-hour expiry Central cancels the order and issues the idempotent release command. Late payment never reactivates the order or reservation.
- A payment callback arriving after expiry is recorded against the original order/payment attempt, cannot reopen the order or stock reservation, and follows the approved late-payment handling path in TD-21.
- Order status, payment status, refund status and fulfillment status remain separate state machines. Do not collapse them into a single status column.
- Price, product name, SKU, unit, discount, delivery fee, loyalty redemption and final amount are immutable order snapshots after confirmation.
- Final payable amount follows TD-31: retain precision in intermediate calculations and apply AwayFromZero rounding only at the final invoice/payment boundary.
- Delivery address is per order only. No reusable customer-address table, guest checkout, split order, customer-selected delivery time, or automatic substitution is introduced.
- Delivery fee rules must have non-overlapping effective periods for the same applicable area/scope. The checkout selects exactly one effective rule or a valid free-delivery rule; ambiguity blocks checkout rather than selecting arbitrarily.
- `FreeDeliveryRules.ConditionPayload` is versioned structured data validated against a closed allowlist. It is not executable code, SQL, or arbitrary expressions.
- `OrderStatusHistory` is append-only. A state transition and its history row are persisted in the same transaction.

### 2.3 Customer loyalty and complaints

Central-owned tables:
- `crm.LoyaltyProgramRules`
- `crm.LoyaltyAccounts`
- `crm.LoyaltyPointTransactions`
- `crm.LoyaltyPointLots`
- `crm.LoyaltyPointLotAllocations`
- `crm.CustomerComplaints`
- `crm.ComplaintActions`
- `crm.ComplaintAssignments`

Physical requirements:
- Loyalty balance is derived from the immutable point ledger; a cached balance may be maintained only in the same transaction as the ledger update and protected by rowversion/conditional updates.
- Earned points are represented as identifiable lots with expiry/rule snapshot as applicable. Redemption consumes eligible lots deterministically (earliest expiry first, then creation time, then LotId) and records each consumption in `LoyaltyPointLotAllocations`.
- A redemption request must atomically verify customer status, available non-expired points, applicable rule/version and order eligibility. Online redemption only; Branch POS redemption is not enabled in this release.
- Points are earned only after completed sale and confirmed payment. Returns create compensating negative ledger transactions and reverse earned points proportionally; never edit/delete the original earning transaction.
- Offline Branch POS earning facts are durably pending Central posting and cannot increase redeemable balance until Central validates and posts them. Branch POS redemption is prohibited; redemption is Online Store only.
- A complaint is linked to a customer and may reference an order by same-database FK. Actions and assignments are append-only history; resolving a complaint does not rewrite the underlying order, payment, delivery or refund facts.
- Duplicate customer resolution and loyalty consolidation must be idempotent and auditable. No duplicate point value may be introduced by retries.

### 2.4 Central fulfillment authority

Central-owned tables from TD-22 and the TD-32 register:
- `fulfillment.FulfillmentTasks`
- `fulfillment.FulfillmentExceptionDecisions`
- `fulfillment.FulfillmentExceptionDecisionLines`
- `fulfillment.DeliveryShiftCoordinators`
- `fulfillment.DeliveryAssignments`
- `fulfillment.PickupRetentionPolicies`
- `fulfillment.PickupNonCollectionCases`
- `fulfillment.PickupNonCollectionDecisions`
- `fulfillment.DeliveryDisputes`
- `fulfillment.DeliveryDisputeDecisions`

Physical requirements:
- Each order has one Central `Picking` task and one terminal task (`Delivery` or `Pickup`) matching `Orders.FulfillmentType`; both belong to the order's single assigned Branch, proven by composite FK `(OrderId, BranchId)` → `Orders (OrderId, BranchId)` (F-48-02, owner-approved 2026-12-09). Enforce UNIQUE `(OrderId, TaskType)`, not UNIQUE `OrderId`. Task retries are represented by OperationId/attempt history, not duplicate tasks.
- Atomic task-creation contract (F-48-03, owner-approved 2026-12-09): one Central transaction creates exactly the two required task rows when the paid order is accepted for fulfillment. Required-task existence and terminal-type matching are not expressible as row-local CHECKs (a row cannot inspect sibling rows); they are Application/transaction invariants proven by negative tests for a missing Picking task, a missing terminal task, duplicate tasks and a terminal type mismatching `FulfillmentType`.
- `PickingSessions` may reference only the order's Picking task; `DeliveryAssignments` and `DeliveryAttempts` may reference only its Delivery task; `PickupHandovers` may reference only its Pickup task. Validate these type/fulfillment matches in Central/Branch Application workflows.
- Task assignment and reassignment are explicit Central commands with actor, reason, version and timestamp. A Branch cannot self-assign another Branch's order.
- Delivery coordinator and delivery assignment references are Central-local. Branch execution uses GUID correlation only.
- Pickup retention deadline is computed from the approved policy snapshot attached to the task/order. Changing the current policy does not retroactively change existing orders.
- A non-collected pickup case is opened only after its stored deadline and is decided centrally. It cannot independently issue a refund or restore stock.
- Delivery dispute submission preserves the original delivery completion evidence and does not itself refund or cancel the order. Central decision is explicit and auditable.
- No delivery proof feature or new customer signature/photo evidence requirement is added. Persist only execution facts already defined by TD-22 and approved project decisions.

## 3. Branch operational projection and execution

Branch stores only the minimum assigned-order information and local execution evidence. It does not store a customer master or permit customer search.

### 3.1 Assigned order projection

Projection content:
- Central OrderId, OrderNumber, source version and synchronization metadata.
- Order lines: ProductId/ProductUnitId, SKU, product-name snapshot, quantity and approved price/discount snapshot.
- Fulfillment type and current Central task/version.
- For delivery only: delivery address, instructions, contact name and contact phone.
- For pickup: only the customer name/phone needed to identify and hand over the order.
- No email, full customer profile, other orders, loyalty balance, saved address book or customer search index.

Projection is immutable by Branch users. Updates are accepted only as newer authenticated Central versions. A stale or out-of-order event cannot overwrite a newer version.

### 3.2 Branch execution

Branch records local facts for:
- Picking start/completion and picked quantities.
- Approved exception requests for unavailable/damaged items; no automatic substitution.
- Packing/ready-for-pickup or ready-for-delivery.
- Handover and delivery/pickup completion status already allowed by TD-22.
- Failed delivery and return-to-Branch handling.
- Pickup not collected evidence and stock return/quarantine outcome.

Use the exact Branch table names and detailed columns already defined by TD-22. Do not duplicate Central authority tables locally. Each execution command has an OperationId and is committed with the Branch Outbox event in the same local transaction.

No delivery proof capability is introduced. Do not add customer signatures, GPS trails, photographs, or proof-of-delivery document requirements.

## 4. Required indexes, constraints and concurrency

| Table/group | Required physical enforcement |
|---|---|
| Customers | Unique normalized phone, CustomerNumber and UserId |
| Active carts | Filtered unique Active cart per CustomerId |
| CartLines | Unique CartId + ProductId + ProductUnitId |
| Orders | Unique OrderNumber; alternate keys (OrderId, BranchId) and (OrderId, CustomerId); index CustomerId + CreatedAtUtc; index BranchId + OrderStatus + CreatedAtUtc |
| DeliveryAreas | Alternate key (DeliveryAreaId, DeliveryCityId) — composite FK target proving a selected area belongs to the selected city (F-48-02) |
| OrderReservations | Unique OrderId and OperationId; index ReservationStatus + ExpiresAtUtc |
| OrderStatusHistory | Index OrderId + ChangedAtUtc; append-only |
| DeliveryFeeRules | Index AreaId + EffectiveFromUtc + EffectiveToUtc; application rejects overlapping active periods |
| LoyaltyPointTransactions | Unique OperationId/BusinessReference where applicable; alternate key (LoyaltyPointTransactionId, LoyaltyAccountId); immutable ledger |
| LoyaltyPointLots | Index LoyaltyAccountId + ExpiresAtUtc + EarnedAtUtc; alternate key (LoyaltyPointLotId, LoyaltyAccountId) |
| LoyaltyPointLotAllocations | Unique (LoyaltyPointTransactionId, LoyaltyPointLotId, AllocationType); required LoyaltyAccountId with composite same-account FKs to both alternate keys (F-49-02) |
| FulfillmentTasks | Unique OrderId + TaskType; index BranchId + TaskStatus + AssignedAtUtc |
| DeliveryAssignments | Index DeliveryShiftCoordinatorId + AssignmentStatus; enforce one active assignment per task |
| Complaints/Disputes | Index CustomerId/OrderId + CreatedAtUtc; append-only decisions/actions |

### 4.1 Branch-local fulfillment execution constraints and indexes

The following constraints apply to the authoritative Branch execution tables. Central task/order GUIDs remain correlation values only; do not create cross-database FKs.

| Branch table | Required physical enforcement |
|---|---|
| `fulfillment.PickingSessions` | UNIQUE `FulfillmentTaskId` (one session for the Picking task); index `(OrderId, StartedAtUtc)` |
| `fulfillment.PickingLines` | UNIQUE `(PickingSessionId, OrderLineId)`; local FK to PickingSessions; OrderLineId is a Central correlation GUID |
| `fulfillment.PickingLineScans` | Local FK to PickingLines; index `(PickingLineId, ScannedAtUtc)`; retain every scan attempt |
| `fulfillment.FulfillmentExceptions` | Index `(FulfillmentTaskId, ExceptionStatus, ReportedAtUtc)`; exception GUID is stable across Branch/Central synchronization; Central decision FK is local to Central copy |
| `fulfillment.DeliveryAttempts` | UNIQUE `OrderId`; `AttemptNumber = 1`; one attempt belongs to the Delivery task through its `DeliveryAssignmentId` correlation |
| `fulfillment.FailedDeliveryReturns` | UNIQUE `DeliveryAttemptId`; local FK to DeliveryAttempts |
| `fulfillment.FailedDeliveryReturnLines` | UNIQUE `(FailedDeliveryReturnId, OrderLineId)`; local FK to FailedDeliveryReturns; OrderLineId remains a Central correlation GUID |
| `fulfillment.DeliveryReturnInspections` | Local FK to FailedDeliveryReturnLines; index `(FailedDeliveryReturnLineId, InspectedAtUtc)` |
| `fulfillment.PickupHandovers` | UNIQUE `FulfillmentTaskId` and UNIQUE `OrderId`; one final handover per Pickup task/order |

All local execution rows use stable OperationIds where the TD-12 command/event contract requires idempotent processing. Outbox and the business row commit in the same Branch transaction. Task type matching, order fulfillment type, Branch ownership, positive quantities and cross-row quantity caps are Application/transaction invariants; no cross-database FK is introduced.

All mutable workflow headers use rowversion. Critical balances, reservation state and assignment state use conditional updates or short transactions; do not rely on a read-then-write check without concurrency protection.

## 5. Transaction and integration boundaries

1. Central checkout transaction persists order, lines, immutable commercial snapshots, reservation intent and Outbox event.
2. Branch reservation command is idempotent and atomically reserves exact eligible batch quantities under the same stock concurrency rules as POS.
3. Central confirms the reservation only after Branch acceptance; a rejected reservation cancels checkout and releases any partial local reservation atomically.
4. Successful payment confirmation and order transition are idempotent and recorded in Central with the provider event.
5. Fulfillment task creation (one Picking plus one Delivery/Pickup task) is triggered only after valid payment confirmation and accepted stock reservation. BranchCreatedPaidPickup remains the explicitly paid Branch-originated path; BranchCreatedUnpaidPickup becomes eligible only after its payment is confirmed within the five-hour window.
6. Branch picking/handover events are committed locally with Outbox and consumed centrally through durable Inbox/ProcessedOperations.
7. Central decisions (release reservation, approve exception, cancel, assignment) are delivered through TD-12 BranchCommands. The Branch applies each command once by OperationId.
8. No operation assumes an atomic transaction spanning Central and Branch databases.

## 6. Migration gate

Before creating EF Core mappings/migrations:
- Verify every table and column against TD-22 and TD-32; do not silently omit any approved TD-22 table.
- Confirm exact Branch execution table names and their ownership.
- Reconcile all relationships with TD-14 and remove cross-database FKs.
- Add the table groups to the final Central/Branch DbContext inventory.
- Add SQL Server integration tests for checkout idempotency, reservation expiry/release races, loyalty concurrent redemption, and out-of-order fulfillment events.


## 7. Numeric code physical parity — Online, CRM and Fulfillment

The following named SQL Server CHECK constraints are required on the Central tables. Each constraint enforces the complete TD-34 code family and rejects unknown values:

| Table.Column | Named CHECK constraint | Exact predicate |
|---|---|---|
| `online.FreeDeliveryRules.ConditionType` | `CK_FreeDeliveryRules_ConditionType_Code` | `ConditionType IN (1,2,3,4)` |
| `fulfillment.FulfillmentExceptionDecisions.Decision` | `CK_FulfillmentExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |
| `fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome` | `CK_FulfillmentExceptionDecisionLines_ApprovedOutcome_Code` | `ApprovedOutcome IN (1,2)` |
| `online.OrderNotifications.NotificationType` | `CK_OrderNotifications_NotificationType_Code` | `NotificationType IN (1,2,3,4,5,6,7)` |
| `crm.CustomerComplaints.ComplaintCategory` | `CK_CustomerComplaints_ComplaintCategory_Code` | `ComplaintCategory IN (1,2,3,4,5,6,7)` |
| `fulfillment.PickupNonCollectionDecisions.Decision` | `CK_PickupNonCollectionDecisions_Decision_Code` | `Decision IN (1,2,3)` |
| `fulfillment.PickupNonCollectionDecisions.ProductDisposition` | `CK_PickupNonCollectionDecisions_ProductDisposition_Code` | `ProductDisposition IN (1,2,3,4)` |

Additional payload validation: `CK_FreeDeliveryRules_ConditionPayload_IsJson` enforces `ISJSON(ConditionPayload, OBJECT) = 1` (SQL Server 2022+ syntax; target SQL Server 2025). The Application Layer must validate the versioned payload shape against `ConditionType`; SQL JSON validity alone does not establish semantic validity. No dynamic SQL, executable expression or arbitrary predicate is permitted.

`ComplaintCategory=7` is allowed because `CustomerComplaints.Description` is already required and carries the explanation. Notification types remain order-lifecycle events only. Fulfillment header decisions and line outcomes remain separate; pickup decisions do not mutate inventory. These constraints do not replace workflow transition validation or transaction/concurrency tests.


## 15. Remaining TD-22 numeric code CHECK constraints

The following named CHECK constraints complete the TD-22 code allowlists. Each table copy enforces the same code family locally; Central authority and Branch execution/projection boundaries remain unchanged. The owner-approved TD-22 §14A catalogues (DeliveryConditionType, FulfillmentExceptionDecision/ApprovedOutcome, OrderNotificationType, ComplaintCategory, PickupNonCollectionDecision and ProductDisposition) retain their named constraints already recorded in TD-34.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Central | `crm.Customers.CustomerStatus` | CustomerStatus | `CK_Customers_CustomerStatus_Code` | `CustomerStatus IN (1,2,3,4)` |
| Central | `crm.CustomerPhoneVerifications.VerificationStatus` | CustomerVerificationStatus | `CK_CustomerPhoneVerifications_VerificationStatus_Code` | `VerificationStatus IN (1,2,3,4,5)` |
| Central | `crm.CustomerDuplicateResolutions.ResolutionStatus` | CustomerMergeResolutionStatus | `CK_CustomerDuplicateResolutions_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3,4)` |
| Central | `online.Carts.CartStatus` | CartStatus | `CK_Carts_CartStatus_Code` | `CartStatus IN (1,2,3)` |
| Central and Branch order projection | `online.Orders.SourceType` | OrderSourceType | `CK_Orders_SourceType_Code` | `SourceType IN (1,2,3)` |
| Central and Branch order projection | `online.Orders.FulfillmentType` | FulfillmentType | `CK_Orders_FulfillmentType_Code` | `FulfillmentType IN (1,2)` |
| Central and Branch order projection | `online.Orders.OrderStatus` | OrderStatus | `CK_Orders_OrderStatus_Code` | `OrderStatus IN (1,2,3,4,5,6,7,8,9,10)` |
| Central | `online.OrderStatusHistory.PreviousStatus` (nullable) | OrderStatus | `CK_OrderStatusHistory_PreviousStatus_Code` | `PreviousStatus IS NULL OR PreviousStatus IN (1,2,3,4,5,6,7,8,9,10)` |
| Central | `online.OrderStatusHistory.NewStatus` | OrderStatus | `CK_OrderStatusHistory_NewStatus_Code` | `NewStatus IN (1,2,3,4,5,6,7,8,9,10)` |
| Central | `online.OrderReservations.ReservationStatus` | OrderReservationStatus | `CK_OrderReservations_ReservationStatus_Code` | `ReservationStatus IN (1,2,3,4,5,6)` |
| Central | `online.OrderReservations.ReleaseReason` (nullable) | ReservationReleaseReason | `CK_OrderReservations_ReleaseReason_Code` | `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)` |
| Central | `online.OrderCancellationRequests.CancellationStage` | CancellationStage | `CK_OrderCancellationRequests_CancellationStage_Code` | `CancellationStage IN (1,2)` |
| Central | `online.OrderCancellationRequests.RequestStatus` | CancellationRequestStatus | `CK_OrderCancellationRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3)` |
| Central | `online.OrderCancellationDecisions.Decision` | CancellationDecision | `CK_OrderCancellationDecisions_Decision_Code` | `Decision IN (1,2)` |
| Central | `online.OrderCancellationDecisionLines.ProductDisposition` | OrderCancellationProductDisposition | `CK_OrderCancellationDecisionLines_ProductDisposition_Code` | `ProductDisposition IN (1,2,3,4)` |
| Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskType` | FulfillmentTaskType | `CK_FulfillmentTasks_TaskType_Code` | `TaskType IN (1,2,3)` |
| Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskStatus` | FulfillmentTaskStatus | `CK_FulfillmentTasks_TaskStatus_Code` | `TaskStatus IN (1,2,3,4,5)` |
| Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionType` | FulfillmentExceptionType | `CK_FulfillmentExceptions_ExceptionType_Code` | `ExceptionType IN (1,2,3,4)` |
| Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionStatus` | FulfillmentExceptionStatus | `CK_FulfillmentExceptions_ExceptionStatus_Code` | `ExceptionStatus IN (1,2,3)` |
| Central | `online.OrderNotifications.Channel` | CustomerNotificationChannel | `CK_OrderNotifications_Channel_Code` | `Channel IN (1,2)` |
| Central | `online.OrderNotifications.NotificationStatus` | CustomerNotificationStatus | `CK_OrderNotifications_NotificationStatus_Code` | `NotificationStatus IN (1,2,3)` |
| Central | `online.NotificationDeliveryAttempts.DeliveryStatus` | CustomerNotificationDeliveryStatus | `CK_NotificationDeliveryAttempts_DeliveryStatus_Code` | `DeliveryStatus IN (1,2)` |
| Central and restricted Branch projection | `crm.LoyaltyAccounts.AccountStatus` | LoyaltyAccountStatus | `CK_LoyaltyAccounts_AccountStatus_Code` | `AccountStatus IN (1,2)` |
| Central and Branch durable event | `crm.LoyaltyPointTransactions.TransactionType` | LoyaltyTransactionType | `CK_LoyaltyPointTransactions_TransactionType_Code` | `TransactionType IN (1,2,3,4,5,6)` |
| Central and Branch durable event | `crm.LoyaltyPointTransactions.SourceType` | LoyaltySourceType | `CK_LoyaltyPointTransactions_SourceType_Code` | `SourceType IN (1,2,3,4,5)` |
| Central | `crm.LoyaltyPointLots.LotStatus` | LoyaltyLotStatus | `CK_LoyaltyPointLots_LotStatus_Code` | `LotStatus IN (1,2,3,4,5)` |
| Central | `crm.LoyaltyPointLotAllocations.AllocationType` | LoyaltyAllocationType | `CK_LoyaltyPointLotAllocations_AllocationType_Code` | `AllocationType IN (1,2,3)` |
| Central | `crm.CustomerComplaints.ComplaintStatus` | ComplaintStatus | `CK_CustomerComplaints_ComplaintStatus_Code` | `ComplaintStatus IN (1,2,3,4,5,6)` |
| Central | `crm.ComplaintActions.ActionType` | ComplaintActionType | `CK_ComplaintActions_ActionType_Code` | `ActionType IN (1,2,3,4,5,6)` |
| Central | `crm.ComplaintActions.PreviousStatus` (nullable) | ComplaintStatus | `CK_ComplaintActions_PreviousStatus_Code` | `PreviousStatus IS NULL OR PreviousStatus IN (1,2,3,4,5,6)` |
| Central | `crm.ComplaintActions.NewStatus` (nullable) | ComplaintStatus | `CK_ComplaintActions_NewStatus_Code` | `NewStatus IS NULL OR NewStatus IN (1,2,3,4,5,6)` |
| Branch | `fulfillment.PickingSessions.SessionStatus` | PickingSessionStatus | `CK_PickingSessions_SessionStatus_Code` | `SessionStatus IN (1,2,3,4)` |
| Branch | `fulfillment.PickingLines.LineStatus` | FulfillmentLineStatus | `CK_PickingLines_LineStatus_Code` | `LineStatus IN (1,2,3,4,5)` |
| Branch | `fulfillment.PickingLineScans.ScanResult` | BarcodeScanResult | `CK_PickingLineScans_ScanResult_Code` | `ScanResult IN (1,2,3)` |
| Central and Branch assignment projection | `fulfillment.DeliveryAssignments.AssignmentStatus` | FulfillmentAssignmentStatus | `CK_DeliveryAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3,4,5)` |
| Branch and Central synchronized copy | `fulfillment.DeliveryAttempts.AttemptStatus` | DeliveryAttemptStatus | `CK_DeliveryAttempts_AttemptStatus_Code` | `AttemptStatus IN (1,2)` |
| Branch and Central synchronized copy | `fulfillment.PickupHandovers.VerificationMethod` | VerificationMethod | `CK_PickupHandovers_VerificationMethod_Code` | `VerificationMethod IN (1)` |
| Branch and Central synchronized copy | `fulfillment.PickupHandovers.HandoverStatus` | HandoverStatus | `CK_PickupHandovers_HandoverStatus_Code` | `HandoverStatus IN (1,2)` |
| Branch | `fulfillment.FailedDeliveryReturns.ReturnStatus` | CustomerReturnStatus | `CK_FailedDeliveryReturns_ReturnStatus_Code` | `ReturnStatus IN (1,2,3,4,5)` |
| Branch | `fulfillment.DeliveryReturnInspections.InspectionOutcome` | ReturnInspectionOutcome | `CK_DeliveryReturnInspections_InspectionOutcome_Code` | `InspectionOutcome IN (1,2,3)` |
| Central | `fulfillment.DeliveryDisputes.DisputeStatus` | DisputeStatus | `CK_DeliveryDisputes_DisputeStatus_Code` | `DisputeStatus IN (1,2,3,4,5)` |
| Central | `fulfillment.DeliveryDisputeDecisions.Decision` | DisputeDecision | `CK_DeliveryDisputeDecisions_Decision_Code` | `Decision IN (1,2)` |
| Central | `fulfillment.PickupRetentionPolicies.RetentionDurationUnit` | RetentionDurationUnit | `CK_PickupRetentionPolicies_RetentionDurationUnit_Code` | `RetentionDurationUnit IN (1,2)` |
| Central | `fulfillment.PickupNonCollectionCases.CaseStatus` | RetentionCaseStatus | `CK_PickupNonCollectionCases_CaseStatus_Code` | `CaseStatus IN (1,2,3,4)` |

### 15.1 Additional non-code sequence constraint

`fulfillment.DeliveryAttempts.AttemptNumber` is a sequence/count field, not an enum. The single-attempt business rule requires the named constraint `CK_DeliveryAttempts_AttemptNumber_OnlyOne` with predicate `AttemptNumber = 1`. Technical retries reuse the same OperationId and never create a second attempt row.

### 15.2 Semantic safeguards

1. OrderStatusHistory PreviousStatus/NewStatus reuse the OrderStatus code family; PreviousStatus is NULL only for the initial history row.
2. OrderReservationStatus is distinct from stock reservation status in TD-18.
3. CustomerNotificationChannel/Status/DeliveryStatus are three separate code families; CustomerNotificationChannel is Website/Email only and is not TD-23 AlertNotificationChannel.
4. FulfillmentTaskStatus, FulfillmentAssignmentStatus, PickingSessionStatus, FulfillmentLineStatus and DeliveryAttemptStatus are separate lifecycles.
5. Loyalty transaction type/source, lot status and allocation type are separate families. A return/reversal is not represented by mutating the original ledger row.
6. ComplaintStatus and DisputeStatus are separate workflows. ComplaintActions status snapshots reuse ComplaintStatus, not a separate status catalogue.
7. OrderCancellationProductDisposition, PickupNonCollectionProductDisposition and ReturnInspectionOutcome remain separate code families.
8. CustomerReturnStatus maps to FailedDeliveryReturns.ReturnStatus in this schema; it does not describe a supplier return or POS SalesReturn.
9. These allowlists do not replace state-transition, authorization, stock-inspection, refund or Central-command validation.



## 8. Online, CRM and Fulfillment FK delete-behavior audit — 2026-12-03

This section enumerates only same-database FKs explicitly supported by TD-22, TD-14 and the approved physical ownership mapping in this document. Every enumerated FK uses SQL Server `ON DELETE NO ACTION`; future EF Core relationship configurations must explicitly use `DeleteBehavior.NoAction`. No enumerated relationship uses cascade, set-null or set-default. Optional FKs remain nullable and retain NO ACTION when populated.

### 8.1 Central customer, cart and online order relationships

| Dependent table / FK | Referenced Central table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `crm.Customers.UserId` | `auth.Users.UserId` | Required, UNIQUE | NO ACTION |
| `crm.CustomerPhoneVerifications.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `crm.CustomerDuplicateResolutions.DuplicateCustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `crm.CustomerDuplicateResolutions.CanonicalCustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `online.Carts.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `online.Carts.SelectedBranchId` | `org.Branches.BranchId` | Optional | NO ACTION |
| `online.CartLines.CartId` | `online.Carts.CartId` | Required | NO ACTION |
| `online.Orders.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `online.Orders.BranchId` | `org.Branches.BranchId` | Required | NO ACTION |
| `online.OrderLines.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `online.OrderStatusHistory.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `online.OrderReservations.OrderId` | `online.Orders.OrderId` | Required, UNIQUE (one reservation per order) | NO ACTION |
| `online.OrderDeliveryDetails.OrderId` | `online.Orders.OrderId` | Required, UNIQUE | NO ACTION |
| `online.OrderDeliveryDetails.DeliveryCityId` | `online.DeliveryCities.DeliveryCityId` | Optional; required by delivery workflow when applicable | NO ACTION |
| `online.OrderDeliveryDetails.DeliveryAreaId` | `online.DeliveryAreas.DeliveryAreaId` | Optional; required by delivery workflow when applicable | NO ACTION |
| `online.OrderDeliveryDetails (DeliveryCityId, DeliveryAreaId)` | `online.DeliveryAreas (DeliveryAreaId, DeliveryCityId)` | Composite; both populated — proves the selected area belongs to the selected city (F-48-02) | NO ACTION |
| `online.DeliveryAreas.DeliveryCityId` | `online.DeliveryCities.DeliveryCityId` | Required | NO ACTION |
| `online.DeliveryFeeRules.DeliveryAreaId` | `online.DeliveryAreas.DeliveryAreaId` | Required | NO ACTION |
| `online.FreeDeliveryRules.DeliveryAreaId` | `online.DeliveryAreas.DeliveryAreaId` | Optional; NULL means all areas | NO ACTION |
| `online.StorePolicies.ApprovedByUserId` | `auth.Users.UserId` | Required; approved Central actor | NO ACTION |

### 8.2 Central cancellation, fulfillment and customer notification relationships

| Dependent table / FK | Referenced Central table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `online.OrderCancellationRequests.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `online.OrderCancellationDecisions.OrderCancellationRequestId` | `online.OrderCancellationRequests.OrderCancellationRequestId` | Required | NO ACTION |
| `online.OrderCancellationDecisionLines.OrderCancellationDecisionId` | `online.OrderCancellationDecisions.OrderCancellationDecisionId` | Required | NO ACTION |
| `online.OrderCancellationDecisionLines.OrderLineId` | `online.OrderLines.OrderLineId` | Required | NO ACTION |
| `fulfillment.FulfillmentTasks.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `fulfillment.FulfillmentTasks.BranchId` | `org.Branches.BranchId` | Required | NO ACTION |
| `fulfillment.FulfillmentTasks (OrderId, BranchId)` | `online.Orders (OrderId, BranchId)` | Composite; proves the task Branch equals the order's assigned Branch (F-48-02) | NO ACTION |
| `fulfillment.DeliveryShiftCoordinators.BranchId` | `org.Branches.BranchId` | Required | NO ACTION |
| `fulfillment.DeliveryShiftCoordinators.CoordinatorEmployeeId` | `org.Employees.EmployeeId` | Required | NO ACTION |
| `fulfillment.DeliveryAssignments.FulfillmentTaskId` | `fulfillment.FulfillmentTasks.FulfillmentTaskId` | Required | NO ACTION |
| `fulfillment.DeliveryAssignments.DeliveryShiftCoordinatorId` | `fulfillment.DeliveryShiftCoordinators.DeliveryShiftCoordinatorId` | Required | NO ACTION |
| `fulfillment.FulfillmentExceptionDecisionLines.FulfillmentExceptionDecisionId` | `fulfillment.FulfillmentExceptionDecisions.FulfillmentExceptionDecisionId` | Required | NO ACTION |
| `fulfillment.FulfillmentExceptionDecisionLines.OrderLineId` | `online.OrderLines.OrderLineId` | Required | NO ACTION |
| `online.OrderNotifications.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `online.OrderNotifications.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `online.OrderNotifications (OrderId, CustomerId)` | `online.Orders (OrderId, CustomerId)` | Composite; proves the notification customer is the order customer (F-48-02) | NO ACTION |
| `online.NotificationDeliveryAttempts.OrderNotificationId` | `online.OrderNotifications.OrderNotificationId` | Required | NO ACTION |

### 8.3 Central loyalty, complaints and exception relationships

| Dependent table / FK | Referenced Central table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `crm.LoyaltyAccounts.CustomerId` | `crm.Customers.CustomerId` | Required, UNIQUE (one account per customer) | NO ACTION |
| `crm.LoyaltyPointLots.EarnTransactionId` | `crm.LoyaltyPointTransactions.LoyaltyPointTransactionId` | Required, UNIQUE | NO ACTION |
| `crm.LoyaltyPointLots.LoyaltyAccountId` | `crm.LoyaltyAccounts.LoyaltyAccountId` | Required | NO ACTION |
| `crm.LoyaltyPointLotAllocations.LoyaltyPointLotId` | `crm.LoyaltyPointLots.LoyaltyPointLotId` | Required | NO ACTION |
| `crm.LoyaltyPointLotAllocations.LoyaltyPointTransactionId` | `crm.LoyaltyPointTransactions.LoyaltyPointTransactionId` | Required | NO ACTION |
| `crm.LoyaltyPointLotAllocations.LoyaltyAccountId` | `crm.LoyaltyAccounts.LoyaltyAccountId` | Required helper column (F-49-02) | NO ACTION |
| `crm.LoyaltyPointLotAllocations (LoyaltyPointLotId, LoyaltyAccountId)` | `crm.LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` | Composite; proves the allocated lot belongs to the same loyalty account (F-49-02) | NO ACTION |
| `crm.LoyaltyPointLotAllocations (LoyaltyPointTransactionId, LoyaltyAccountId)` | `crm.LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` | Composite; proves the consuming transaction belongs to the same loyalty account (F-49-02) | NO ACTION |
| `crm.CustomerComplaints.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `crm.CustomerComplaints.RelatedOrderId` | `online.Orders.OrderId` | Optional | NO ACTION |
| `crm.ComplaintAssignments.CustomerComplaintId` | `crm.CustomerComplaints.CustomerComplaintId` | Required | NO ACTION |
| `crm.ComplaintActions.CustomerComplaintId` | `crm.CustomerComplaints.CustomerComplaintId` | Required | NO ACTION |
| `crm.ComplaintActions.ComplaintAssignmentId` | `crm.ComplaintAssignments.ComplaintAssignmentId` | Optional | NO ACTION |
| `fulfillment.DeliveryDisputes.OrderId` | `online.Orders.OrderId` | Required | NO ACTION |
| `fulfillment.DeliveryDisputes.CustomerId` | `crm.Customers.CustomerId` | Required | NO ACTION |
| `fulfillment.DeliveryDisputes (OrderId, CustomerId)` | `online.Orders (OrderId, CustomerId)` | Composite; proves the dispute customer is the order customer (F-48-02) | NO ACTION |
| `fulfillment.DeliveryDisputeDecisions.DeliveryDisputeId` | `fulfillment.DeliveryDisputes.DeliveryDisputeId` | Required | NO ACTION |
| `fulfillment.PickupNonCollectionCases.OrderId` | `online.Orders.OrderId` | Required, UNIQUE | NO ACTION |
| `fulfillment.PickupNonCollectionCases.PickupRetentionPolicyId` | `fulfillment.PickupRetentionPolicies.PickupRetentionPolicyId` | Required | NO ACTION |
| `fulfillment.PickupNonCollectionDecisions.PickupNonCollectionCaseId` | `fulfillment.PickupNonCollectionCases.PickupNonCollectionCaseId` | Required | NO ACTION |
| `crm.LoyaltyPointTransactions.LoyaltyAccountId` | `crm.LoyaltyAccounts.LoyaltyAccountId` | Required on authoritative Central rows; the Branch durable pending event keeps the Central account GUID as correlation validated at posting (F-49-01) | NO ACTION |
| `crm.CustomerComplaints (RelatedOrderId, CustomerId)` | `online.Orders (OrderId, CustomerId)` | Composite; optional, populated only when `RelatedOrderId` is set — proves the referenced order belongs to the same customer (F-49-03) | NO ACTION |
| `crm.ComplaintActions (ComplaintAssignmentId, CustomerComplaintId)` | `crm.ComplaintAssignments (ComplaintAssignmentId, CustomerComplaintId)` | Composite; optional — proves the assignment belongs to the same complaint (F-49-03) | NO ACTION |
| `crm.LoyaltyProgramRules.ApprovedByUserId`, `crm.CustomerDuplicateResolutions.DecidedByUserId`, `crm.CustomerComplaints.CreatedByUserId`, `crm.ComplaintAssignments.AssignedByUserId`, `crm.ComplaintActions.ActorUserId` | `auth.Users.UserId` | Required typed Central actor FKs (F-49-04) | NO ACTION |
| `crm.ComplaintAssignments.AssignedEmployeeId` | `org.Employees.EmployeeId` | Required (F-49-03/F-49-04) | NO ACTION |

At most one active `ComplaintAssignments` row per complaint is enforced by filtered unique index `UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL` (F-49-03, owner-approved 2026-12-09).

### 8.4 Branch-local fulfillment execution relationships

The Branch database stores operational facts only. Central task, order, order-line, employee, customer and assignment identifiers in Branch execution rows remain correlation GUIDs unless a local FK is explicitly specified below.

| Dependent Branch table / FK | Referenced Branch table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `fulfillment.PickingLines.PickingSessionId` | `fulfillment.PickingSessions.PickingSessionId` | Required | NO ACTION |
| `fulfillment.PickingLineScans.PickingLineId` | `fulfillment.PickingLines.PickingLineId` | Required | NO ACTION |
| `fulfillment.FailedDeliveryReturns.DeliveryAttemptId` | `fulfillment.DeliveryAttempts.DeliveryAttemptId` | Required, UNIQUE | NO ACTION |
| `fulfillment.FailedDeliveryReturnLines.FailedDeliveryReturnId` | `fulfillment.FailedDeliveryReturns.FailedDeliveryReturnId` | Required | NO ACTION |
| `fulfillment.DeliveryReturnInspections.FailedDeliveryReturnLineId` | `fulfillment.FailedDeliveryReturnLines.FailedDeliveryReturnLineId` | Required | NO ACTION |
| `fulfillment.DeliveryReturnInspections.InventoryMovementId` | `inventory.InventoryMovements.InventoryMovementId` | Optional Branch-local FK when goods return to sellable stock; exact Branch PK target (F-48-01) | NO ACTION |
| `fulfillment.DeliveryReturnInspections.InventoryQuarantineId` | `inventory.InventoryQuarantines.InventoryQuarantineId` | Optional Branch-local FK when goods are isolated; exact Branch PK target (F-48-01) | NO ACTION |

The Central synchronized copies of Branch-origin facts use local FKs only for their explicitly persisted same-database parent/child relationships. They do not point back to Branch rows. The Branch `PickingSessions.FulfillmentTaskId/OrderId`, `PickingLines.OrderLineId`, `DeliveryAttempts.OrderId/DeliveryAssignmentId`, `PickupHandovers.FulfillmentTaskId/OrderId`, `FailedDeliveryReturnLines.OrderLineId`, and delivery dispute attempt identifiers are Central correlation GUIDs, not cross-database FKs.

### 8.5 Explicitly unresolved or non-FK references

The source specifications do not authorize inferring the following FKs from column names alone; they remain actor references, correlation GUIDs or logical invariants until the final row-by-row package audit establishes the exact local target and key:

- Generic actor/employee/user identifiers such as CreatedByUserId, DecidedByUserId, AssignedByUserId, AssignedEmployeeId, PickedByEmployeeId, RecordedByEmployeeId, and other audit actor fields, except the explicit Central FK relationships separately listed in TD-14/TD-32A/TD-32D and the enumerated Central CRM/Loyalty actor FKs now defined in §8.3 (F-49-03/F-49-04).
- Branch-side Central OrderId, OrderLineId, FulfillmentTaskId, DeliveryAssignmentId, customer and product identifiers; these are projection/correlation values, never cross-database FKs.
- Central `fulfillment.DeliveryDisputes.DeliveryAttemptId`, which identifies the Branch execution attempt.
- Composite same-Branch / same-order / same-city-area tuple parity for the remaining online/fulfillment rows: resolved on 2026-12-09 — the expressible tuples are composite FKs/alternate keys in §8.1–§8.3 (F-48-02), and the two tuples not expressible by existing rows (`OrderCancellationDecisionLines.OrderLineId` same-order ownership without an `OrderId` column, and `DeliveryAssignments` same-Branch task/coordinator ownership without a `BranchId` column) remain documented atomic Application contracts with negative and concurrency tests; required task existence/type matching remains the atomic task-creation contract (F-48-03). The customer/complaint and complaint-assignment tuples are resolved in §8.3 (F-49-03).

Resolved on 2026-12-09 and removed from this unresolved list: `crm.LoyaltyPointTransactions.LoyaltyAccountId` now has an explicit Central-local NO ACTION FK to `crm.LoyaltyAccounts` with the closed `SourceType` map recorded in TD-22 §7.3 and TD-14 §9 (F-49-01); `fulfillment.DeliveryReturnInspections.InventoryMovementId` and `InventoryQuarantineId` now have optional Branch-local NO ACTION FKs to the exact Branch inventory PKs in §8.4 (F-48-01); the F-48-02 tuple package (Orders `(OrderId, BranchId)`/`(OrderId, CustomerId)` alternate keys, `DeliveryAreas (DeliveryAreaId, DeliveryCityId)` and their composite FKs in §8.1–§8.3) and the F-49-02 `LoyaltyPointLotAllocations.LoyaltyAccountId` same-account package are owner-approved and recorded above. `SourceTransactionId` remains a typed correlation validated atomically in the posting transaction — no universal polymorphic FK.

### 8.6 Retention and implementation boundary

Customer identity resolution, order/payment/fulfillment history, loyalty ledgers/lots/allocations, complaints, delivery disputes, pickup decisions, picking scans and failed-delivery inspection evidence are retained. Corrective actions use audited state transitions, compensating ledger entries, or explicit workflow decisions; they do not physically delete financial or operational history. NO ACTION is the database safeguard and does not replace authorization, idempotency, stock/refund invariants, concurrency control or transaction boundaries.

This closes only the documentation-level delete-action mapping for the enumerated Online / CRM / Fulfillment relationships. It does not prove generated SQL, deployed constraints, EF Core mappings, projection parity or SQL Server integration behavior. Final Central/Branch row-by-row reconciliation and explicit owner sign-off remain open. No EF Core mapping, DbContext, DDL or migration is authorized by this section.

## 16. CRM/loyalty payload format and row-local CHECK contract — 2026-12-08

This section completes the JSON payload contracts and the CRM/Loyalty row-local CHECK names required by TD-48 F-48-05 and TD-49 F-49-05. It changes no column, table, code value or approved business rule.

### 16.1 FreeDeliveryRules.ConditionPayload contract

`online.FreeDeliveryRules.ConditionPayload` is designated JSON; its ISJSON CHECK already exists in §7 (`CK_FreeDeliveryRules_ConditionPayload_IsJson`, unchanged). It is a version-1 JSON object: integer `schemaVersion = 1`, `conditionType` matching the selected `ConditionType` code, and a `condition` object limited to that type's closed allowlist, validated by the strict `free-delivery-rule/v1` Application schema. SQL JSON validity alone does not establish semantic validity. The payload is never executable code, SQL or an arbitrary expression. Maximum size 8,192 bytes.

| Table | Named CHECK | Exact predicate |
|---|---|---|
| `online.FreeDeliveryRules` | `CK_FreeDeliveryRules_ConditionPayload_Size` | `DATALENGTH(ConditionPayload) <= 8192` |

### 16.2 LoyaltyProgramRules payload contract

`crm.LoyaltyProgramRules.EarningRulePayload` and `RedemptionRulePayload` are NOT NULL version-1 JSON objects (integer `schemaVersion = 1` plus the `earning`/`redemption` rule document), validated by the strict `loyalty-earn-rules/v1` and `loyalty-redemption-rules/v1` Application schemas. Maximum size 16,384 bytes each; unknown versions or properties are rejected at ingress. The rule version applied is snapshotted in every loyalty transaction (TD-22 §7.1).

| Table | Named CHECK | Exact predicate |
|---|---|---|
| `crm.LoyaltyProgramRules` | `CK_LoyaltyProgramRules_EarningRulePayload_IsJson` | `ISJSON(EarningRulePayload, OBJECT) = 1` |
| `crm.LoyaltyProgramRules` | `CK_LoyaltyProgramRules_EarningRulePayload_Size` | `DATALENGTH(EarningRulePayload) <= 16384` |
| `crm.LoyaltyProgramRules` | `CK_LoyaltyProgramRules_RedemptionRulePayload_IsJson` | `ISJSON(RedemptionRulePayload, OBJECT) = 1` |
| `crm.LoyaltyProgramRules` | `CK_LoyaltyProgramRules_RedemptionRulePayload_Size` | `DATALENGTH(RedemptionRulePayload) <= 16384` |

### 16.3 CRM/Loyalty row-local CHECK constraints

| Owning database | Required named CHECK | Exact predicate |
|---|---|---|
| Central | `CK_CustomerPhoneVerifications_AttemptCount_NonNegative` | `AttemptCount >= 0` |
| Central | `CK_CustomerPhoneVerifications_ExpiryPeriod_Valid` | `ExpiresAtUtc > IssuedAtUtc` |
| Central | `CK_LoyaltyProgramRules_PointsValidityDays_Positive` | `PointsValidityDays > 0` |
| Central | `CK_LoyaltyProgramRules_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central | `CK_LoyaltyPointLots_EarnedPoints_Positive` | `EarnedPoints > 0` |
| Central | `CK_LoyaltyPointLots_RemainingPoints_Bounded` | `RemainingPoints >= 0 AND RemainingPoints <= EarnedPoints` |
| Central | `CK_LoyaltyPointLots_ExpiryPeriod_Valid` | `ExpiresAtUtc > EarnedAtUtc` |
| Central | `CK_LoyaltyPointLotAllocations_AllocatedPoints_Positive` | `AllocatedPoints > 0` |
| Central | `CK_ComplaintAssignments_UnassignedAfterAssigned` | `UnassignedAtUtc IS NULL OR UnassignedAtUtc > AssignedAtUtc` |
| Central | `CK_CustomerDuplicateResolutions_DifferentCustomers` | `DuplicateCustomerId <> CanonicalCustomerId` |

### 16.4 Validation boundary

The row-local CHECKs above enforce only the single-row predicates listed. Duplicate-resolution merge-cycle prevention and one-canonical-target, point allocation/expiry totals, one-active-assignment rules and payload semantic validity remain Application/transaction and concurrency contracts. **SQL Server 2025 evidence:** F-49-05 row-local CRM/Loyalty CHECKs and rule-payload contracts were verified in PR #295 (positive/negative cases, 16,384-byte boundary, enabled/trusted metadata). The cross-row invariants remain runtime gates; this evidence is isolated contract DDL, not production deployment or migration proof.

## 17. Online/Fulfillment row-local CHECK declarations — 2026-12-08

This section assigns deterministic `CK_{Table}_{Rule}` names (TD-26 §2) to the remaining Online/Fulfillment row-local predicates listed in TD-22 and required by TD-48 F-48-04, closing that finding at design level. Each named CHECK applies to the single owning database that persists the table.

### 17.1 Central Online row-local CHECK constraints

| Physical scope | Required named CHECK | Exact predicate |
|---|---|---|
| Central | `CK_CartLines_Quantity_Positive` | `Quantity > 0` |
| Central | `CK_DeliveryFeeRules_FeeAmount_NonNegative` | `FeeAmount >= 0` |
| Central | `CK_DeliveryFeeRules_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central | `CK_FreeDeliveryRules_EffectivePeriod_Valid` | `EffectiveToUtc > EffectiveFromUtc` |
| Central | `CK_StorePolicies_MinimumOrderAmount_NonNegative` | `MinimumOrderAmount >= 0` |
| Central | `CK_NotificationDeliveryAttempts_AttemptNumber_Positive` | `AttemptNumber > 0` |
| Central | `CK_PickupRetentionPolicies_RetentionDurationValue_Positive` | `RetentionDurationValue > 0` |

`DeliveryFeeRules.EffectiveToUtc` is nullable (absent end = open-ended), so its period CHECK treats NULL as valid; `FreeDeliveryRules.EffectiveFromUtc` and `EffectiveToUtc` are both NOT NULL, so its predicate is a direct comparison. Both period CHECKs validate only the row's own timestamps.

### 17.2 Branch Fulfillment row-local CHECK constraints

| Physical scope | Required named CHECK | Exact predicate |
|---|---|---|
| Branch | `CK_PickingLines_PickedQuantity_Bounded` | `PickedQuantity >= 0 AND PickedQuantity <= OrderedQuantity` |
| Branch | `CK_PickingLineScans_ScannedBarcode_NotEmpty` | `LEN(LTRIM(RTRIM(ScannedBarcode))) > 0` |
| Branch | `CK_FailedDeliveryReturnLines_ReturnedQuantity_Positive` | `ReturnedQuantity > 0` |

The `CK_PickingLines_PickedQuantity_Bounded` upper bound was confirmed by the owner on 2026-12-08: a picked quantity may never exceed the ordered quantity on the same line. Shortage/overage resolution, `LineStatus` transitions and exception reporting remain Application/transaction contracts; no weight tolerance or over-pick allowance is introduced.

### 17.3 Validation boundary

CartLine unit-precision validation against the referenced ProductUnit, DeliveryFeeRules effective-period overlap rejection, FreeDeliveryRules `ConditionPayload` semantic validity, notification attempt ordering, one-active-assignment and cumulative returned-quantity inspection coverage remain Application/transaction contracts; a row-local CHECK cannot inspect another row. `fulfillment.DeliveryReturnInspections` has no inspected-quantity column, so F-48-04's inspected-quantity predicate maps to the already named POS constraint `CK_SalesReturnInspections_InspectedQuantity_Positive` (TD-32G §20) with full returned-quantity coverage enforced transactionally. **SQL Server 2025 evidence:** F-48-04's ten named Online/Fulfillment row-local CHECKs were verified in PR #295; F-48-05's `ConditionPayload` JSON OBJECT/8 KiB contract was also verified in PR #295 (exact boundary, malformed/oversize rejection, enabled/trusted metadata). Returned-quantity totals and the other cross-row invariants remain Application/transaction gates. These are isolated contract tests, not production DDL or migration proof.
