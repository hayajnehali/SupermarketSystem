# TD-36 — Numeric Code Physical Parity and SQL Server 2025 Test Plan

**Status:** Implementation test contract for the TD-34 Section 16 catalogue slice; not DDL or migration approval  
**Date:** 2026-12-02  
**Depends on:** TD-15, TD-17, TD-22, TD-32A, TD-32C, TD-32D, TD-32I and TD-34

## 1. Purpose and scope

This document defines how the newly closed TD-34 Section 16 code catalogues are verified against their physical SQL Server representation. It covers exact code allowlists, named CHECK constraints, Central/Branch projection parity, and SQL Server 2025 integration acceptance.

This is a test contract only. It does not create EF Core configurations, DbContexts, DDL, migrations or runtime code. Existing Branch physical-schema approval and final Central/Branch reconciliation gates remain in force.

## 2. Physical code contract under test

| Family | Physical table and column | Allowed values | Database |
|---|---|---|---|
| RegisteredDeviceType | `org.RegisteredDevices.DeviceType` | 1,2,3,4,5 | Central |
| RegisteredDeviceStatus | `org.RegisteredDevices.Status` | 1,2,3,4 | Central |
| RegisteredDeviceType | `org.BranchAccessSnapshotDevices.DeviceType` | 1,2,3,4,5 | Branch projection |
| RegisteredDeviceStatus | `org.BranchAccessSnapshotDevices.DeviceStatus` | 1,2,3,4 | Branch projection |
| SupplierPaymentMethod | `procurement.SupplierPayments.PaymentMethod` | 1,2,3,4,5 | Central |
| SupplierReturnReason | `procurement.SupplierReturnLines.ReturnReason` | 1,2,3,4,5,6,7 | Branch authority and Central synchronized copy |
| DeliveryConditionType | `online.FreeDeliveryRules.ConditionType` | 1,2,3,4 | Central |
| FulfillmentExceptionDecision | `fulfillment.FulfillmentExceptionDecisions.Decision` | 1,2 | Central |
| FulfillmentExceptionApprovedOutcome | `fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome` | 1,2 | Central |
| OrderNotificationType | `online.OrderNotifications.NotificationType` | 1,2,3,4,5,6,7 | Central |
| ComplaintCategory | `crm.CustomerComplaints.ComplaintCategory` | 1,2,3,4,5,6,7 | Central |
| PickupNonCollectionDecision | `fulfillment.PickupNonCollectionDecisions.Decision` | 1,2,3 | Central |
| PickupNonCollectionProductDisposition | `fulfillment.PickupNonCollectionDecisions.ProductDisposition` | 1,2,3,4 | Central |

The corresponding named CHECK constraints and predicates are authoritative in TD-32A, TD-32C, TD-32D and TD-32I. Constraint names are database-local and may therefore be repeated for matching Branch/Central copies.

## 3. Required SQL Server 2025 integration tests

### 3.1 Allowlist acceptance and rejection

For every physical code column in Section 2:

1. Insert/update one row for every allowed value; every allowed value must persist.
2. Attempt values outside the allowlist, including 0, the first value above the maximum, and 255; SQL Server must reject each write with a CHECK violation.
3. Verify the column is NOT NULL wherever the logical contract marks it required.
4. Verify no value has been silently remapped, defaulted or normalized by EF conversion or application mapping.
5. Verify every expected named constraint exists and is enabled and trusted.

For every expected constraint, query `sys.check_constraints` joined to `sys.objects` and assert `is_disabled = 0` and `is_not_trusted = 0`. Tests must run against SQL Server 2025, not EF Core InMemory.

### 3.2 Supplier payment special rule

- PaymentMethod values 1–4 persist with ExternalReference null or populated.
- PaymentMethod=5 persists only with a non-empty, non-whitespace ExternalReference.
- PaymentMethod=5 with NULL, empty or whitespace-only ExternalReference (including ordinary spaces, tab, line-feed, carriage-return and non-breaking-space) is rejected by `CK_SupplierPayments_PaymentMethod_OtherRequiresReference`; the Application Layer also rejects other Unicode whitespace.
- PaymentStatus accepts exactly 1–5 and rejects all other byte values.

### 3.3 Supplier return reason special rule

Run the same cases against the Branch-authoritative table and the Central synchronized copy:

- ReturnReason 1–6 requires ReturnReasonDetails to be NULL.
- ReturnReason=7 requires non-empty ReturnReasonDetails.
- ReturnReason=7 with NULL, empty or whitespace-only details (including ordinary spaces, tab, line-feed, carriage-return and non-breaking-space) is rejected; the Application Layer also rejects other Unicode whitespace.
- ReturnReason 1–6 with a non-NULL details value is rejected.
- Synchronization preserves ReturnReason and ReturnReasonDetails byte-for-byte/text-for-text; no Central reinterpretation is permitted.

### 3.4 Delivery condition payload

- ConditionType accepts exactly 1–4.
- ConditionPayload must be valid JSON under `CK_FreeDeliveryRules_ConditionPayload_IsJson`.
- A valid JSON payload with a shape inconsistent with ConditionType must be rejected by the Application validation/integration test; ISJSON alone is not semantic validation.
- Unknown ConditionType and executable/arbitrary expression payloads are rejected.

### 3.5 Central-to-Branch device projection

- Publish each allowed RegisteredDeviceType and RegisteredDeviceStatus combination.
- Verify Branch snapshot application preserves the exact numeric code and meaning from Central.
- Unknown type/status values must reject the snapshot before activation.
- A rejected snapshot must not replace the currently active snapshot.
- The Branch database must independently reject invalid DeviceType/DeviceStatus values through its own CHECK constraints.

