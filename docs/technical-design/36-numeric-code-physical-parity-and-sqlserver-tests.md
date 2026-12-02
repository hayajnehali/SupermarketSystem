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

This test contract now covers the Section 16 catalogues, TD-20/TD-21 POS and payment codes, TD-22 customer/commerce/fulfillment codes, the existing Branch Domain enum declarations, and the TD-18/TD-32L/TD-32M inventory governance and projection code families. Section 3 supplies the common SQL Server positive/negative CHECK test pattern for every named constraint in TD-34 Section 6; Sections 3 and 7–10 add the domain-specific lifecycle, projection and conditional-invariant scenarios. This is an acceptance-test plan, not evidence that the tests have executed or that the constraints have been deployed.

It does not approve or start BranchDbContext, Branch EF persistence, SQL migrations or deployment. Those remain blocked until every Branch physical schema group and the final Central/Branch reconciliation are approved. Offline credential-verifier security design remains a separate gate.


## 7. Existing Domain enum parity tests

The existing Branch Domain and Central Product Catalog enums audited in TD-34 Section 18 must be covered by explicit value tests. Assert the exact name-to-byte mapping for all 19 existing Domain enums: ProductStatus, ProductUnitKind, WarehouseLocationType, InventoryBatchStatus, InventoryMovementType, StockReservationStatus, StockReservationReleaseReason, CashierShiftStatus, CashDrawerTransactionType, SuspendedSaleStatus, SalesInvoiceStatus, SalesReturnStatus, PaymentTransactionStatus, PaymentSourceType, PaymentConfirmationSource, SalePaymentAllocationStatus, InventoryQuarantineReason, InventoryQuarantineStatus and InventoryDisposalRequestStatus.

The Branch `PaymentSourceType` and `PaymentConfirmationSource` tests must assert only their Branch subsets (PosInvoice=1 and CashierRecorded=1). They must not be expanded to Central-only values. Central payment integration tests separately assert SourceType POSInvoice=1 / OnlineOrder=2 and ConfirmationSource CashierRecorded=1 / CentralProviderVerified=2. The two database schemas must reject unsupported values according to their own authority.

For nullable `StockReservationReleaseReason`, assert NULL is accepted while each defined member is accepted and undefined non-null bytes are rejected. For every non-nullable enum-backed physical field, assert all approved values persist and undefined values violate the corresponding named SQL CHECK. These tests run against SQL Server 2025 after the constraints are implemented; unit tests of enum declarations do not replace database tests.


### 7.1 Branch access snapshot permission result

For Branch `org.BranchAccessSnapshotPermissions.Effect`, test that `Granted=1` and `Denied=2` are accepted by `CK_BranchAccessSnapshotPermissions_Effect_Code`, while 0 and every undefined byte value are rejected. Verify that the active snapshot contains no row for a permission that is denied by default, and that an absent permission row never becomes an implicit grant. Keep this separate from Central `EmployeePermissionGrants.Effect`, where `Grant=1` and `Revoke=2` describe change operations.



The four additional enums discovered in the source audit must also be included in reflection/value tests: `SalePaymentAllocationStatus` (Pending=1, Confirmed=2, Failed=3, Reversed=4), `InventoryQuarantineReason` (Damaged=1, Expired=2, NearExpiryHold=3, Other=4), `InventoryQuarantineStatus` (Active=1, ReleasedToSellable=2, DisposalRequested=3, Disposed=4) and `InventoryDisposalRequestStatus` (Submitted=1, UnderReview=2, Approved=3, Rejected=4). For each, test every defined value and undefined byte rejection at the application boundary; SQL Server 2025 allowlist tests are required for its mapped physical column. The `Other` quarantine reason additionally requires a non-empty description, which is an Application/Domain invariant separate from the numeric CHECK.

## 8. TD-20 POS and TD-21 payment code tests

### 8.1 POS sales, cancellation and returns

For each TD-20 code column with a named CHECK in TD-32G:

- Insert every approved SalesInvoiceLineAttributeSnapshots.ValueType (1–4), DiscountSourceType (1–3), SalePaymentAllocationStatus (1–4), InvoicePrintType (1–2), InvoiceCancellationRequestStatus (1–3), InvoiceCancellationDecision (1–2), SalesReturnInspectionOutcome (1–3), SalesReturnDispositionType (1–3), SalesReturnExceptionDecision (1–2) and RefundExecutions.SourceType (1–2); verify persistence. For ValueType, also prove the typed-value group CHECK accepts exactly one matching logical value group.
- Attempt zero and every out-of-set byte value; verify the exact named CHECK rejects the write in each owning database copy.
- For nullable SalesInvoiceLines.WeightSource, verify NULL, Scale=1 and Manual=2 are accepted; undefined bytes are rejected.
- Verify `CK_SalesInvoiceLines_ManualWeightActor_Consistency`: ManualWeightEnteredByEmployeeId is required exactly when WeightSource=Manual=2 and must be NULL for NULL/Scale. This is a separate actor/weight invariant from the code allowlist.
- Verify Central synchronized history preserves Branch-owned DiscountSourceType, AllocationStatus, InspectionOutcome, DispositionType and WeightSource without remapping. InvoicePrintRecords remains Branch-only; cancellation decisions and return exception decisions remain Central-only.

### 8.2 Provider, payment and reconciliation codes

- Verify PaymentProviderStatus accepts 1–3; PaymentMethodType and PaymentIntegrationMode accept 1–2.
- Verify PaymentProviderAccounts.Environment and PaymentProviderConfigurations.Environment accept only Sandbox=1 / Production=2, and the composite FK rejects a configuration whose Environment differs from its owning account.
- Verify PaymentAttemptStatus and PaymentProviderEventProcessingStatus each accept 1–5.
- Verify Refunds.SourceType accepts 1–3 and RefundStatus accepts 1–7 in each authority/copy that stores the record.
- Verify RefundMethodExceptionRequests.RequestStatus accepts 1–3 in Branch origin and Central review copy; RefundMethodExceptionDecisions.Decision accepts 1–2 in Central.
- Verify PaymentReconciliations.ReconciliationStatus accepts 1–6; PaymentReconciliationLines.MatchStatus accepts 1–5 and ResolutionStatus accepts 1–3.
- Verify Branch PaymentMethods projections preserve MethodType and IntegrationMode values and do not receive provider secrets or provider-operation authority.
- Keep PaymentTransactionStatus, Branch SourceType and Branch ConfirmationSource tests from Sections 3 and 7; Central source/confirmation allowlists remain wider only where the Central catalogue owns those values.
- Do not add tests or implementation for RefundAttempts.AttemptStatus in the current customer cash-refund scope; RefundAttempts remains reserved.

### 8.3 SQL enforcement status

The above are acceptance criteria for future SQL Server 2025 integration tests. The named constraints are design-specified in TD-32G/TD-32H, not implemented migrations. A test passing against EF Core InMemory or enum reflection does not prove SQL enforcement.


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



## 10. TD-18, TD-32L and TD-32M inventory governance code tests

For each code column mapped in TD-32L Sections 17–18 and TD-32M Sections 12–13, run positive tests for every allowed member and negative tests for 0, the first value above the maximum and 255. Assert rejection by the exact named CHECK in every owning database copy.

### 10.1 Stocktake and variance

- StocktakeType accepts 1–3; StocktakeStatus accepts 1–8; StocktakeFreezeAcknowledgementStatus accepts 1–4; StocktakeAssignmentStatus accepts 1–3.
- VarianceReasonCode accepts NULL or 1–7; VarianceCaseStatus accepts 1–4; VarianceDecision accepts 1–2; StocktakeSessionEventType accepts 1–5.
- Verify StocktakeStatus and StocktakeFreezeAcknowledgementStatus are separate lifecycles. A freeze acknowledgement must not be written as a StocktakeStatus.
- Verify VarianceReasonCode, VarianceCaseStatus and VarianceDecision are separate fields and code families.
- Verify StocktakeLines.CountSequence remains exactly 1 and StocktakeRecounts.RecountSequence begins at 2; these are sequence invariants, not extensible enum catalogues.

### 10.2 Transfers and Branch-originated facts

- StockTransferStatus accepts 1–8; StockTransferEventType accepts 1–9.
- StockTransferBranchRole accepts 1–2 and StockTransferBranchEventType accepts 1–3.
- Verify BranchRole identifies Source versus Destination and is never interpreted as a transfer status or event type.
- Verify Branch-originated transfer facts preserve their source BranchId, source record identity and exact event/role codes in Central.
- Unknown codes must reject the projection before advancing the source version; a failed projection must not partially apply transfer children or balances.

### 10.3 Quarantine, disposal, expiry and stock increase

- InventoryQuarantines.QuarantineReason and QuarantineStatus each accept 1–4.
- InventoryDisposalRequests.RequestStatus accepts 1–4; InventoryDisposalDecisions.Decision accepts 1–2.
- StockIncreaseRequests.RequestStatus accepts 1–6; StockIncreaseRequestDecisions.Decision accepts 1–3.
- ExpiryAlertPolicies.AlertImportance accepts 1–5 and uses the same AlertImportance family as alerts.AlertDefinitions.Importance and AlertEvents.ImportanceSnapshot. It must not be mapped to SecuritySeverity.
- Verify quarantine does not itself remove stock from the ledger or imply physical disposal. Disposal requires its separate Central decision and Branch execution facts.
- Verify a StockIncreaseRequest decision does not itself create stock, a purchase order or a receipt.
- Verify Branch-originated quarantine/disposal/stock-increase facts retain source identity and cannot be replayed into duplicate inventory effects.

### 10.4 Variance allocation and immutable snapshots

- StocktakeVarianceDecisionAllocations.AllocationType accepts 1–3.
- CostBasisCode accepts NULL or 1–3; SupplierEvidence=1, TransferEvidence=2, CentralApprovedValuation=3.
- Verify CK_StocktakeVarianceDecisionAllocations_CostBasisCode_RequiredForNewAdjustmentBatch: AllocationType=3 requires a non-NULL CostBasisCode; AllocationType 1 or 2 does not acquire an invented cost basis.
- StocktakeScopeLineBatchSnapshots.BatchStatusSnapshot accepts 1–5 and preserves the original Branch batch status at the freeze boundary. It must not be recomputed from the batch's current status later.
- Verify AllocationType and CostBasisCode are separate contracts; neither code alone authorizes a stock movement. Central decision and Branch execution remain mandatory.

All cases run against SQL Server 2025. Assert each CHECK is enabled and trusted in sys.check_constraints. EF Core InMemory and enum reflection are not substitutes for physical database enforcement.