### 3.6 Independent lifecycle families

- Fulfillment exception header Decision accepts only 1–2; line ApprovedOutcome accepts only 1–2. Verify no implicit product substitution is introduced.
- OrderNotifications.NotificationType accepts only 1–7. Verify payment/refund/dispute changes do not create or reinterpret order-lifecycle notification codes.
- CustomerComplaints.ComplaintCategory accepts only 1–7; category 7 is accompanied by the required Description already present in the schema.
- PickupNonCollectionDecisions.Decision accepts only 1–3; ProductDisposition accepts only 1–4. Verify a decision write alone does not mutate Branch stock or inventory disposition.

## 4. Domain parity gate

The current repository does not yet contain Central Domain modules for Organization/Access, Procurement, Online Commerce, CRM or Fulfillment. Do not add detached enums to unrelated modules simply to satisfy a registry checklist.

When each owning Domain module is introduced:

1. Add its enum within that module's owning namespace.
2. Assign the exact TD-34 numeric values explicitly; never rely on implicit declaration order.
3. Reject undefined byte values at the Application/API boundary.
4. Add unit tests covering every declared numeric value and at least one undefined value.
5. Add explicit persistence conversion tests once EF mappings exist.
6. Keep Branch device snapshot projection values source-compatible with the Central registered-device contract.

No corresponding Domain enum is considered implemented merely because a numeric catalogue exists in documentation.

## 5. Parity completion checklist

A code family is marked physically complete only when all applicable items are evidenced:

- [ ] Exact authoritative table/column confirmed against the latest physical schema.
- [ ] Named SQL CHECK exists with the exact allowlist.
- [ ] CHECK is enabled and trusted in SQL Server 2025.
- [ ] Domain enum exists in the owning module, if Domain logic consumes the code.
- [ ] Undefined values are rejected at the application boundary.
- [ ] Central/Branch projection parity test passes where a projection exists.
- [ ] SQL Server 2025 integration tests pass for accepted and rejected values.
- [ ] No DDL/migration is introduced before the full schema package gate.

## 6. Explicit non-goals and gates

This document does not close the entire TD-34 registry. It covers only the Section 16 catalogues and the related RegisteredDeviceStatus projection. Other code families still require the same table/column/constraint/Domain/test audit.

It does not approve or start BranchDbContext, Branch EF persistence, SQL migrations or deployment. Those remain blocked until every Branch physical schema group and the final Central/Branch reconciliation are approved. Offline credential-verifier security design remains a separate gate.


## 7. Existing Domain enum parity tests

The existing Branch Domain and Central Product Catalog enums audited in TD-34 Section 18 must be covered by explicit value tests. Assert the exact name-to-byte mapping for ProductStatus, ProductUnitKind, WarehouseLocationType, InventoryBatchStatus, InventoryMovementType, StockReservationStatus, StockReservationReleaseReason, CashierShiftStatus, CashDrawerTransactionType, SuspendedSaleStatus, SalesInvoiceStatus, SalesReturnStatus, PaymentTransactionStatus, PaymentSourceType and PaymentConfirmationSource.

The Branch `PaymentSourceType` and `PaymentConfirmationSource` tests must assert only their Branch subsets (PosInvoice=1 and CashierRecorded=1). They must not be expanded to Central-only values. Central payment integration tests separately assert SourceType POSInvoice=1 / OnlineOrder=2 and ConfirmationSource CashierRecorded=1 / CentralProviderVerified=2. The two database schemas must reject unsupported values according to their own authority.

For nullable `StockReservationReleaseReason`, assert NULL is accepted while each defined member is accepted and undefined non-null bytes are rejected. For every non-nullable enum-backed physical field, assert all approved values persist and undefined values violate the corresponding named SQL CHECK. These tests run against SQL Server 2025 after the constraints are implemented; unit tests of enum declarations do not replace database tests.


## 9. TD-22 SQL Server 2025 code parity tests

For every TD-22 column with a named CHECK in TD-32I Sections 7 and 15:

1. Insert every allowed numeric value and verify persistence; attempt 0, the first value above the maximum and 255 and verify the named CHECK rejects them.
2. Verify nullable OrderStatusHistory.PreviousStatus, OrderReservations.ReleaseReason, ComplaintActions.PreviousStatus and ComplaintActions.NewStatus accept NULL but reject every undefined non-null byte.
3. Verify OrderStatusHistory.NewStatus is required and restricted to the OrderStatus allowlist.
4. Verify Branch assigned-order/task projections preserve Central SourceType, FulfillmentType, OrderStatus, TaskType and TaskStatus without remapping. Reject unknown codes before advancing the projection version.
5. Verify LoyaltyPointTransactions event codes are preserved in Branch durable offline-POS events and Central authoritative transactions; no Branch event may alter Central-owned LoyaltyPointLots or allocation rows directly.
6. Verify Branch picking scans, line status, session status, delivery attempts, pickup handovers, failed-delivery returns and return inspections accept only their own code families.
7. Verify Central complaint status/action history, delivery disputes/decisions and pickup-retention cases accept only their own allowlists.
8. Verify OrderCancellationDecisionLines.ProductDisposition and PickupNonCollectionDecisions.ProductDisposition use separate named constraints and their separate code vocabularies.
9. Verify DeliveryReturnInspections.InspectionOutcome is not cast to SalesReturnInspections.InspectionOutcome or a ProductDisposition.
10. Verify `CK_DeliveryAttempts_AttemptNumber_OnlyOne` rejects AttemptNumber values other than 1.

The tests must execute against SQL Server 2025. Check constraints must be enabled and trusted. Enum reflection, Application validation and EF Core InMemory tests are not substitutes for SQL enforcement.
