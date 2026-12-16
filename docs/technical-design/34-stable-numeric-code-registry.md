# TD-34 — Stable Numeric Code Registry (Audit Draft)

**Status:** Owner-approved numeric registry for the explicitly approved families recorded below. Approval establishes stable code values only; it does not authorize DDL, Domain changes, persistence or migrations.

## 1. Rules

1. Persisted numeric codes are stable contract values. Never renumber or reuse an assigned value.
2. A symbolic label in a schema table is not a numeric assignment.
3. Never infer values from alphabetical order, UI order, declaration order or an unrelated enum.
4. Every persisted code field ultimately needs an owning table/column, catalogue, matching Domain representation where applicable, named SQL CHECK constraint and parity tests.
5. Domain enums and SQL CHECK constraints must accept the same set and reject unknown values.
6. A tinyint sequence/count/attempt field is not an enum.
7. Cross-database projections preserve the source code meaning; they do not silently define another catalogue.
8. SupplierPaymentMethod, SupplierReturnLines.ReturnReason and Branch DeviceType are owner-approved in Section 16. Branch DeviceStatus is owner-approved in Section 15. Branch `org.BranchAccessSnapshotPermissions.Effect` is a separate final-result catalogue approved in Section 21; it must not reuse Central `EmployeePermissionGrantEffect`.

## 2. Numeric assignments already explicit in approved sources

These are recorded from existing sources, not newly assigned here. `org.BranchAccessSnapshotEmployees.EmploymentStatus` reuses EmployeeStatus. The Branch snapshot permission result is separately owner-approved in Section 21.

| Code family / logical field | Existing values | Source |
|---|---|---|
| Identity AccountType | Employee=1, Customer=2 | TD-32A |
| Identity Result | Success=1, Failure=2, LockedOut=3 | TD-32A |
| BranchStatus | Active=1, Suspended=2 | TD-15 / TD-32A |
| EmployeeStatus | Active=1, Suspended=2, Ended=3 | TD-15 / TD-32A |
| EmployeePermissionGrantEffect | Grant=1, Revoke=2 | TD-15 / TD-32A |
| BranchAccessSnapshotPermissionEffect | Granted=1, Denied=2 | TD-15 / TD-32D; owner-approved Section 21 |
| Refresh-token RevocationReason | Logout=1, PasswordChanged=2, AccountDisabled=3, SecurityAction=4, Rotation=5 | TD-32A |
| ProductStatus | Draft=1, Active=2, Inactive=3 | Domain; TD-32B |
| ProductUnitKind | Piece=1, Weight=2, Volume=3, Length=4, Package=5 | Domain; TD-32B |
| Product attribute ValueType | Text=1, Number=2, Boolean=3, Date=4 | TD-32B |
| SupplierStatus | Pending=1, Approved=2, Suspended=3 | TD-32C |
| Procurement PaymentStatus | Draft=1, Approved=2, Executed=3, Failed=4, Reversed=5 | TD-32C |
| Pricing Operator | Equals=1, In=2, GreaterThan=3, GreaterOrEqual=4, LessThan=5, LessOrEqual=6, Between=7 | TD-32F |
| Pricing LogicalOperator | AND=1, OR=2 | TD-32F |
| Promotion QuotaStatus | Pending=1, Active=2, Exhausted=3, Revoked=4, Expired=5 | TD-32F |
| POS ShiftStatus | Open=1, Closing=2, Closed=3 | TD-20; Domain |
| CashDrawer TransactionType | OpeningFloat=1, CashSale=2, CashRefund=3, CashIn=4, CashOut=5, ApprovedAdjustment=6 | TD-20; Domain |
| SuspendedStatus | Suspended=1, Resumed=2, Cancelled=3 | TD-20; Domain |
| Sales InvoiceStatus | Draft=1, Completed=2, Cancelled=3 | TD-20; Domain |
| SalesReturnStatus | Requested=1, PendingInspection=2, Inspected=3, DispositionPending=4, Completed=5, Rejected=6 | TD-20; Domain |
| Refund SourceType | POSRefund=1, OnlineOrderRefund=2 | TD-32G |
| Payment TransactionStatus | Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5 | TD-21; Domain |
| Provider Environment | Sandbox=1, Production=2 | TD-32H |
| Inventory LocationType | SalesFloor=1, Backroom=2, Refrigerator=3, Other=4 | TD-18; TD-32L; Domain |
| Inventory BatchStatus | Active=1, Quarantined=2, Expired=3, Depleted=4, Closed=5 | TD-18; TD-32L; Domain |
| Inventory MovementType | Receipt=1, SaleIssue=2, SaleReturn=3, LocationTransfer=4, BranchTransferOut=5, BranchTransferIn=6, Quarantine=7, Disposal=8, StocktakeAdjustment=9, ManualAdjustment=10, Reversal=11, QuarantineRelease=12 | TD-18; TD-32L/32M; Domain |
| StockReservationStatus | Pending=1, Accepted=2, Released=3, Consumed=4, Rejected=5, Expired=6 | TD-18; TD-32L; Domain |
| StockReservation ReleaseReason | OrderCancelled=1, PaymentExpired=2, FulfillmentComplete=3, CentralCommand=4 | Domain; TD-32L |
| StocktakeType | Full=1, Partial=2, Surprise=3 | TD-32L |
| StocktakeStatus | Draft=1, Freezing=2, Counting=3, Recount=4, Investigation=5, AwaitingClosure=6, Closed=7, Cancelled=8 | TD-32L |
| StocktakeFreezeAcknowledgementStatus | Pending=1, Frozen=2, Failed=3, Released=4 | TD-32L |
| StocktakeAssignmentStatus | Active=1, Completed=2, Revoked=3 | TD-32L |
| VarianceReasonCode | Damage=1, Expiry=2, TheftOrLoss=3, ReceivingError=4, SaleError=5, TransferError=6, Other=7 | TD-32L |
| VarianceCaseStatus | Open=1, UnderInvestigation=2, AwaitingDecision=3, Resolved=4 | TD-32L |
| VarianceDecision | ApproveAdjustment=1, RejectAdjustment=2 | TD-32L |
| StocktakeSessionEventType | Started=1, Cancelled=2, Closed=3, FreezeRequested=4, FreezeReleased=5 | TD-32L |
| TransferStatus | Requested=1, Approved=2, Rejected=3, Dispatched=4, PartiallyReceived=5, Received=6, DifferenceReview=7, Closed=8 | TD-32L |
| StockTransferEventType | Requested=1, Approved=2, Rejected=3, DispatchAuthorized=4, Dispatched=5, ReceiptAuthorized=6, Received=7, DifferenceRecorded=8, Closed=9 | TD-32L |
| StockTransferBranchRole | Source=1, Destination=2 | TD-32L |
| StockTransferBranchEventType | DispatchApplied=1, ReceiptApplied=2, DifferenceObserved=3 | TD-32E / TD-32L |
| StockIncreaseRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4, Cancelled=5, Closed=6 | TD-32L |
| StockIncreaseRequestDecision | Approve=1, Reject=2, Adjust=3 | TD-32L |
| AllocationType | DecreaseExistingBatch=1, IncreaseExistingBatch=2, IncreaseNewAdjustmentBatch=3 | TD-32M |
| CostBasisCode | SupplierEvidence=1, TransferEvidence=2, CentralApprovedValuation=3 | TD-32M |
| QuarantineReason | Damaged=1, Expired=2, NearExpiryHold=3, Other=4 | TD-32L; Section 20 |
| QuarantineStatus | Active=1, ReleasedToSellable=2, DisposalRequested=3, Disposed=4 | TD-32L; Section 20 |
| InventoryDisposalRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4 | TD-32L; Section 20 |
| InventoryDisposalDecision | Approve=1, Reject=2 | TD-32L; Section 20 |
| RegisteredDeviceStatus | Pending=1, Active=2, Suspended=3, Revoked=4 | TD-15; Section 15 |

**Scoping cautions**
- Branch PaymentSourceType currently contains PosInvoice=1 only. TD-21 separately names POSInvoice/OnlineOrder for payment transactions. Do not assume these are the same enum owner or a complete catalogue.
- Branch PaymentConfirmationSource currently contains CashierRecorded=1 only. TD-21 also names CentralProviderVerified. Resolve bounded-context ownership before changing Domain.
- TD-32L assigns numeric values to many inventory concepts that TD-18 leaves symbolic. Those mappings must be reflected consistently in Branch Domain and Central projections where the same contract is used.
- TD-32L/32M preserve MovementType 1–11 and add QuarantineRelease=12.

## 3. Remaining symbolic tinyint fields and catalogue blockers

Numeric assignments for complete TD-17 through TD-23 catalogues are owner-approved in Sections 8–16, subject to the ownership safeguards recorded there. The TD-15, TD-17 and TD-22 catalogues previously listed as incomplete are now closed in Section 16. The remaining items in this section are ownership/projection cautions or non-enum counters:

- **TD-17:** `SupplierPaymentMethod` and `SupplierReturnLines.ReturnReason` are assigned in Section 16.
- **TD-22:** `DeliveryConditionType`, `NotificationType`, `ComplaintCategory`, `FulfillmentExceptionDecisions.Decision`, `FulfillmentExceptionDecisionLines.ApprovedOutcome`, and `PickupNonCollectionDecisions.Decision` are assigned in Section 16.
- **TD-15:** `DeviceType` is assigned in Section 16; it remains distinct from the TD-23 `AssetType` family.
- **TD-21 Branch boundary:** Central `PaymentTransactionSourceType` and `PaymentConfirmationSource` have approved numeric catalogues in Section 12. The Branch Domain enums remain Branch-scoped subsets; do not silently widen or reuse them. Any synchronized projection must explicitly preserve the source contract and document the mapping.
- **TD-22 `AttemptNumber` and TD-18 count/recount sequence fields** are counters/sequences, not enum catalogues.

All other complete mappings listed in the approved sections are stable registry assignments. Implementation still requires exact physical column mapping, named SQL CHECK constraints, Domain parity where applicable, and projection tests.

## 4. Explicit tinyint fields that are not enums

| Field | Treatment | Source |
|---|---|---|
| StocktakeLines.CountSequence | Sequence; first count must equal 1 | TD-18 / TD-32L |
| StocktakeRecounts.RecountSequence | Sequence; starts at 2 | TD-18 / TD-32L |
| Fulfillment AttemptNumber | Count; currently constrained to 1 | TD-22 |
| Other tinyint fields described as sequence, ordinal, count or attempt | Classify individually before registry inclusion | TD-17..TD-23 |

A tinyint column is not automatically an enum. Constraints such as =1 or >=2 on sequence fields are not catalogue CHECK constraints.

## 5. Domain enum inventory found

| Domain enum | Current values | Audit result |
|---|---|---|
| Central ProductStatus | Draft=1, Active=2, Inactive=3 | Matches product status contract |
| Central ProductUnitKind | Piece=1, Weight=2, Volume=3, Length=4, Package=5 | Matches TD-32B |
| Branch WarehouseLocationType | SalesFloor=1, Backroom=2, Refrigerator=3, Other=4 | Matches TD-18 / TD-32L |
| Branch InventoryBatchStatus | Active=1, Quarantined=2, Expired=3, Depleted=4, Closed=5 | Matches TD-18 / TD-32L |
| Branch InventoryMovementType | Receipt=1 through Reversal=11, QuarantineRelease=12 | Matches TD-18 / TD-32L/32M |
| Branch StockReservationStatus | Pending=1, Accepted=2, Released=3, Consumed=4, Rejected=5, Expired=6 | Matches TD-18 / TD-32L |
| Branch StockReservationReleaseReason | OrderCancelled=1, PaymentExpired=2, FulfillmentComplete=3, CentralCommand=4 | Matches TD-32L |
| Branch CashierShiftStatus | Open=1, Closing=2, Closed=3 | Matches TD-20 |
| Branch CashDrawerTransactionType | OpeningFloat=1 through ApprovedAdjustment=6 | Matches TD-20 |
| Branch SalesInvoiceStatus | Draft=1, Completed=2, Cancelled=3 | Matches TD-20 |
| Branch SuspendedSaleStatus | Suspended=1, Resumed=2, Cancelled=3 | Matches TD-20 |
| Branch SalesReturnStatus | Requested=1 through Rejected=6 | Matches TD-20 |
| Branch PaymentTransactionStatus | Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5 | Matches TD-21 |
| Branch PaymentSourceType | PosInvoice=1 | Partial/scope-specific; compare with TD-21 |
| Branch PaymentConfirmationSource | CashierRecorded=1 | Partial/scope-specific; compare with TD-21 |

Code search found these explicit enum declarations. This is not proof that all persisted code types have been searched or mapped; fields in Section 3 still require ownership and Domain mapping review.

## 6. SQL CHECK and automated parity status

This section distinguishes a CHECK expression described in a design document from a named constraint implemented in a database. The repository currently contains physical-schema specifications, not generated SQL migrations or a deployed schema. Therefore, every constraint below is **specified in design**, not yet proven to exist in SQL Server.

### 6.1 Named code CHECK constraints explicitly specified

The names and predicates below are specified in the physical-design documents. They are not yet executable SQL constraints; the repository has not generated the corresponding migrations.

| Owning database | Table.Column | Required named constraint | Required predicate | Source |
|---|---|---|---|---|
| Central | `org.RegisteredDevices.DeviceType` | `CK_RegisteredDevices_DeviceType_Code` | `IN (1,2,3,4,5)` | TD-32A |
| Central | `org.RegisteredDevices.Status` | `CK_RegisteredDevices_Status_Code` | `IN (1,2,3,4)` | TD-32A |
| Branch | `org.BranchAccessSnapshotDevices.DeviceType` | `CK_BranchAccessSnapshotDevices_DeviceType_Code` | `IN (1,2,3,4,5)` | TD-32D |
| Branch | `org.BranchAccessSnapshotDevices.DeviceStatus` | `CK_BranchAccessSnapshotDevices_DeviceStatus_Code` | `IN (1,2,3,4)` | TD-32D |
| Central | `procurement.SupplierPayments.PaymentMethod` | `CK_SupplierPayments_PaymentMethod_Code` | `IN (1,2,3,4,5)` | TD-32C |
| Central | `procurement.SupplierPayments.PaymentStatus` | `CK_SupplierPayments_PaymentStatus_Code` | `IN (1,2,3,4,5)` | TD-32C |
| Branch and Central copy | `procurement.SupplierReturnLines.ReturnReason` | `CK_SupplierReturnLines_ReturnReason_Code` | `IN (1,2,3,4,5,6,7)` | TD-17 / TD-32C |

| Central | `procurement.Suppliers.SupplierStatus` | `CK_Suppliers_SupplierStatus_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.SupplierReturnTerms.TransportCostResponsibility` (nullable) | `CK_SupplierReturnTerms_TransportCostResponsibility_Code` | `IS NULL OR IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.SupplierReturnTerms.CompensationMethod` (nullable) | `CK_SupplierReturnTerms_CompensationMethod_Code` | `IS NULL OR IN (1,2,3,4)` | TD-17 / TD-32C |
| Branch and Central copy | `procurement.PurchaseRequests.RequestStatus` | `CK_PurchaseRequests_RequestStatus_Code` | `IN (1,2,3,4,5)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseRequestDecisions.Decision` | `CK_PurchaseRequestDecisions_Decision_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseRequestDecisionLines.LineDecision` | `CK_PurchaseRequestDecisionLines_LineDecision_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseOrders.PurchaseOrderStatus` | `CK_PurchaseOrders_PurchaseOrderStatus_Code` | `IN (1,2,3,4,5)` | TD-17 / TD-32C |
| Branch and Central copy | `procurement.PurchaseReceipts.ReceiptStatus` | `CK_PurchaseReceipts_ReceiptStatus_Code` | `IN (1,2,3,4,5)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseReceiptDecisions.Decision` | `CK_PurchaseReceiptDecisions_Decision_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseReceiptDecisions.DecisionType` | `CK_PurchaseReceiptDecisions_DecisionType_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `procurement.PurchaseReceiptDecisionLines.Decision` | `CK_PurchaseReceiptDecisionLines_Decision_Code` | `IN (1,2)` | TD-17 / TD-32C |
| Branch and Central copy | `procurement.SupplierInvoices.InvoiceStatus` | `CK_SupplierInvoices_InvoiceStatus_Code` | `IN (1,2,3,4,5)` | TD-17 / TD-32C |
| Central | `procurement.SupplierInvoiceMatchLines.MatchStatus` | `CK_SupplierInvoiceMatchLines_MatchStatus_Code` | `IN (1,2,3,4)` | TD-17 / TD-32C |
| Central | `procurement.SupplierInvoiceDiscrepancies.DiscrepancyType` | `CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code` | `IN (1,2,3,4)` | TD-17 / TD-32C |
| Central | `procurement.SupplierInvoiceDiscrepancies.ResolutionStatus` | `CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code` | `IN (1,2,3,4)` | TD-17 / TD-32C |
| Branch and Central copy | `procurement.SupplierReturns.ReturnStatus` | `CK_SupplierReturns_ReturnStatus_Code` | `IN (1,2,3,4,5,6,7,8)` | TD-17 / TD-32C |
| Branch and Central history copy | `procurement.SupplierReturnEvents.EventType` | `CK_SupplierReturnEvents_EventType_Code` | `IN (1,2,3,4)` | TD-17 / TD-32C |
| Central | `procurement.SupplierReturnSettlements.CompensationMethod` | `CK_SupplierReturnSettlements_CompensationMethod_Code` | `IN (1,2,3,4)` | TD-17 / TD-32C |
| Central | `procurement.SupplierReturnSettlements.SettlementStatus` | `CK_SupplierReturnSettlements_SettlementStatus_Code` | `IN (1,2,3)` | TD-17 / TD-32C |
| Central | `online.FreeDeliveryRules.ConditionType` | `CK_FreeDeliveryRules_ConditionType_Code` | `IN (1,2,3,4)` | TD-32I |
| Central | `fulfillment.FulfillmentExceptionDecisions.Decision` | `CK_FulfillmentExceptionDecisions_Decision_Code` | `IN (1,2)` | TD-32I |
| Central | `fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome` | `CK_FulfillmentExceptionDecisionLines_ApprovedOutcome_Code` | `IN (1,2)` | TD-32I |
| Central | `online.OrderNotifications.NotificationType` | `CK_OrderNotifications_NotificationType_Code` | `IN (1,2,3,4,5,6,7)` | TD-32I |
| Central | `crm.CustomerComplaints.ComplaintCategory` | `CK_CustomerComplaints_ComplaintCategory_Code` | `IN (1,2,3,4,5,6,7)` | TD-32I |
| Central | `fulfillment.PickupNonCollectionDecisions.Decision` | `CK_PickupNonCollectionDecisions_Decision_Code` | `IN (1,2,3)` | TD-32I |
| Central | `fulfillment.PickupNonCollectionDecisions.ProductDisposition` | `CK_PickupNonCollectionDecisions_ProductDisposition_Code` | `IN (1,2,3,4)` | TD-32I |

| Central | `crm.Customers.CustomerStatus` | `CK_Customers_CustomerStatus_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Central | `crm.CustomerPhoneVerifications.VerificationStatus` | `CK_CustomerPhoneVerifications_VerificationStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Central | `crm.CustomerDuplicateResolutions.ResolutionStatus` | `CK_CustomerDuplicateResolutions_ResolutionStatus_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Central | `online.Carts.CartStatus` | `CK_Carts_CartStatus_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central and Branch order projection | `online.Orders.SourceType` | `CK_Orders_SourceType_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central and Branch order projection | `online.Orders.FulfillmentType` | `CK_Orders_FulfillmentType_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central and Branch order projection | `online.Orders.OrderStatus` | `CK_Orders_OrderStatus_Code` | `IN (1,2,3,4,5,6,7,8,9,10)` | TD-22 / TD-32I |
| Central | `online.OrderStatusHistory.PreviousStatus` (nullable) | `CK_OrderStatusHistory_PreviousStatus_Code` | `IS NULL OR IN (1,2,3,4,5,6,7,8,9,10)` | TD-22 / TD-32I |
| Central | `online.OrderStatusHistory.NewStatus` | `CK_OrderStatusHistory_NewStatus_Code` | `IN (1,2,3,4,5,6,7,8,9,10)` | TD-22 / TD-32I |
| Central | `online.OrderReservations.ReservationStatus` | `CK_OrderReservations_ReservationStatus_Code` | `IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Central | `online.OrderReservations.ReleaseReason` (nullable) | `CK_OrderReservations_ReleaseReason_Code` | `IS NULL OR IN (1,2,3,4)` | TD-22 / TD-32I |
| Central | `online.OrderCancellationRequests.CancellationStage` | `CK_OrderCancellationRequests_CancellationStage_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central | `online.OrderCancellationRequests.RequestStatus` | `CK_OrderCancellationRequests_RequestStatus_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central | `online.OrderCancellationDecisions.Decision` | `CK_OrderCancellationDecisions_Decision_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central | `online.OrderCancellationDecisionLines.ProductDisposition` | `CK_OrderCancellationDecisionLines_ProductDisposition_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskType` | `CK_FulfillmentTasks_TaskType_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central and Branch task projection | `fulfillment.FulfillmentTasks.TaskStatus` | `CK_FulfillmentTasks_TaskStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionType` | `CK_FulfillmentExceptions_ExceptionType_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Branch and Central exception copy | `fulfillment.FulfillmentExceptions.ExceptionStatus` | `CK_FulfillmentExceptions_ExceptionStatus_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central | `online.OrderNotifications.Channel` | `CK_OrderNotifications_Channel_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central | `online.OrderNotifications.NotificationStatus` | `CK_OrderNotifications_NotificationStatus_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central | `online.NotificationDeliveryAttempts.DeliveryStatus` | `CK_NotificationDeliveryAttempts_DeliveryStatus_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central and restricted Branch projection | `crm.LoyaltyAccounts.AccountStatus` | `CK_LoyaltyAccounts_AccountStatus_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central and Branch durable event | `crm.LoyaltyPointTransactions.TransactionType` | `CK_LoyaltyPointTransactions_TransactionType_Code` | `IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Central and Branch durable event | `crm.LoyaltyPointTransactions.SourceType` | `CK_LoyaltyPointTransactions_SourceType_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Central | `crm.LoyaltyPointLots.LotStatus` | `CK_LoyaltyPointLots_LotStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Central | `crm.LoyaltyPointLotAllocations.AllocationType` | `CK_LoyaltyPointLotAllocations_AllocationType_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central | `crm.CustomerComplaints.ComplaintStatus` | `CK_CustomerComplaints_ComplaintStatus_Code` | `IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Central | `crm.ComplaintActions.ActionType` | `CK_ComplaintActions_ActionType_Code` | `IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Central | `crm.ComplaintActions.PreviousStatus` (nullable) | `CK_ComplaintActions_PreviousStatus_Code` | `IS NULL OR IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Central | `crm.ComplaintActions.NewStatus` (nullable) | `CK_ComplaintActions_NewStatus_Code` | `IS NULL OR IN (1,2,3,4,5,6)` | TD-22 / TD-32I |
| Branch | `fulfillment.PickingSessions.SessionStatus` | `CK_PickingSessions_SessionStatus_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Branch | `fulfillment.PickingLines.LineStatus` | `CK_PickingLines_LineStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Branch | `fulfillment.PickingLineScans.ScanResult` | `CK_PickingLineScans_ScanResult_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central and Branch assignment projection | `fulfillment.DeliveryAssignments.AssignmentStatus` | `CK_DeliveryAssignments_AssignmentStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Branch and Central synchronized copy | `fulfillment.DeliveryAttempts.AttemptStatus` | `CK_DeliveryAttempts_AttemptStatus_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Branch and Central synchronized copy | `fulfillment.PickupHandovers.VerificationMethod` | `CK_PickupHandovers_VerificationMethod_Code` | `IN (1)` | TD-22 / TD-32I |
| Branch and Central synchronized copy | `fulfillment.PickupHandovers.HandoverStatus` | `CK_PickupHandovers_HandoverStatus_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Branch | `fulfillment.FailedDeliveryReturns.ReturnStatus` | `CK_FailedDeliveryReturns_ReturnStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Branch | `fulfillment.DeliveryReturnInspections.InspectionOutcome` | `CK_DeliveryReturnInspections_InspectionOutcome_Code` | `IN (1,2,3)` | TD-22 / TD-32I |
| Central | `fulfillment.DeliveryDisputes.DisputeStatus` | `CK_DeliveryDisputes_DisputeStatus_Code` | `IN (1,2,3,4,5)` | TD-22 / TD-32I |
| Central | `fulfillment.DeliveryDisputeDecisions.Decision` | `CK_DeliveryDisputeDecisions_Decision_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central | `fulfillment.PickupRetentionPolicies.RetentionDurationUnit` | `CK_PickupRetentionPolicies_RetentionDurationUnit_Code` | `IN (1,2)` | TD-22 / TD-32I |
| Central | `fulfillment.PickupNonCollectionCases.CaseStatus` | `CK_PickupNonCollectionCases_CaseStatus_Code` | `IN (1,2,3,4)` | TD-22 / TD-32I |
| Central | `catalog.Products.ProductStatus` | `CK_Products_ProductStatus_Code` | `IN (1,2,3)` | TD-32B |
| Central | `catalog.ProductUnits.UnitKind` | `CK_ProductUnits_UnitKind_Code` | `IN (1,2,3,4,5)` | TD-32B |
| Branch and Central projection | `inventory.WarehouseLocations.LocationType` | `CK_WarehouseLocations_LocationType_Code` | `IN (1,2,3,4)` | TD-32E / TD-32L |
| Branch and Central projection | `inventory.InventoryBatches.BatchStatus` | `CK_InventoryBatches_BatchStatus_Code` | `IN (1,2,3,4,5)` | TD-32E / TD-32L |
| Branch and Central projection | `inventory.InventoryMovements.MovementType` | `CK_InventoryMovements_MovementType_Code` | `IN (1,2,3,4,5,6,7,8,9,10,11,12)` | TD-32E / TD-32L |
| Branch and Central projection | `inventory.StockReservations.ReservationStatus` | `CK_StockReservations_ReservationStatus_Code` | `IN (1,2,3,4,5,6)` | TD-32E / TD-32L |
| Branch and Central projection | `inventory.StockReservations.ReleaseReason` (nullable) | `CK_StockReservations_ReleaseReason_Code` | `ReleaseReason IS NULL OR ReleaseReason IN (1,2,3,4)` | TD-32E / TD-32L |
| Central | `inventory.StocktakeScopeLineBatchSnapshots.BatchStatusSnapshot` | `CK_StocktakeScopeLineBatchSnapshots_BatchStatusSnapshot_Code` | `IN (1,2,3,4,5)` | TD-32M |

| Central | `inventory.Stocktakes.StocktakeType` | `CK_Stocktakes_StocktakeType_Code` | `IN (1,2,3)` | TD-18 / TD-32L |
| Central | `inventory.Stocktakes.StocktakeStatus` | `CK_Stocktakes_StocktakeStatus_Code` | `IN (1,2,3,4,5,6,7,8)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeFreezeAcknowledgements.AcknowledgementStatus` | `CK_StocktakeFreezeAcknowledgements_AcknowledgementStatus_Code` | `IN (1,2,3,4)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeAssignments.AssignmentStatus` | `CK_StocktakeAssignments_AssignmentStatus_Code` | `IN (1,2,3)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeVarianceCases.VarianceReasonCode` (nullable) | `CK_StocktakeVarianceCases_VarianceReasonCode_Code` | `IS NULL OR IN (1,2,3,4,5,6,7)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeVarianceCases.CaseStatus` | `CK_StocktakeVarianceCases_CaseStatus_Code` | `IN (1,2,3,4)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeVarianceDecisions.Decision` | `CK_StocktakeVarianceDecisions_Decision_Code` | `IN (1,2)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeSessionEvents.EventType` | `CK_StocktakeSessionEvents_EventType_Code` | `IN (1,2,3,4,5)` | TD-18 / TD-32L |
| Central | `inventory.StockTransfers.TransferStatus` | `CK_StockTransfers_TransferStatus_Code` | `IN (1,2,3,4,5,6,7,8)` | TD-18 / TD-32L |
| Central | `inventory.StockTransferEvents.EventType` | `CK_StockTransferEvents_EventType_Code` | `IN (1,2,3,4,5,6,7,8,9)` | TD-18 / TD-32L |
| Central synchronized Branch facts | `inventory.StockTransferBranchEvents.BranchRole` | `CK_StockTransferBranchEvents_BranchRole_Code` | `IN (1,2)` | TD-18 / TD-32L |
| Central synchronized Branch facts | `inventory.StockTransferBranchEvents.EventType` | `CK_StockTransferBranchEvents_EventType_Code` | `IN (1,2,3)` | TD-18 / TD-32L |
| Branch source fact | `inventory.StockTransferBranchEvents.BranchEventType` | `CK_StockTransferBranchEvents_BranchEventType_Code` | `IN (1,2,3)` | TD-18 / TD-32E |
| Branch and Central projection | `inventory.InventoryQuarantines.QuarantineReason` | `CK_InventoryQuarantines_QuarantineReason_Code` | `IN (1,2,3,4)` | TD-18 / TD-32L |
| Branch and Central projection | `inventory.InventoryQuarantines.QuarantineStatus` | `CK_InventoryQuarantines_QuarantineStatus_Code` | `IN (1,2,3,4)` | TD-18 / TD-32L |
| Branch origin and Central copy | `inventory.InventoryDisposalRequests.RequestStatus` | `CK_InventoryDisposalRequests_RequestStatus_Code` | `IN (1,2,3,4)` | TD-18 / TD-32L |
| Central | `inventory.InventoryDisposalDecisions.Decision` | `CK_InventoryDisposalDecisions_Decision_Code` | `IN (1,2)` | TD-18 / TD-32L |
| Central and Branch policy projection | `inventory.ExpiryAlertPolicies.AlertImportance` | `CK_ExpiryAlertPolicies_AlertImportance_Code` | `IN (1,2,3,4,5)` | TD-18 / TD-32L |
| Branch origin and Central copy | `inventory.StockIncreaseRequests.RequestStatus` | `CK_StockIncreaseRequests_RequestStatus_Code` | `IN (1,2,3,4,5,6)` | TD-18 / TD-32L |
| Central | `inventory.StockIncreaseRequestDecisions.Decision` | `CK_StockIncreaseRequestDecisions_Decision_Code` | `IN (1,2,3)` | TD-18 / TD-32L |
| Central | `inventory.StocktakeVarianceDecisionAllocations.AllocationType` | `CK_StocktakeVarianceDecisionAllocations_AllocationType_Code` | `IN (1,2,3)` | TD-32M |
| Central | `inventory.StocktakeVarianceDecisionAllocations.CostBasisCode` (nullable) | `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_Code` | `IS NULL OR IN (1,2,3)` | TD-32M |
| Branch and Central history copy | `sales.CashierShifts.ShiftStatus` | `CK_CashierShifts_ShiftStatus_Code` | `IN (1,2,3)` | TD-32G |
| Branch and Central history copy | `sales.CashDrawerTransactions.TransactionType` | `CK_CashDrawerTransactions_TransactionType_Code` | `IN (1,2,3,4,5,6)` | TD-32G |
| Branch only | `sales.SuspendedSales.SuspendedStatus` | `CK_SuspendedSales_SuspendedStatus_Code` | `IN (1,2,3)` | TD-20; no Central copy |
| Branch and Central history copy | `sales.SalesInvoices.InvoiceStatus` | `CK_SalesInvoices_InvoiceStatus_Code` | `IN (1,2,3)` | TD-32G |
| Branch and Central history copy | `sales.SalesReturns.ReturnStatus` | `CK_SalesReturns_ReturnStatus_Code` | `IN (1,2,3,4,5,6)` | TD-32G |
| Branch and Central online authority | `payments.PaymentTransactions.TransactionStatus` | `CK_PaymentTransactions_TransactionStatus_Code` | `IN (1,2,3,4,5)` | TD-32H |
| Branch POS | `payments.PaymentTransactions.SourceType` | `CK_PaymentTransactions_SourceType_Code` | `IN (1)` | TD-32H; Branch subset |
| Central online | `payments.PaymentTransactions.SourceType` | `CK_PaymentTransactions_SourceType_Code` | `IN (1,2)` | TD-32H; Central catalogue |
| Branch POS | `payments.PaymentTransactions.ConfirmationSource` | `CK_PaymentTransactions_ConfirmationSource_Code` | `IN (1)` | TD-32H; Branch subset |
| Central online | `payments.PaymentTransactions.ConfirmationSource` | `CK_PaymentTransactions_ConfirmationSource_Code` | `IN (1,2)` | TD-32H; Central catalogue |

| Branch and Central history copy | `sales.SalesInvoiceDiscounts.DiscountSourceType` | `CK_SalesInvoiceDiscounts_DiscountSourceType_Code` | `IN (1,2,3)` | TD-20 / TD-32G |
| Branch and Central financial history | `sales.SalePaymentAllocations.AllocationStatus` | `CK_SalePaymentAllocations_AllocationStatus_Code` | `IN (1,2,3,4)` | TD-20 / TD-32G |
| Branch | `sales.InvoicePrintRecords.PrintType` | `CK_InvoicePrintRecords_PrintType_Code` | `IN (1,2)` | TD-20 / TD-32G |
| Branch and Central review copy | `sales.InvoiceCancellationRequests.RequestStatus` | `CK_InvoiceCancellationRequests_RequestStatus_Code` | `IN (1,2,3,4,5)` | TD-20 / TD-32G |
| Central | `sales.InvoiceCancellationDecisions.Decision` | `CK_InvoiceCancellationDecisions_Decision_Code` | `IN (1,2)` | TD-20 / TD-32G |
| Branch and Central synchronized history | `sales.SalesReturnInspections.InspectionOutcome` | `CK_SalesReturnInspections_InspectionOutcome_Code` | `IN (1,2,3)` | TD-20 / TD-32G |
| Branch and Central synchronized history | `sales.SalesReturnDispositions.DispositionType` | `CK_SalesReturnDispositions_DispositionType_Code` | `IN (1,2,3)` | TD-20 / TD-32G |
| Central | `sales.SalesReturnExceptionDecisions.Decision` | `CK_SalesReturnExceptionDecisions_Decision_Code` | `IN (1,2)` | TD-20 / TD-32G |
| Central | `payments.PaymentProviders.ProviderStatus` | `CK_PaymentProviders_ProviderStatus_Code` | `IN (1,2,3)` | TD-21 / TD-32H |
| Central and Branch projection | `payments.PaymentMethods.MethodType` | `CK_PaymentMethods_MethodType_Code` | `IN (1,2)` | TD-21 / TD-32H |
| Central and Branch projection | `payments.PaymentMethods.IntegrationMode` | `CK_PaymentMethods_IntegrationMode_Code` | `IN (1,2)` | TD-21 / TD-32H |
| Central | `payments.PaymentProviderConfigurations.Environment` | `CK_PaymentProviderConfigurations_Environment_Code` | `IN (1,2)` | TD-21 / TD-32H |
| Central | `payments.PaymentProviderAccounts.Environment` | `CK_PaymentProviderAccounts_Environment_Code` | `IN (1,2)` | TD-21 / TD-32H |
| Central | `payments.PaymentAttempts.AttemptStatus` | `CK_PaymentAttempts_AttemptStatus_Code` | `IN (1,2,3,4,5)` | TD-21 / TD-32H |
| Central | `payments.PaymentProviderEvents.ProcessingStatus` | `CK_PaymentProviderEvents_ProcessingStatus_Code` | `IN (1,2,3,4,5)` | TD-21 / TD-32H |
| Central | `payments.Refunds.SourceType` | `CK_Refunds_SourceType_Code` | `IN (1,3,4)` | TD-21 / TD-32H |
| Branch POS | `payments.Refunds.SourceType` | `CK_Refunds_SourceType_Code` | `IN (1,3)` | TD-32H; Branch subset |
| Central and Branch | `payments.Refunds.RefundStatus` | `CK_Refunds_RefundStatus_Code` | `IN (1,2,3,4,5,6,7)` | TD-21 / TD-32H |
| Branch request origin and Central copy | `payments.RefundMethodExceptionRequests.RequestStatus` | `CK_RefundMethodExceptionRequests_RequestStatus_Code` | `IN (1,2,3)` | TD-21 / TD-32H |
| Central | `payments.RefundMethodExceptionDecisions.Decision` | `CK_RefundMethodExceptionDecisions_Decision_Code` | `IN (1,2)` | TD-21 / TD-32H |
| Central | `payments.PaymentReconciliations.ReconciliationStatus` | `CK_PaymentReconciliations_ReconciliationStatus_Code` | `IN (1,2,3,4,5,6)` | TD-21 / TD-32H |
| Central | `payments.PaymentReconciliationLines.MatchStatus` | `CK_PaymentReconciliationLines_MatchStatus_Code` | `IN (1,2,3,4,5)` | TD-21 / TD-32H |
| Central | `payments.PaymentReconciliationLines.ResolutionStatus` | `CK_PaymentReconciliationLines_ResolutionStatus_Code` | `IN (1,2,3)` | TD-21 / TD-32H |


| Central and Branch projection | `pricing.PriceVersions.VersionStatus` | `CK_PriceVersions_VersionStatus_Code` | `IN (1,2,3,4)` | TD-32F |
| Central and Branch projection | `pricing.PromotionVersions.VersionStatus` | `CK_PromotionVersions_VersionStatus_Code` | `IN (1,2,3,4)` | TD-32F |
| Central and Branch projection | `pricing.Promotions.PromotionScope` | `CK_Promotions_PromotionScope_Code` | `IN (1,2)` | TD-32F |
| Central and Branch projection | `pricing.Promotions.PromotionStatus` | `CK_Promotions_PromotionStatus_Code` | `IN (1,2,3,4,5,6)` | TD-32F |
| Central and Branch projection | `pricing.Promotions.CombinationMode` | `CK_Promotions_CombinationMode_Code` | `IN (1,2)` | TD-32F |
| Central and Branch projection | `pricing.PromotionConditions.LogicalOperator` | `CK_PromotionConditions_LogicalOperator_Code` | `IN (1,2)` | TD-32F |
| Central and Branch projection | `pricing.PromotionConditions.ConditionType` | `CK_PromotionConditions_ConditionType_Code` | `IN (1,2,3,4)` | TD-32F |
| Central and Branch projection | `pricing.PromotionConditions.Operator` | `CK_PromotionConditions_Operator_Code` | `IN (1,2,3,4,5,6,7)` | TD-32F |
| Central and Branch projection | `pricing.PromotionRewards.RewardType` | `CK_PromotionRewards_RewardType_Code` | `IN (1,2,3,4)` | TD-32F |
| Central and Branch projection | `pricing.Coupons.CouponStatus` | `CK_Coupons_CouponStatus_Code` | `IN (1,2,3,4)` | TD-32F |
| Branch and Central history copy | `pricing.PromotionRedemptions.TransactionType` | `CK_PromotionRedemptions_TransactionType_Code` | `IN (1,2)` | TD-32F |
| Branch and Central history copy | `pricing.CouponRedemptions.TransactionType` | `CK_CouponRedemptions_TransactionType_Code` | `IN (1,2)` | TD-32F |
| Branch and Central history copy | `pricing.CouponRedemptions.RedemptionStatus` | `CK_CouponRedemptions_RedemptionStatus_Code` | `IN (1,2,3)` | TD-32F |
| Central and Branch projection | `pricing.PromotionUsageQuotas.QuotaStatus` | `CK_PromotionUsageQuotas_QuotaStatus_Code` | `IN (1,2,3,4,5)` | TD-32F |
| Central and Branch projection | `pricing.CouponUsageQuotas.QuotaStatus` | `CK_CouponUsageQuotas_QuotaStatus_Code` | `IN (1,2,3,4,5)` | TD-32F |
| Branch and Central copy | `operations.ExpenseRequests.RequestStatus` | `CK_ExpenseRequests_RequestStatus_Code` | `IN (1,2,3,4,5,6,7)` | TD-32J |
| Branch and Central reference | `operations.ExpenseRequestDocuments.DocumentStage` | `CK_ExpenseRequestDocuments_DocumentStage_Code` | `IN (1,2,3,4,5)` | TD-32J |
| Central | `operations.ExpenseApprovals.Decision` | `CK_ExpenseApprovals_Decision_Code` | `IN (1,2,3)` | TD-32J |
| Branch and Central copy | `operations.ExpenseExecutions.ExecutionStatus` | `CK_ExpenseExecutions_ExecutionStatus_Code` | `IN (1,2,3)` | TD-32J |
| Central | `operations.CashDeposits.DepositStatus` | `CK_CashDeposits_DepositStatus_Code` | `IN (1,2,3,4,5,6)` | TD-32J |
| Central and Branch asset projection | `maintenance.MaintainableAssets.AssetType` | `CK_MaintainableAssets_AssetType_Code` | `IN (1,2,3,4,5,6)` | TD-32J |
| Central and Branch asset projection | `maintenance.MaintainableAssets.AssetStatus` | `CK_MaintainableAssets_AssetStatus_Code` | `IN (1,2,3)` | TD-32J |
| Branch and Central workflow copy | `maintenance.MaintenanceRequests.Urgency` | `CK_MaintenanceRequests_Urgency_Code` | `IN (1,2,3,4)` | TD-32J |
| Branch and Central workflow copy | `maintenance.MaintenanceRequests.RequestStatus` | `CK_MaintenanceRequests_RequestStatus_Code` | `IN (1,2,3,4,5,6,7,8)` | TD-32J |
| Central | `maintenance.MaintenanceAssignments.AssignmentStatus` | `CK_MaintenanceAssignments_AssignmentStatus_Code` | `IN (1,2,3,4)` | TD-32J |
| Central | `maintenance.MaintenanceDocuments.DocumentType` | `CK_MaintenanceDocuments_DocumentType_Code` | `IN (1,2,3,4,5)` | TD-32J |
| Central | `maintenance.MaintenanceRequestEvents.EventType` | `CK_MaintenanceRequestEvents_EventType_Code` | `IN (1,2,3,4,5,6,7,8)` | TD-32J |
| Central | `alerts.AlertDefinitions.Importance` | `CK_AlertDefinitions_Importance_Code` | `IN (1,2,3,4,5)` | TD-32J |
| Central | `alerts.AlertEvents.ImportanceSnapshot` | `CK_AlertEvents_ImportanceSnapshot_Code` | `IN (1,2,3,4,5)` | TD-32J |
| Central | `alerts.AlertEvents.AlertStatus` | `CK_AlertEvents_AlertStatus_Code` | `IN (1,2,3,4,5)` | TD-32J |
| Central | `alerts.AlertRecipients.RecipientStatus` | `CK_AlertRecipients_RecipientStatus_Code` | `IN (1,2,3,4)` | TD-32J |
| Central | `alerts.AlertDeliveries.Channel` | `CK_AlertDeliveries_Channel_Code` | `IN (1,2,3)` | TD-32J |
| Central | `alerts.AlertDeliveries.DeliveryStatus` | `CK_AlertDeliveries_DeliveryStatus_Code` | `IN (1,2,3)` | TD-32J |
| Central | `alerts.AlertActions.ActionType` | `CK_AlertActions_ActionType_Code` | `IN (1,2,3,4)` | TD-32J |
| Central and Branch local | `audit.AuditEntries.ActorType` | `CK_AuditEntries_ActorType_Code` | `IN (1,2,3,4)` | TD-32J |
| Central and Branch local | `audit.AuditEntries.Source` | `CK_AuditEntries_Source_Code` | `IN (1,2,3,4)` | TD-32J |
| Central and Branch local | `audit.AuditEntries.Outcome` | `CK_AuditEntries_Outcome_Code` | `IN (1,2,3)` | TD-32J |
| Central and Branch-originated | `audit.SecurityEvents.EventType` | `CK_SecurityEvents_EventType_Code` | `IN (1,2,3,4,5,6)` | TD-32J |
| Central and Branch-originated | `audit.SecurityEvents.Severity` | `CK_SecurityEvents_Severity_Code` | `IN (1,2,3,4)` | TD-32J |
| Central and Branch-originated | `audit.SecurityEvents.Source` | `CK_SecurityEvents_Source_Code` | `IN (1,2)` | TD-32J |
| Central and Branch-originated | `audit.SecurityEvents.ReviewStatus` | `CK_SecurityEvents_ReviewStatus_Code` | `IN (1,2,3,4)` | TD-32J |
| Central | `audit.SecurityEventReviews.ReviewOutcome` | `CK_SecurityEventReviews_ReviewOutcome_Code` | `IN (1,2,3,4)` | TD-32J |
| Central | `reporting.ReportRunRecords.RunStatus` | `CK_ReportRunRecords_RunStatus_Code` | `IN (1,2,3,4)` | TD-32J |


| Central | `auth.Users.AccountType` | `CK_Users_AccountType_Code` | `IN (1,2)` | TD-32A |
| Central | `auth.LoginAttempts.Result` | `CK_LoginAttempts_Result_Code` | `IN (1,2,3)` | TD-32A |
| Central | `auth.CustomerSessions.RevocationReason` (nullable) | `CK_CustomerSessions_RevocationReason_Code` | `RevocationReason IS NULL OR RevocationReason IN (1,2,3,4,5)` | TD-32A |

| Central | `org.Branches.Status` | `CK_Branches_Status_Code` | `IN (1,2)` | TD-15 / TD-32A |
| Central | `org.Employees.EmploymentStatus` | `CK_Employees_EmploymentStatus_Code` | `IN (1,2,3)` | TD-15 / TD-32A |
| Branch access snapshot | `org.BranchAccessSnapshotEmployees.EmploymentStatus` | `CK_BranchAccessSnapshotEmployees_EmploymentStatus_Code` | `IN (1,2,3)` | TD-15 / TD-32A |
| Central | `org.EmployeePermissionGrants.Effect` | `CK_EmployeePermissionGrants_Effect_Code` | `IN (1,2)` | TD-15 / TD-32A |
| Branch | `org.BranchAccessSnapshotPermissions.Effect` | `CK_BranchAccessSnapshotPermissions_Effect_Code` | `IN (1,2)` | TD-15 / TD-32D |
| Central and Branch catalogue projection | `catalog.ProductAttributeDefinitions.ValueType` | `CK_ProductAttributeDefinitions_ValueType_Code` | `IN (1,2,3,4)` | TD-32B / TD-32K |
| Central and Branch catalogue projection | `catalog.ProductAttributes.ValueType` | `CK_ProductAttributes_ValueType_Code` | `IN (1,2,3,4)` | TD-32B / TD-32K |
| Branch and Central invoice-history copy | `sales.SalesInvoiceLineAttributeSnapshots.ValueType` | `CK_SalesInvoiceLineAttributeSnapshots_ValueType_Code` | `IN (1,2,3,4)` | TD-32G / TD-32K |
| Branch | `sales.SalesInvoiceLines.WeightSource` (nullable) | `CK_SalesInvoiceLines_WeightSource_Code` | `WeightSource IS NULL OR WeightSource IN (1,2)` | TD-32G |
| Branch | `payments.RefundExecutions.SourceType` | `CK_RefundExecutions_SourceType_Code` | `IN (1,2)` | TD-32G |

Additional named conditional/non-code constraints are specified for `CK_SupplierPayments_OtherApproved_ExternalReference_Required`, `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther`, `CK_DeliveryAttempts_AttemptNumber_OnlyOne`, `CK_SalesInvoiceLines_ManualWeightActor_Consistency`, `CK_StocktakeVarianceDecisionAllocations_CostBasisCode_RequiredForNewAdjustmentBatch`, and FreeDeliveryRules.ConditionPayload JSON object validity. They supplement, rather than replace, the code allowlists above.

### 6.2 Code fields with CHECK predicates but no explicit stable constraint name

The reviewed TD-32A through TD-32M physical specifications enumerate named allowlist constraints for assigned persisted numeric code columns, including the Branch snapshot permission result catalogue. The catalogue is design-approved only; actual SQL DDL/migrations and SQL Server 2025 tests remain separate gates, and this statement does not claim constraints are deployed.



No SQL implementation parity is claimed by this documentation audit. Branch `org.BranchAccessSnapshotPermissions.Effect` is now catalogue-approved; remaining work is executable DDL/EF mapping verification and SQL Server 2025 integration coverage.

### 6.3 Domain enum parity observed in the current repository

The source inventory was expanded by the 2026-12-02 audit from 15 to 19 explicit persisted Domain enum declarations; see the complete source-level inventory in Section 18. The four additional declarations are `SalePaymentAllocationStatus`, `InventoryQuarantineReason`, `InventoryQuarantineStatus` and `InventoryDisposalRequestStatus`. Two Branch payment enums are intentionally bounded-context subsets: Branch `PaymentSourceType.PosInvoice=1` and Branch `PaymentConfirmationSource.CashierRecorded=1`; they must not be widened to the Central TD-21 catalogues.

No Central Domain enum inventory currently covers the remaining Central-owned numeric families. Add enums only where a Central Domain use case owns and consumes that code, not mechanically for every projection or presentation code. This is a source review, not a reflection-based automated parity test; no automated test currently proves all registry entries against every Domain declaration.

### 6.4 Automated parity and SQL integration test status

The repository retains `tests/Central.SqlServer.IntegrationTests` for Central Infrastructure behavior. A dedicated `tests/PhysicalSchema.SqlServer2025.IntegrationTests` project exercises Branch-authoritative POS batch/tender and SalesReturnDispositions inventory FKs (F-46-01), Central source-Branch-scoped POS batch/return-lineage tuples (F-46-05), and the Central SalesReturnDispositions-to-InventoryDisposalRequests projection FK (partial F-46-02) directly against SQL Server 2025. Central movement/quarantine projection FK tests, the remaining Central POS projection matrix, replay/idempotency and broader Branch CHECK, inventory and transaction/concurrency coverage remain pending.

Required tests before closing the registry:
1. Reflection-based tests compare every persisted Domain enum numeric value to its TD-34 catalogue; explicitly whitelist the two intentionally Branch-scoped payment subsets.
2. Architecture tests reject duplicate values within a code family unless documented aliases are explicitly allowed.
3. SQL Server 2025 integration tests insert every allowed code and assert that an unknown code is rejected by the exact named CHECK constraint.
4. Test duplicated/projection codes in both Central and Branch databases, including equal numeric value and equal meaning; reject unknown source codes before projection application.
5. Add Branch SQL Server integration coverage; EF Core InMemory is not a substitute for SQL CHECK behavior.
6. CI verifies registry-to-Domain, registry-to-named-SQL-CHECK and projection parity against the same reviewed registry source.
## 7. Open decisions and blockers

1. The formerly incomplete TD-15, TD-17 and TD-22 catalogues are owner-approved in Section 16.
2. Keep Central payment source/confirmation catalogues distinct from Branch-scoped Domain subsets; document any projection mapping explicitly before implementation.
3. Complete authoritative table/column mapping and named SQL CHECK inventory for every code field.
4. Add or map Domain enums for code fields consumed by Domain logic; do not create meaningless enums for presentation-only or integration-owned codes without a domain owner.
5. Execute SQL Server 2025 parity tests before declaring this registry closed.

### Sequencing guard

This registry records owner-approved numeric values but does not authorize migrations or close final Central/Branch schema reconciliation. BranchDbContext, Branch persistence and migrations remain blocked until every Branch physical schema group and the final Central/Branch projection reconciliation are approved.


## 8. TD-23 numeric assignments — OWNER APPROVED (2026-12-01)

The owner approves the following numeric identities for the complete symbolic TD-23 catalogues. Values are local to each code family and intentionally start at 1. The order follows the symbolic order in TD-23, not alphabetical sorting. This is a registry approval only; implementation remains subject to physical-column, SQL CHECK and Domain/projection parity.

| TD-23 code family | Approved mapping | Owning schema area |
|---|---|---|
| ExpenseRequestStatus | Submitted=1, UnderReview=2, ReturnedForCorrection=3, Approved=4, Rejected=5, Executed=6, Reviewed=7 | Expenses |
| ExpenseDocumentStage | Quotation=1, ProForma=2, FinalInvoice=3, PaymentProof=4, OtherApproved=5 | Expenses |
| ExpenseDecision | Approve=1, Reject=2, ReturnForCorrection=3 | Expenses |
| ExpenseExecutionStatus | SubmittedForReview=1, Reviewed=2, ReturnedForCorrection=3 | Expenses |
| DepositStatus | Expected=1, Received=2, Difference=3, Banked=4, Reviewed=5, Closed=6 | Cash deposits |
| AssetType | POSDevice=1, Printer=2, Scale=3, NetworkDevice=4, Refrigerator=5, Other=6 | Assets |
| AssetStatus | Active=1, OutOfService=2, Retired=3 | Assets |
| MaintenanceUrgency | Low=1, Normal=2, High=3, Critical=4 | Maintenance |
| MaintenanceRequestStatus | Submitted=1, UnderReview=2, Assigned=3, InProgress=4, AwaitingBranchConfirmation=5, AwaitingCentralReview=6, Closed=7, Rejected=8 | Maintenance |
| MaintenanceAssignmentStatus | Assigned=1, Reassigned=2, Completed=3, Cancelled=4 | Maintenance |
| MaintenanceDocumentType | FaultPhoto=1, FaultVideo=2, TechnicianReport=3, Invoice=4, Other=5 | Maintenance |
| MaintenanceEventType | Submitted=1, Reviewed=2, Assigned=3, Reassigned=4, WorkReported=5, BranchConfirmed=6, CentralClosed=7, Rejected=8 | Maintenance |
| AlertStatus | New=1, Assigned=2, Acknowledged=3, Resolved=4, Closed=5 | Alerts |
| AlertRecipientStatus | Pending=1, Delivered=2, Acknowledged=3, Resolved=4 | Alerts |
| AlertNotificationChannel | InApp=1, Email=2, MobilePush=3 | Alerts |
| AlertDeliveryStatus | Pending=1, Sent=2, Failed=3 | Alerts |
| AlertActionType | Note=1, FollowUp=2, Escalated=3, Resolved=4 | Alerts |
| AuditActorType | Employee=1, Customer=2, Service=3, System=4 | Audit |
| AuditSource | Central=1, Branch=2, API=3, Worker=4 | Audit |
| AuditOutcome | Success=1, Rejected=2, Failed=3 | Audit |
| SecurityEventType | FailedLogin=1, UnusualDevice=2, UnusualLocation=3, SuspiciousActivity=4, DeviceRevoked=5, Other=6 | Security |
| SecuritySeverity | Low=1, Medium=2, High=3, Critical=4 | Security |
| SecuritySource | Central=1, Branch=2 | Security |
| SecurityReviewStatus | New=1, UnderReview=2, Reviewed=3, Closed=4 | Security |
| SecurityReviewOutcome | Benign=1, ConfirmedSuspicious=2, Escalated=3, Other=4 | Security |
| ReportRunStatus | Queued=1, Running=2, Completed=3, Failed=4 | Reporting |

### TD-23 approval constraints and review notes

1. AlertImportance and SecuritySeverity are separate code families even though their labels overlap; their meanings and owners differ.
2. AlertNotificationChannel is separate from any customer-notification channel in TD-22. The TD-23 values include MobilePush; TD-22 customer order notifications are Website/Email only.
3. AuditSource and SecuritySource are separate families. Their current symbolic sets differ (Audit includes API/Worker; Security only Central/Branch).
4. ExpenseDecision and MaintenanceRequestStatus are distinct from similarly named decision/status fields in other bounded contexts.
5. These numeric assignments are owner-approved at registry level. Before implementation, verify exact table/column names, existing Domain enum declarations, physical SQL CHECK names and projection ownership against TD-23/TD-32J.
6. The existing TD-23 schema remains the source for symbolic values; this registry records their approved numeric identities.


## 9. TD-22 numeric assignments — OWNER APPROVED (2026-12-01)

The owner approves the numeric mappings below for complete TD-22 catalogues. The previously incomplete catalogues are closed by the owner-approved addendum in Section 16. Values are local to each owning code family; repeated numbers across families are intentional. This is a registry approval only and does not authorize Domain, SQL DDL, CHECK constraints or migrations.

| TD-22 code family | Approved mapping | Owning area |
|---|---|---|
| CustomerStatus | PendingVerification=1, Active=2, Suspended=3, Merged=4 | Customer |
| CustomerVerificationStatus | Pending=1, Verified=2, Expired=3, Failed=4, Locked=5 | Customer verification |
| CustomerMergeResolutionStatus | Proposed=1, Approved=2, Rejected=3, Completed=4 | Customer merge |
| CartStatus | Active=1, ConvertedToOrder=2, Abandoned=3 | Cart |
| OrderSourceType | OnlineStore=1, BranchCreatedPaidPickup=2, BranchCreatedUnpaidPickup=3 | Orders; owner-approved 2026-12-03 |
| FulfillmentType | Delivery=1, BranchPickup=2 | Fulfillment |
| OrderStatus | PendingPayment=1, Confirmed=2, Preparing=3, Ready=4, OutForDelivery=5, Delivered=6, PickupCompleted=7, Cancelled=8, Disputed=9, Closed=10 | Orders |
| OrderReservationStatus | Pending=1, Accepted=2, PaymentConfirmed=3, Released=4, Expired=5, Rejected=6 | Reservations |
| ReservationReleaseReason | PaymentExpired=1, Cancelled=2, FulfillmentConsumed=3, CentralDecision=4 | Reservations |
| DeliveryConditionType | MinimumOrderAmount=1, Campaign=2, ProductCategory=3, SpecificProduct=4 | Delivery pricing |
| CancellationStage | BeforePreparation=1, AfterPreparationStarted=2 | Cancellation |
| CancellationRequestStatus | Submitted=1, Approved=2, Rejected=3 | Cancellation |
| CancellationDecision | Approve=1, Reject=2 | Cancellation |
| OrderCancellationProductDisposition | AwaitBranchReturnInspection=1, ReturnToSellableAfterInspection=2, Quarantine=3, OtherApprovedDisposition=4 | online.OrderCancellationDecisionLines.ProductDisposition |
| PickupNonCollectionProductDisposition | AwaitInspection=1, ReturnToSellableAfterInspection=2, Quarantine=3, OtherApproved=4 | fulfillment.PickupNonCollectionDecisions.ProductDisposition |
| FulfillmentTaskType | Picking=1, Delivery=2, Pickup=3 | Fulfillment tasks |
| FulfillmentTaskStatus | Assigned=1, InProgress=2, Blocked=3, Completed=4, Cancelled=5 | Fulfillment tasks |
| FulfillmentExceptionType | Unavailable=1, Damaged=2, BarcodeMismatch=3, Other=4 | Fulfillment exceptions |
| FulfillmentExceptionStatus | Submitted=1, UnderCentralReview=2, Resolved=3 | Fulfillment exceptions |
| NotificationType | OrderConfirmed=1, Preparing=2, ReadyForPickup=3, OutForDelivery=4, Delivered=5, PickupCompleted=6, Cancelled=7 | Customer notifications |
| CustomerNotificationChannel | Website=1, Email=2 | Customer notifications |
| CustomerNotificationStatus | Pending=1, Sent=2, Failed=3 | Customer notifications |
| CustomerNotificationDeliveryStatus | Sent=1, Failed=2 | Customer notification delivery |
| LoyaltyAccountStatus | Active=1, Suspended=2 | Loyalty |
| LoyaltyTransactionType | Earn=1, Redeem=2, Expire=3, EarnReversal=4, RedeemReversal=5, Adjustment=6 | Loyalty |
| LoyaltySourceType | POSInvoice=1, OnlineOrder=2, SalesReturn=3, Expiry=4, CentralAdjustment=5 | Loyalty |
| LoyaltyLotStatus | Active=1, PartiallyConsumed=2, Exhausted=3, Expired=4, Reversed=5 | Loyalty |
| LoyaltyAllocationType | Redeem=1, Restore=2, Reverse=3 | Loyalty |
| ComplaintCategory | ProductQuality=1, MissingOrIncorrectItems=2, DeliveryOrPickup=3, PaymentOrRefund=4, OrderCancellation=5, CustomerService=6, Other=7 | CRM complaints |
| ComplaintStatus | New=1, Assigned=2, InProgress=3, WaitingCustomer=4, Resolved=5, Closed=6 | CRM complaints |
| ComplaintActionType | Note=1, StatusChanged=2, Contacted=3, Resolved=4, Reopened=5, Closed=6 | CRM complaints |
| PickingSessionStatus | Started=1, InProgress=2, Blocked=3, Completed=4 | fulfillment.PickingSessions.SessionStatus |
| FulfillmentLineStatus | Pending=1, Matched=2, Mismatch=3, Unavailable=4, Completed=5 | Fulfillment lines |
| BarcodeScanResult | Match=1, Mismatch=2, UnknownBarcode=3 | Fulfillment scanning |
| FulfillmentAssignmentStatus | Assigned=1, Accepted=2, InProgress=3, Completed=4, Cancelled=5 | Fulfillment assignments |
| DeliveryAttemptStatus | Delivered=1, Failed=2 | Delivery attempts |
| VerificationMethod | ManualDocumentOrIdentityCheck=1 | Refund handover |
| HandoverStatus | Completed=1, Rejected=2 | Refund handover |
| CustomerReturnStatus | Expected=1, Received=2, InspectionPending=3, Inspected=4, Closed=5 | Online returns |
| ReturnInspectionOutcome | Sellable=1, QuarantineOrReview=2, DamagedOrExpired=3 | Online returns |
| DisputeStatus | Submitted=1, UnderReview=2, Accepted=3, Rejected=4, Closed=5 | Disputes |
| DisputeDecision | Accept=1, Reject=2 | Disputes |
| RetentionDurationUnit | Hours=1, Days=2 | Retention |
| RetentionCaseStatus | Waiting=1, AwaitingCentralDecision=2, Decided=3, Closed=4 | Retention |

### TD-22 approval boundaries and ownership safeguards

1. `DeliveryConditionType`, `NotificationType` and `ComplaintCategory` are now owner-approved in Section 16; do not reintroduce symbolic-only values or derive numeric values from UI ordering.
2. `OrderReservationStatus` is distinct from stock reservation status in TD-18. Do not share one enum merely because both use the word Reservation.
3. `OrderCancellationProductDisposition`, `PickupNonCollectionProductDisposition` and `ReturnInspectionOutcome` are three distinct code families. The first two have different source vocabularies and must not be merged; the third records an inspection finding rather than an authorized destination.
4. `FulfillmentTaskStatus`, `FulfillmentAssignmentStatus` and `DeliveryAttemptStatus` are separate lifecycle contracts.
5. `CustomerNotificationChannel` is separate from TD-23 AlertNotificationChannel. TD-22 currently specifies Website/Email, while TD-23 alert delivery specifies InApp/Email/MobilePush.
6. `NotificationType` is restricted to the seven order lifecycle events enumerated in Section 16; payment, refund and dispute state changes remain separate.
7. `AttemptNumber` remains a count/sequence field, not an enum.
8. Before implementation, verify every approved mapping against exact TD-22 table/column names, TD-32I physical ownership, existing Domain declarations, and SQL CHECK constraints. No code implementation is authorized by this registry approval.


## 10. TD-20 numeric assignments — OWNER APPROVED (2026-12-01)

The owner approves the numeric identities below for complete TD-20 symbolic code families that do not already have approved assignments in Sections 2–3. Values are local to each code family; repeated numbers across families are intentional. This is a registry approval only; implementation remains gated by exact physical-column reconciliation, SQL CHECKs and Domain/projection parity.

| TD-20 code family | Approved mapping | Owning table / column |
|---|---|---|
| DiscountSourceType | ProductPromotion=1, BasketPromotion=2, Coupon=3 | sales.SalesInvoiceDiscounts.DiscountSourceType |
| SalePaymentAllocationStatus | Pending=1, Confirmed=2, Failed=3, Reversed=4 | sales.SalePaymentAllocations.AllocationStatus |
| InvoicePrintType | Original=1, Reprint=2 | sales.InvoicePrintRecords.PrintType |
| InvoiceCancellationRequestStatus | Submitted=1, Approved=2, Rejected=3, Expired=4, Applied=5 | sales.InvoiceCancellationRequests.RequestStatus |
| InvoiceCancellationDecision | Approve=1, Reject=2 | sales.InvoiceCancellationDecisions.Decision |
| SalesReturnInspectionOutcome | Sellable=1, QuarantineOrReview=2, DamagedOrExpired=3 | sales.SalesReturnInspections.InspectionOutcome |
| SalesReturnDispositionType | ReturnToSellableStock=1, Quarantine=2, AwaitCentralDisposalApproval=3 | sales.SalesReturnDispositions.DispositionType |

### TD-20 approval constraints and review notes

1. WeightSource is already approved by TD-20/TD-32G: Scale=1, Manual=2; NULL means not applicable and is not a code. Existing approved assignments remain unchanged: ShiftStatus (Open=1, Closing=2, Closed=3), CashDrawer TransactionType (OpeningFloat=1 through ApprovedAdjustment=6), SuspendedStatus (Suspended=1, Resumed=2, Cancelled=3), InvoiceStatus (Draft=1, Completed=2, Cancelled=3), SalesReturnStatus (Requested=1 through Rejected=6), and shared ValueType (Text=1, Number=2, Boolean=3, Date=4).
2. WeightSource is nullable. NULL means the invoice line is not a weighed/manual-weight entry; the approved values apply only when a weight source is recorded. The existing actor rule remains: Manual requires ManualWeightEnteredByEmployeeId; NULL/Scale requires it to be NULL.
3. SalePaymentAllocationStatus is a distinct lifecycle from PaymentTransactionStatus in TD-21. Do not reuse the payment transaction enum: allocation confirmation/reversal and provider transaction lifecycle have different owners and meanings.
4. InvoiceCancellationRequestStatus and InvoiceCancellationDecision are separate request and decision contracts. RequestStatus is Submitted=1 (pending Central authorization), Approved=2, Rejected=3, Expired=4 or Applied=5; Applied is recorded only after Branch commits the approved cancellation and all required compensating effects. A Central decision does not itself mean Branch has applied the cancellation. Exactly one final decision is allowed per request.
5. SalesReturnInspectionOutcome records the inspection finding; SalesReturnDispositionType records the authorized operational destination. They must remain separate code families.
6. InspectionOutcome and DispositionType are applied per inspected quantity portion under the TD-20/TD-32G refinement; a line may have multiple inspection outcomes and dispositions.
7. Before implementation, verify each table/column against TD-20 and TD-32G, existing Branch Domain declarations, SQL CHECK names and any Central synchronized projection. No Domain enum or SQL CHECK is added by this registry approval.
8. This registry approval does not resolve monetary rounding, SQL concurrency, or Branch persistence gates. It does not authorize BranchDbContext, persistence or migrations.


## 11. TD-19 numeric assignments — OWNER APPROVED (2026-12-01)

The owner approves the numeric identities below for TD-19 code families not already explicitly assigned in approved physical sources. Values are local to each code family. This is a registry approval only; implementation remains gated by exact physical-column reconciliation, SQL CHECKs and Domain/projection parity.

| TD-19 code family | Approved mapping | Scope / notes |
|---|---|---|
| PricingVersionStatus | Draft=1, Approved=2, Published=3, Superseded=4 | Shared by PriceVersions.VersionStatus and PromotionVersions.VersionStatus because both use the same publication lifecycle |
| PromotionScope | ProductLevel=1, BasketLevel=2 | Promotion scope |
| PromotionStatus | Draft=1, Approved=2, Scheduled=3, Active=4, Expired=5, Deactivated=6 | Promotion lifecycle |
| CombinationMode | ExclusiveBest=1, ExplicitStack=2 | Promotion combination policy |
| CouponStatus | Draft=1, Active=2, Suspended=3, Expired=4 | Coupon lifecycle |
| PromotionRedemptionTransactionType | POSInvoice=1, OnlineOrder=2 | Promotion usage source |
| CouponRedemptionTransactionType | POSInvoice=1, OnlineOrder=2 | Coupon usage source; keep separate pending confirmation of shared persisted ownership |
| RedemptionStatus | Applied=1, Reversed=2, Rejected=3 | Coupon redemption lifecycle |

### 11.1 Approved TD-32F catalogues — not proposals

TD-32F already enumerates and approves the initial allowlisted catalogues, so these are recorded as approved assignments rather than left unassigned:

- ConditionType: ProductMatch=1, CategoryMatch=2, MinimumQuantity=3, MinimumBasketAmount=4.
- RewardType: PercentageDiscount=1, FixedMonetaryDiscount=2, FixedUnitPrice=3, FreeBonusQuantity=4.

Existing TD-32F assignments also remain unchanged: LogicalOperator AND=1 / OR=2; Operator Equals=1, In=2, GreaterThan=3, GreaterOrEqual=4, LessThan=5, LessOrEqual=6, Between=7; QuotaStatus Pending=1, Active=2, Exhausted=3, Revoked=4, Expired=5.

### 11.2 TD-20 overlap reconciliation

TD-20 approved families already recorded in Section 10 remain the single consolidated entries; they are not duplicated here under alternate names. The following additional family is retained separately:

| TD-20 code family | Approved mapping | Owning field |
|---|---|---|
| SalesReturnExceptionDecision | Approve=1, Reject=2 | sales.SalesReturnExceptionDecisions.Decision |

TD-20 WeightSource is not a proposal: TD-20 and TD-32G explicitly assign Scale=1 and Manual=2, with NULL representing not applicable. The Section 10 proposal entry has therefore been removed and the approved mapping is reflected in Sections 2 and 3.

### 11.3 Approval constraints and required validation

1. All mappings in the Section 11 main table and SalesReturnExceptionDecision are OWNER APPROVED as registry-level assignments; implementation remains gated by physical-schema and parity verification.
2. Keep promotion redemption and coupon redemption transaction types as separate code families; do not combine them unless shared ownership and projection semantics are explicitly approved.
3. Do not merge similarly named fields across TD-19, TD-20, TD-21, TD-22 or TD-23 solely because labels overlap.
4. Before implementation, verify exact TD-19/TD-20 table and column names, TD-32F/TD-32G physical ownership, existing Domain declarations and named SQL CHECK constraints.
5. No Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations are changed by this registry approval.


## 12. TD-21 numeric assignments — OWNER APPROVED (2026-12-01)

The owner approves the numeric mappings below for the complete Central-owned TD-21 payment/refund code families. Values are local to each code family; repeated numbers across families are intentional. This approval does not widen Branch-scoped Domain enums or authorize Domain, SQL DDL, CHECK constraints or migrations before exact physical-column and projection reconciliation.

| TD-21 code family | Approved mapping | Owning table / column |
|---|---|---|
| PaymentProviderStatus | Pending=1, Active=2, Suspended=3 | payments.PaymentProviders.ProviderStatus |
| PaymentMethodType | Cash=1, Electronic=2 | payments.PaymentMethods.MethodType |
| PaymentIntegrationMode | CashierRecorded=1, CentralProvider=2 | payments.PaymentMethods.IntegrationMode |
| PaymentTransactionSourceType | POSInvoice=1, OnlineOrder=2 | payments.PaymentTransactions.SourceType |
| PaymentConfirmationSource | CashierRecorded=1, CentralProviderVerified=2 | payments.PaymentTransactions.ConfirmationSource |
| PaymentAttemptStatus | Created=1, Pending=2, Confirmed=3, Failed=4, TimedOut=5 | payments.PaymentAttempts.AttemptStatus |
| PaymentProviderEventProcessingStatus | Received=1, Verified=2, Processed=3, Rejected=4, Failed=5 | payments.PaymentProviderEvents.ProcessingStatus |
| PaymentRefundSourceType | POSReturn=1, OnlineOrderReturn (reserved; numeric code 2), PaidInvoiceCancellation=3, OnlineOrderCancellation=4 | payments.Refunds.SourceType |
| PaymentRefundStatus | Requested=1, PendingApproval=2, Processing=3, PartiallyRefunded=4, Completed=5, Failed=6, Cancelled=7 | payments.Refunds.RefundStatus |
| RefundMethodExceptionRequestStatus | Submitted=1, Approved=2, Rejected=3 | payments.RefundMethodExceptionRequests.RequestStatus |
| RefundMethodExceptionDecision | Approve=1, Reject=2 | payments.RefundMethodExceptionDecisions.Decision |
| PaymentReconciliationStatus | Imported=1, Matching=2, Matched=3, Difference=4, Reviewed=5, Closed=6 | payments.PaymentReconciliations.ReconciliationStatus |
| PaymentReconciliationMatchStatus | Matched=1, MissingInSystem=2, MissingInProvider=3, AmountMismatch=4, Duplicate=5 | payments.PaymentReconciliationLines.MatchStatus |
| PaymentReconciliationResolutionStatus | Open=1, Resolved=2, AcceptedDifference=3 | payments.PaymentReconciliationLines.ResolutionStatus |

### TD-21 existing assignments and ownership cautions

1. Payment TransactionStatus is already assigned and implemented as Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5; this approval does not change it.
2. Provider Environment is already assigned by TD-32H as Sandbox=1 and Production=2; no new values are introduced.
3. The Branch Domain PaymentSourceType remains Branch-scoped with PosInvoice=1. The Central PaymentTransactionSourceType catalogue is POSInvoice=1 / OnlineOrder=2. Do not widen or reuse the Branch enum; any projection must explicitly preserve the Central source code contract.
4. The Branch Domain PaymentConfirmationSource remains Branch-scoped with CashierRecorded=1. The Central PaymentConfirmationSource catalogue is CashierRecorded=1 / CentralProviderVerified=2. Do not widen the Branch enum; Central provider verification remains a Central-owned fact.
5. PaymentRefundSourceType is deliberately separate from the TD-32G Refund SourceType catalogue (POSRefund=1, OnlineOrderRefund=2). The fields represent different source concepts and must not share an enum solely because both are named SourceType. `OnlineOrderReturn=2` remains reserved and is not accepted by the first-release Refunds CHECK until an owner-approved OrderReturns/OrderReturnLines source model exists; `OnlineOrderCancellation=4` is a separate supported source tied to the existing Central OrderCancellationRequests/Decisions workflow.
6. PaymentAttemptStatus applies to online provider payment attempts. The reserved RefundAttempts table is not part of the approved customer cash-refund workflow; do not implement its AttemptStatus unless a separate provider-initiated reversal use case is approved.
7. EventType in PaymentProviderEvents is nvarchar and is not a tinyint catalogue.
8. Do not merge PaymentRefundStatus with PaymentTransactionStatus, or reconciliation MatchStatus with ResolutionStatus; each has a separate owner and lifecycle.
9. Before implementation, verify each family against TD-21 table/column names, TD-32H physical provider-account ownership, existing Central/Branch Domain declarations, named SQL CHECK constraints and synchronized projections.
10. All mappings in Section 12 are OWNER APPROVED as Central registry-level assignments. No Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations are changed by this registry approval.


## 13. TD-17 numeric assignments — OWNER APPROVED (2026-12-01)

This section records the owner-approved numeric assignments for TD-17 Procurement tinyint fields with complete symbolic catalogues and no prior numeric assignment. Approval establishes stable registry-level numeric contracts for these code families. It does not by itself authorize Domain enum changes, SQL DDL/CHECK constraints, persistence or migrations; implementation must first reconcile exact physical columns, named CHECK constraints, projections and Domain parity. Values are local to each owning code family; similar labels in separate request/decision workflows remain distinct.

| TD-17 code family | Approved mapping | Owning table / column |
|---|---|---|
| SupplierReturnTransportCostResponsibility | Supplier=1, Supermarket=2, AgreedPerCase=3 | procurement.SupplierReturnTerms.TransportCostResponsibility |
| SupplierReturnCompensationMethod | Refund=1, Replacement=2, CreditNote=3, AgreedPerCase=4 | procurement.SupplierReturnTerms.CompensationMethod; procurement.SupplierReturnSettlements.CompensationMethod |
| PurchaseRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5 | procurement.PurchaseRequests.RequestStatus |
| PurchaseRequestDecision | Approve=1, Reject=2, ReturnForCorrection=3 | procurement.PurchaseRequestDecisions.Decision |
| PurchaseRequestLineDecision | Approve=1, Reject=2, Adjust=3 | procurement.PurchaseRequestDecisionLines.LineDecision |
| PurchaseOrderStatus | Draft=1, Approved=2, PartiallyReceived=3, FullyReceived=4, Cancelled=5 | procurement.PurchaseOrders.PurchaseOrderStatus |
| PurchaseReceiptStatus | Draft=1, Submitted=2, PartiallyApproved=3, Approved=4, Rejected=5 | procurement.PurchaseReceipts.ReceiptStatus |
| PurchaseReceiptDecision | Approve=1, Reject=2, ReturnForCorrection=3 | procurement.PurchaseReceiptDecisions.Decision |
| PurchaseReceiptDecisionType | ExceptionalReceipt=1, ExcessQuantity=2, ReceivingDifference=3 | procurement.PurchaseReceiptDecisions.DecisionType |
| PurchaseReceiptDecisionLine | Approve=1, Reject=2 | procurement.PurchaseReceiptDecisionLines.Decision |
| SupplierInvoiceStatus | Registered=1, Matching=2, Discrepancy=3, Approved=4, Rejected=5 | procurement.SupplierInvoices.InvoiceStatus |
| SupplierInvoiceMatchStatus | Matched=1, QuantityMismatch=2, PriceMismatch=3, OtherMismatch=4 | procurement.SupplierInvoiceMatchLines.MatchStatus |
| SupplierInvoiceDiscrepancyType | Quantity=1, Price=2, MissingReceipt=3, Other=4 | procurement.SupplierInvoiceDiscrepancies.DiscrepancyType |
| SupplierInvoiceDiscrepancyResolutionStatus | Open=1, AcceptedByCentral=2, Rejected=3, Resolved=4 | procurement.SupplierInvoiceDiscrepancies.ResolutionStatus |
| SupplierReturnStatus | Requested=1, UnderReview=2, Approved=3, Rejected=4, Prepared=5, HandedOver=6, Settled=7, Closed=8 | procurement.SupplierReturns.ReturnStatus |
| SupplierReturnEventType | Prepared=1, HandedOver=2, SupplierResponse=3, Completed=4 | procurement.SupplierReturnEvents.EventType |
| SupplierReturnSettlementStatus | Pending=1, Confirmed=2, Failed=3 | procurement.SupplierReturnSettlements.SettlementStatus |

### 13.1 Existing TD-17 / TD-32C assignments — not proposals

- SupplierStatus: Pending=1, Approved=2, Suspended=3. Preserve the existing registry assignment.
- Supplier PaymentStatus: Draft=1, Approved=2, Executed=3, Failed=4, Reversed=5. TD-32C explicitly assigns these values and has CHECK PaymentStatus IN (1,2,3,4,5).
- `SupplierPaymentMethod` is owner-approved in Section 16: Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5.
- `SupplierReturnLines.ReturnReason` is owner-approved in Section 16: Damaged=1, Expired=2, IncorrectItem=3, ExcessQuantity=4, QualityIssue=5, Recall=6, Other=7. `ReturnReasonDetails` is required for Other under TD-17/TD-32C.

### 13.2 Scope and naming safeguards

1. SupplierReturnCompensationMethod is one shared code family because TD-17 uses the same compensation choices in SupplierReturnTerms and SupplierReturnSettlements. Do not create divergent numeric meanings for those two columns.
2. PurchaseRequestDecision and PurchaseRequestLineDecision are separate code families. The line-level Adjust option is not valid for the request-header decision.
3. PurchaseReceiptDecision, PurchaseReceiptDecisionType and PurchaseReceiptDecisionLine are three distinct code families with different owning columns and meanings.
4. SupplierInvoiceMatchStatus describes three-way match results; SupplierInvoiceDiscrepancyType classifies the discrepancy; SupplierInvoiceDiscrepancyResolutionStatus records the Central resolution lifecycle. Do not combine them.
5. SupplierReturnStatus and SupplierReturnSettlementStatus are separate lifecycles. SupplierReturnEventType is an append-only event classification, not a status.
6. SupplierPaymentMethod and SupplierReturnLines.ReturnReason are assigned in Section 16. Keep SupplierPaymentMethod distinct from SupplierReturnCompensationMethod and customer PaymentMethodType. Supplier PaymentStatus remains unchanged.
7. TD-32C Section 14 now enumerates the named physical code CHECKs for all approved TD-17 procurement families, including the two nullable SupplierReturnTerms fields and the SupplierPaymentMethod explanatory-reference rule. This closes the specification-level procurement code mapping, not executable DDL.
8. The mappings in the Section 13 main table are OWNER-APPROVED registry assignments as of 2026-12-01. This approval does not add Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations; those remain gated by the physical-schema and parity work above.


## 14. Alert importance numeric assignment — OWNER APPROVED (2026-12-01)

The owner approves one shared, stable `AlertImportance` code family for the identical importance semantics used by Central alert definitions, immutable alert-event snapshots and inventory expiry-alert policies.

| Code family | Approved mapping | Owning table / column |
|---|---|---|
| AlertImportance | Info=1, Low=2, Medium=3, High=4, Critical=5 | alerts.AlertDefinitions.Importance; alerts.AlertEvents.ImportanceSnapshot; inventory.ExpiryAlertPolicies.AlertImportance |

### 14.1 Scope and implementation safeguards

1. The same numeric meanings apply to all three listed columns because each represents the same Central-defined alert importance scale; event and policy records preserve that scale rather than defining independent catalogues.
2. This assignment is owner-approved as a stable registry-level contract. It does not by itself add Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations.
3. Before implementation, verify exact physical column names, Central-to-Branch projection behavior, any existing Domain representations and named SQL CHECK constraints. The same five-value set must be enforced consistently wherever the code is persisted.
4. Do not confuse `AlertImportance` with `SecuritySeverity`; they remain separate code families despite overlapping descriptive labels.
5. The TD-17 approved mappings in Section 13 and this AlertImportance mapping remain owner-approved. The TD-19 through TD-23 mappings in Sections 8–12 are also owner-approved as of 2026-12-01, subject to the explicit incomplete-catalogue and ownership safeguards in Sections 3, 7 and 9.


## 15. Branch registered-device status — OWNER APPROVED (2026-12-01)

TD-15 defines the complete `org.RegisteredDevices.Status` catalogue as Pending / Active / Suspended / Revoked. The owner approves the following stable numeric mapping:

| Code family | Approved mapping | Owning table / column |
|---|---|---|
| RegisteredDeviceStatus | Pending=1, Active=2, Suspended=3, Revoked=4 | org.RegisteredDevices.Status |

### 15.1 Scope and safeguards

1. The source catalogue is complete and explicitly enumerated in TD-15; this approval assigns stable numeric identities in the same order.
2. `DeviceType` is owner-approved in Section 16 as POS=1, Printer=2, Scale=3, NetworkDevice=4, Other=5. It remains distinct from TD-23 `AssetType`; do not add Refrigerator to RegisteredDeviceType.
3. This is a registry-level approval only. It does not add Domain enums, SQL CHECK constraints, DbContext, persistence or migrations.
4. Before implementation, verify the exact Branch physical column, named SQL CHECK constraint, Central-to-Branch device projection and Domain parity.
5. Existing numeric assignments are immutable; these values must not be renumbered or reused.


## 16. Remaining TD-15, TD-17 and TD-22 catalogues — OWNER APPROVED (2026-12-01)

The owner approves the following complete catalogues based on the recommended closed sets. Values are stable and local to each code family. This closes the previously listed symbolic-catalogue gaps at the registry/specification level only; exact physical CHECK constraints, Domain representations and projection parity remain required before implementation.

| Code family | Approved mapping | Owning field |
|---|---|---|
| RegisteredDeviceType | POS=1, Printer=2, Scale=3, NetworkDevice=4, Other=5 | org.RegisteredDevices.DeviceType; Branch access-device snapshot projection |
| SupplierPaymentMethod | Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5 | procurement.SupplierPayments.PaymentMethod |
| SupplierReturnReason | Damaged=1, Expired=2, IncorrectItem=3, ExcessQuantity=4, QualityIssue=5, Recall=6, Other=7 | procurement.SupplierReturnLines.ReturnReason |
| DeliveryConditionType | MinimumOrderAmount=1, Campaign=2, ProductCategory=3, SpecificProduct=4 | online.FreeDeliveryRules.ConditionType |
| FulfillmentExceptionDecision | ApproveResolution=1, RejectResolution=2 | fulfillment.FulfillmentExceptionDecisions.Decision |
| FulfillmentExceptionApprovedOutcome | RemoveAffectedQuantity=1, ContinueAvailableQuantity=2 | fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome |
| OrderNotificationType | OrderConfirmed=1, Preparing=2, ReadyForPickup=3, OutForDelivery=4, Delivered=5, PickupCompleted=6, Cancelled=7 | online.OrderNotifications.NotificationType |
| ComplaintCategory | ProductQuality=1, MissingOrIncorrectItems=2, DeliveryOrPickup=3, PaymentOrRefund=4, OrderCancellation=5, CustomerService=6, Other=7 | crm.CustomerComplaints.ComplaintCategory |
| PickupNonCollectionDecision | ApproveRefund=1, NoRefund=2, ReturnForReview=3 | fulfillment.PickupNonCollectionDecisions.Decision |

### 16.1 Semantic safeguards

1. `RegisteredDeviceType` is not `AssetType`; Refrigerator is intentionally excluded because it is an asset, not an operational device identity. The Branch projection preserves the Central numeric code and meaning.
2. Supplier payment methods describe the Central settlement instrument. They are distinct from supplier-return compensation methods (Refund/Replacement/CreditNote/AgreedPerCase) and from customer `PaymentMethodType` in TD-21.
3. SupplierReturnReason.Other and ComplaintCategory.Other require explanatory text; they do not bypass approval or workflow validation.
4. `DeliveryConditionType` selects a validated, versioned payload schema. It does not permit executable expressions, arbitrary SQL or user-defined code.
5. Fulfillment exception header decisions and line outcomes are separate contracts. A line outcome cannot substitute a product. Refund execution remains a separate payment workflow.
6. Order notification types represent order lifecycle events only. Payment, refund, loyalty and dispute states remain separate state machines.
7. Pickup non-collection decisions do not themselves mutate stock. ProductDisposition and the mandatory physical-inspection rule remain independent.
8. These assignments close catalogue-definition gaps only. They do not authorize Domain/EF/DbContext, SQL DDL, migrations or Branch persistence before physical-schema parity and the existing Branch schema/reconciliation gates are satisfied.


## 17. Physical parity mapping — closed catalogues from Section 16

This section maps the nine Section 16 families to their authoritative physical fields and required named SQL CHECK constraints. The exact predicates are recorded in TD-32A, TD-32C, TD-32D and TD-32I; those documents are the implementation mapping supplements.

| Code family | Physical owner / column | Named SQL CHECK | Domain representation status |
|---|---|---|---|
| RegisteredDeviceType | Central `org.RegisteredDevices.DeviceType`; Branch `org.BranchAccessSnapshotDevices.DeviceType` | `CK_RegisteredDevices_DeviceType_Code`; `CK_BranchAccessSnapshotDevices_DeviceType_Code` | Implemented as Central `RegisteredDeviceType` and Branch `SnapshotDeviceType`; both preserve the approved values. |
| RegisteredDeviceStatus | Central `org.RegisteredDevices.Status`; Branch `org.BranchAccessSnapshotDevices.DeviceStatus` | `CK_RegisteredDevices_Status_Code`; `CK_BranchAccessSnapshotDevices_DeviceStatus_Code` | Implemented as Central `RegisteredDeviceStatus` and Branch `SnapshotDeviceStatus`; both preserve the approved values. |
| SupplierPaymentMethod | Central `procurement.SupplierPayments.PaymentMethod` | `CK_SupplierPayments_PaymentMethod_Code`; `CK_SupplierPayments_PaymentMethod_OtherRequiresReference` | Supplier Domain exists; this payment-method catalogue and payment aggregate remain unimplemented. |
| SupplierReturnReason | Branch-authoritative and Central synchronized `procurement.SupplierReturnLines.ReturnReason` | `CK_SupplierReturnLines_ReturnReason_Code`; `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther` | Implemented in the Central SupplierReturn workflow; Branch physical representation remains a synchronized code contract. |
| DeliveryConditionType | Central `online.FreeDeliveryRules.ConditionType` | `CK_FreeDeliveryRules_ConditionType_Code`; `CK_FreeDeliveryRules_ConditionPayload_IsJson` | OnlineOrder exists; this free-delivery rule catalogue remains unimplemented. |
| FulfillmentExceptionDecision | Central `fulfillment.FulfillmentExceptionDecisions.Decision` | `CK_FulfillmentExceptionDecisions_Decision_Code` | Branch fulfillment workflows exist; the Central exception decision contract remains unimplemented. |
| FulfillmentExceptionApprovedOutcome | Central `fulfillment.FulfillmentExceptionDecisionLines.ApprovedOutcome` | `CK_FulfillmentExceptionDecisionLines_ApprovedOutcome_Code` | Branch fulfillment workflows exist; the Central approved-outcome contract remains unimplemented. |
| OrderNotificationType | Central `online.OrderNotifications.NotificationType` | `CK_OrderNotifications_NotificationType_Code` | No Notification Domain module currently exists; defer enum until that module is created. |
| ComplaintCategory | Central `crm.CustomerComplaints.ComplaintCategory` | `CK_CustomerComplaints_ComplaintCategory_Code` | CRM Domain workflow exists; this exact catalogue is still pending implementation and parity verification. |
| PickupNonCollectionDecision | Central `fulfillment.PickupNonCollectionDecisions.Decision` | `CK_PickupNonCollectionDecisions_Decision_Code` | This Central pickup decision workflow remains unimplemented. |

### 17.1 Domain and projection safeguards

1. Owning Domain workflows now exist in Central Organization, Procurement, CRM and Branch Organization/Access. Each implemented enum must preserve its approved numeric values; catalogue families still lacking Domain representation remain pending. Do not create detached enums in an unrelated namespace merely to make this table appear complete.
2. Enum names and numeric values in each owning Domain module must match this registry exactly. Unit tests must assert every declared value and reject undefined byte values at the boundary; persistence conversion must be explicit.
3. Branch device snapshots preserve the Central device-type/status bytes exactly. Supplier return line copies preserve `ReturnReason` and `ReturnReasonDetails` exactly. Other Central-only code families have no Branch-owned state projection in this mapping.
4. SQL CHECK constraints must be enabled and trusted (`is_disabled = 0`, `is_not_trusted = 0`). A successful EF model build or InMemory test is not evidence of SQL enforcement.
5. This mapping closes only the Section 16 catalogue parity slice. It does not close the complete TD-34 registry, the full TD-32 package, or the Branch schema/migration gate.


## 18. Existing Domain enum and physical-column parity audit (2026-12-02)

The following existing Domain enums were fetched from the current repository and compared member-by-member with TD-34. Every listed enum has explicit `: byte` storage and explicit numeric assignments; the audited values match the registry. This verifies source declarations only. The named physical CHECK constraints are specified in TD-32B, TD-32E, TD-32G, TD-32H and TD-32L and must still be implemented and verified against SQL Server 2025 before this parity slice is physically complete.

| Domain enum | Exact source file | Physical column | Expected values | Audit |
|---|---|---|---|---|
| ProductStatus | `src/Central/Central.Domain/ProductCatalog/ProductStatus.cs` | `catalog.Products.ProductStatus` | Draft=1, Active=2, Inactive=3 | Match |
| ProductUnitKind | `src/Central/Central.Domain/ProductCatalog/ProductUnitKind.cs` | `catalog.ProductUnits.UnitKind` | Piece=1, Weight=2, Volume=3, Length=4, Package=5 | Match |
| WarehouseLocationType | `src/Branch/Branch.Domain/Inventory/Warehouses/WarehouseLocationType.cs` | Branch and Central projection `inventory.WarehouseLocations.LocationType` | SalesFloor=1, Backroom=2, Refrigerator=3, Other=4 | Match |
| InventoryBatchStatus | `src/Branch/Branch.Domain/Inventory/Stock/InventoryBatchStatus.cs` | Branch and Central projection `inventory.InventoryBatches.BatchStatus`; Central immutable snapshot `inventory.StocktakeScopeLineBatchSnapshots.BatchStatusSnapshot` | Active=1, Quarantined=2, Expired=3, Depleted=4, Closed=5 | Match |
| InventoryMovementType | `src/Branch/Branch.Domain/Inventory/Stock/InventoryMovementType.cs` | Branch and Central projection `inventory.InventoryMovements.MovementType` | Receipt=1, SaleIssue=2, SaleReturn=3, LocationTransfer=4, BranchTransferOut=5, BranchTransferIn=6, Quarantine=7, Disposal=8, StocktakeAdjustment=9, ManualAdjustment=10, Reversal=11, QuarantineRelease=12 | Match |
| StockReservationStatus | `src/Branch/Branch.Domain/Inventory/Reservations/StockReservationStatus.cs` | Branch and Central projection `inventory.StockReservations.ReservationStatus` | Pending=1, Accepted=2, Released=3, Consumed=4, Rejected=5, Expired=6 | Match |
| StockReservationReleaseReason | `src/Branch/Branch.Domain/Inventory/Reservations/StockReservationReleaseReason.cs` | Branch and Central projection `inventory.StockReservations.ReleaseReason` (nullable) | OrderCancelled=1, PaymentExpired=2, FulfillmentComplete=3, CentralCommand=4 | Match |
| CashierShiftStatus | `src/Branch/Branch.Domain/Pos/Shifts/CashierShiftStatus.cs` | `sales.CashierShifts.ShiftStatus` | Open=1, Closing=2, Closed=3 | Match |
| CashDrawerTransactionType | `src/Branch/Branch.Domain/Pos/Shifts/CashDrawerTransactionType.cs` | `sales.CashDrawerTransactions.TransactionType` | OpeningFloat=1, CashSale=2, CashRefund=3, CashIn=4, CashOut=5, ApprovedAdjustment=6 | Match |
| SuspendedSaleStatus | `src/Branch/Branch.Domain/Pos/Sales/SuspendedSaleStatus.cs` | `sales.SuspendedSales.SuspendedStatus` | Suspended=1, Resumed=2, Cancelled=3 | Match |
| SalesInvoiceStatus | `src/Branch/Branch.Domain/Pos/Sales/SalesInvoiceStatus.cs` | `sales.SalesInvoices.InvoiceStatus` | Draft=1, Completed=2, Cancelled=3 | Match |
| SalesReturnStatus | `src/Branch/Branch.Domain/Pos/Sales/SalesReturnStatus.cs` | `sales.SalesReturns.ReturnStatus` | Requested=1, PendingInspection=2, Inspected=3, DispositionPending=4, Completed=5, Rejected=6 | Match |
| PaymentTransactionStatus | `src/Branch/Branch.Domain/Pos/Payments/PaymentTransactionStatus.cs` | `payments.PaymentTransactions.TransactionStatus` | Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5 | Match |
| PaymentSourceType | `src/Branch/Branch.Domain/Pos/Payments/PaymentSourceType.cs` | Branch `payments.PaymentTransactions.SourceType` | PosInvoice=1 | Match — Branch subset only |
| PaymentConfirmationSource | `src/Branch/Branch.Domain/Pos/Payments/PaymentConfirmationSource.cs` | Branch `payments.PaymentTransactions.ConfirmationSource` | CashierRecorded=1 | Match — Branch subset only |

| Branch `SalePaymentAllocationStatus` | `src/Branch/Branch.Domain/Pos/Sales/SalePaymentAllocation.cs` | Branch `sales.SalePaymentAllocations.AllocationStatus` | Pending=1, Confirmed=2, Failed=3, Reversed=4 | Match |
| Branch `InventoryQuarantineReason` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryQuarantine.cs` | Branch `inventory.InventoryQuarantines.QuarantineReason`; Central read-only projection | Damaged=1, Expired=2, NearExpiryHold=3, Other=4 | Match |
| Branch `InventoryQuarantineStatus` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryQuarantine.cs` | Branch `inventory.InventoryQuarantines.QuarantineStatus`; Central read-only projection | Active=1, ReleasedToSellable=2, DisposalRequested=3, Disposed=4 | Match |
| Branch `InventoryDisposalRequestStatus` | `src/Branch/Branch.Domain/Inventory/Quarantines/InventoryDisposalRequest.cs` | Branch-originated `inventory.InventoryDisposalRequests.RequestStatus`; Central synchronized copy | Submitted=1, UnderReview=2, Approved=3, Rejected=4 | Match |

### 18.1 Required named CHECK constraints

The exact names and predicates for the existing Domain enum fields are specified in the relevant TD-32 physical supplements. Central and Branch payment SourceType/ConfirmationSource CHECK predicates intentionally differ because they have different owning code contracts. Nullable ReleaseReason permits NULL and restricts non-NULL values to its four approved members.

### 18.2 Audit limitations and next gate

1. All 19 existing persisted Domain enum declarations listed above match TD-34; this is not proof that every numeric field in the repository has been inventoried.
2. The current audit found no numeric-value mismatch in these existing Domain enum declarations. No source enum code changes are required in this PR.
3. The repository still has no Central Domain modules for Organization/Access, Procurement, Online Commerce, CRM or Fulfillment. Their enum work remains deferred until the owning modules are introduced.
4. The next verification is to implement and test these named SQL CHECK constraints against SQL Server 2025, then continue the remaining TD-34 registry families not covered by Sections 17–19.
5. No DbContext, EF persistence, DDL or migration is authorized by this audit. The full Branch schema approval and final Central/Branch reconciliation gates remain unchanged.


## 19. Physical numeric-code parity audit — 2026-12-02

This audit is the hand-off from numeric catalogue approval to physical implementation reconciliation. It does not claim SQL constraints or EF mappings have been implemented. Confirmed named constraints, unnamed CHECK gaps, the current Domain enum inventory (19 declarations, including the four additional declarations added in this audit) and missing Branch SQL integration coverage are recorded in Section 6.

### 19.1 Required closure sequence

1. Build one machine-reviewable manifest from TD-34 containing every code family, symbolic member, numeric value, owning database, schema/table/column, and whether the field is a Domain-owned enum, integration projection or presentation/infrastructure code.
2. Reconcile every manifest row against its authoritative TD-15 through TD-23 source and applicable TD-32 physical supplement. Do not infer ownership from matching labels or numeric values.
3. Assign a deterministic `CK_<Table>_<Column>_Code` name and exact allowlist predicate for every persisted enum-like code column. Where a compound CHECK also encodes state-dependent nullability or actor/time requirements, keep the code allowlist separately named.
4. Record each duplicated Central/Branch projection contract: source owner, destination field, exact code family, allowed values and unknown-code handling. Do not copy a Central-only code into a Branch enum unless Branch Domain owns that meaning.
5. Add/update Domain enums only for codes consumed by that bounded context. Preserve existing values; never renumber. Every new enum must include Arabic XML summary/member documentation consistent with repository conventions.
6. Add a Branch SQL Server integration-test project or explicitly approved shared SQL integration harness. Test actual SQL Server 2025 constraints, not EF Core InMemory.
7. Add automated registry-to-Domain and registry-to-SQL parity checks to CI. Fail when a registry code is missing, extra, unexpectedly duplicated or numerically different.
8. Only after manifest, named constraints, Domain/projection ownership and integration tests are reconciled may the physical schema package be submitted for final Central/Branch sign-off. This remains separate from permission to generate DbContexts and migrations.

### 19.2 Current implementation boundary

The repository currently contains domain model and specification work, but no complete EF persistence/DbContext/migration implementation. The 2026-12-02 source audit identified four additional existing Domain enum declarations omitted from the initial 15-row inventory: SalePaymentAllocationStatus, InventoryQuarantineReason, InventoryQuarantineStatus and InventoryDisposalRequestStatus. Their existing numeric members are now included in TD-34 §18 and TD-35 §2. No C# enum or numeric value was changed.\n\nThis audit authorizes documentation and reconciliation only. It does not authorize creating BranchDbContext, CentralDbContext, EF configurations, migrations or partial database schemas. Existing final physical-schema approval gates remain in force.


### 19.3 Current Domain-to-physical mapping companion

The current 19 persisted Domain enum declarations are mapped to their source files, logical physical columns, values, ownership boundaries and proposed deterministic CHECK names in [TD-35 — Domain-to-Physical Numeric Code Parity Matrix](35-domain-physical-code-parity-matrix.md). TD-35 is an audit baseline only: proposed constraint names are not implemented constraints, and SQL Server metadata/integration verification remains outstanding.


### 19.4 Physical CHECK source index

[TD-36 — Physical CHECK Constraint Source Index](36-physical-check-constraint-source-index.md) consolidates the named CHECK references extracted from TD-32A through TD-32M, preserving source file and line number. It is a design-source index, not evidence of deployed SQL constraints. The next step is to normalize each entry by database/table/column and classify code allowlists separately from non-code invariants, then verify the actual constraints through SQL Server 2025 metadata and positive/negative integration tests.


### 19.5 Structured physical CHECK source manifest

[TD-37 — Physical CHECK Source Manifest](37-physical-check-source-manifest.csv) contains 285 current source references expanded to one row per named constraint occurrence (261 distinct constraint names), with source document, exact source line, constraint name, provisional category and original source statement. The category is deliberately heuristic: any row marked `CodeAllowlistCandidate` still requires semantic review because compound CHECKs may include non-code invariants. The CSV is a review aid, not an implementation/deployment inventory.


### 19.6 Normalized code-family physical mapping

[TD-38 — Code-Family Physical Mapping CSV](38-code-family-physical-mapping.csv) consolidates 212 source-grounded mapping rows into `CodeFamily → PhysicalColumn → ConstraintName → Predicate` records. It preserves Central/Branch copies separately and uses the exact family labels from TD-34. Where a source document did not include a database-scope cell, the scope is recorded from the owning TD-32 supplement; verify it against the full table ownership section before DDL. This manifest is still a design mapping and does not prove SQL deployment or constraint trust.


### 19.7 TD-34 registry-family coverage audit

[TD-39 — Registry Family Coverage CSV](39-registry-family-coverage.csv) compares 182 registry family labels from Sections 2, 8–16 and 20–22, including the newly approved Product Catalog families (including the separately approved TD-20 WeightSource code) against the normalized TD-38 physical mapping. All 182 have at least one physical mapping row after 11 explicit label aliases are reconciled. The aliases preserve the source family identity; they do not merge distinct code families. This is a specification-coverage result only: each mapped constraint still requires SQL Server implementation/metadata verification and semantic review of the predicate.


## 20. Inventory quarantine and disposal code families — OWNER APPROVED (2026-12-02)

The owner approves recording the four complete code families already explicitly enumerated in TD-32L. This closes the registry-coverage gap identified by comparing TD-34 with the physical mapping manifest. Approval is at the numeric-registry level only; TD-32L remains subject to its detailed schema review and the final TD-32/Central-Branch approval gates.

| Code family | Approved mapping | Physical owner / column | Required named SQL CHECK |
|---|---|---|---|
| QuarantineReason | Damaged=1, Expired=2, NearExpiryHold=3, Other=4 | Branch and Central projection `inventory.InventoryQuarantines.QuarantineReason` | `CK_InventoryQuarantines_QuarantineReason_Code`: `QuarantineReason IN (1,2,3,4)` |
| QuarantineStatus | Active=1, ReleasedToSellable=2, DisposalRequested=3, Disposed=4 | Branch and Central projection `inventory.InventoryQuarantines.QuarantineStatus` | `CK_InventoryQuarantines_QuarantineStatus_Code`: `QuarantineStatus IN (1,2,3,4)` |
| InventoryDisposalRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4 | Branch-originated and Central copy `inventory.InventoryDisposalRequests.RequestStatus` | `CK_InventoryDisposalRequests_RequestStatus_Code`: `RequestStatus IN (1,2,3,4)` |
| InventoryDisposalDecision | Approve=1, Reject=2 | Central `inventory.InventoryDisposalDecisions.Decision` | `CK_InventoryDisposalDecisions_Decision_Code`: `Decision IN (1,2)` |

### 20.1 Semantic and ownership safeguards

1. `QuarantineReason` classifies why a quantity was quarantined. `Other=4` requires a non-empty reason description under TD-32L; this explanatory-text rule is separate from the numeric allowlist.
2. `QuarantineStatus` is the lifecycle of an individual quarantine record. It is not `InventoryBatchStatus`; partial quarantine must not change the entire batch status.
3. `InventoryDisposalRequestStatus` describes the request lifecycle. `InventoryDisposalDecision` is the separate, Central-owned final approval/rejection outcome. Neither status implies that physical disposal has occurred.
4. Central quarantine/disposal rows are synchronized projections or approval records according to TD-32L ownership. Branch remains authoritative for physical stock execution and movement posting.
5. These numeric mappings do not authorize new Domain enums, SQL DDL, EF persistence, DbContexts or migrations. The exact physical implementation remains gated by the full TD-32 review and final Central/Branch reconciliation.


### 19.8 Registry-to-physical predicate value comparison

[TD-40 — Code Value / Predicate Parity CSV](40-code-value-predicate-parity.csv) compares the numeric members in TD-34 with the numeric allowlist values in every TD-38 physical mapping row. The current comparison covers 207 physical rows across 182 registry families: **207/207 match; no numeric-set mismatches were found**. The two intentionally Branch-scoped payment subsets are compared against their Branch-only value sets. This is a static comparison of design documents, not SQL Server execution evidence; actual named constraints must still be implemented, enabled, trusted and tested against SQL Server 2025.

## 21. Branch access snapshot permission result catalogue — OWNER APPROVED (2026-12-02)

The owner approves a dedicated final-result catalogue for Branch `org.BranchAccessSnapshotPermissions.Effect`:

| Value | Meaning |
|---|---|
| Granted=1 | The permission is allowed after Central evaluates role permissions, employee grants/revocations, Branch assignment and applicable context. |
| Denied=2 | The permission is explicitly denied as the final effective result. |

This catalogue is not `EmployeePermissionGrantEffect`. Central `Grant=1` and `Revoke=2` describe permission-change operations and remain exclusive to `org.EmployeePermissionGrants.Effect`; they must not be reused for the Branch snapshot result. A permission absent from the active Branch snapshot is denied by default. The Branch physical column requires `CK_BranchAccessSnapshotPermissions_Effect_Code` with `Effect IN (1,2)`.

This approval closes the owner-choice gap for this catalogue only. It does not authorize EF Core mapping, DDL, DbContexts, migrations or deployment. SQL Server 2025 positive/negative constraint tests and metadata verification remain required under TD-36 and the existing physical-schema approval gates.


## 6.4 Audit reconciliation note — 2026-12-02

The original 15-enum inventory in §5 and the initial 15-enum statement in §6.3 are historical baseline counts and are superseded by the 19-enum source audit in §18. The current complete enumerated source list and physical mappings are in TD-34 §18 and TD-35 §2. This reconciliation changes documentation only; it does not introduce Domain enums for Central modules that do not yet exist.


## 22. Product Catalog code assignments — OWNER APPROVED (2026-12-02)

The owner approves the following stable numeric assignments. Values are local to each code family and are never renumbered or reused.

| Code family | Approved mapping | Physical owner / column |
|---|---|---|
| ProductBranchAvailabilityStatus | Permitted=1, NotPermitted=2 | Central and Branch projection `catalog.ProductBranchAvailability.AvailabilityStatus` |
| ProductBarcodeType | EAN13=1, EAN8=2, UPCA=3, UPCE=4, ITF14=5, Code128=6, GS1_128=7, QRCode=8, GS1DataMatrix=9 | Central and Branch projection `catalog.ProductBarcodes.BarcodeType` |
| ProductMediaType | Image=1 | Central and Branch projection `catalog.ProductMedia.MediaType` |
| ProductRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4, ReturnedForCorrection=5 | Branch-origin and Central-copy `catalog.ProductRequests.RequestStatus` |
| ProductRequestDecision | Approve=1, Reject=2, ReturnForCorrection=3 | Central `catalog.ProductRequestDecisions.Decision` |

### 22.1 Required physical CHECK mapping

| Physical owner / column | Required named SQL CHECK | Exact predicate |
|---|---|---|
| `catalog.ProductBranchAvailability.AvailabilityStatus` | `CK_ProductBranchAvailability_AvailabilityStatus_Code` | `AvailabilityStatus IN (1,2)` |
| `catalog.ProductBarcodes.BarcodeType` | `CK_ProductBarcodes_BarcodeType_Code` | `BarcodeType IN (1,2,3,4,5,6,7,8,9)` |
| `catalog.ProductMedia.MediaType` | `CK_ProductMedia_MediaType_Code` | `MediaType IN (1)` |
| `catalog.ProductRequests.RequestStatus` | `CK_ProductRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
| `catalog.ProductRequestDecisions.Decision` | `CK_ProductRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |

The ProductRequests predicate applies independently to the Branch-origin table and Central review copy. These are registry/design approvals only; Domain enum creation is deferred until a Product Catalog Domain use case consumes each code family. SQL Server CHECK implementation and positive/negative tests remain separate.

### 22.2 Scope safeguards

Barcode types are a closed initial list. EAN-13, EAN-8, UPC-A, UPC-E and ITF-14 use their applicable GTIN validation. GS1-128 and GS1 DataMatrix require GS1 Application Identifier parsing and GTIN validation when AI (01) is present. Code 128 and QR Code are general-purpose formats and do not receive blanket GTIN validation. Preserve leading zeros and symbology-specific data; canonicalization trims surrounding whitespace only.

ProductMedia metadata is specified in TD-32B §12 and TD-16 §3.10: ContentType nvarchar(100) NOT NULL, SizeBytes bigint NOT NULL and >0, Sha256Hash binary(32) NOT NULL, OriginalFileName nvarchar(255) NULL. MediaType Image=1 is distinct from concrete MIME ContentType.

## 23. Explicit exemption: durable messaging technical code families — OWNER DECIDED (2026-12-08)

The following five durable messaging code families are **explicitly exempt** from this registry and from TD-38 / TD-39 / TD-40 business code-family and code-value parity coverage. This exemption is a recorded owner decision responding to TD-51 F-51-02; it is not an omission and it does not remove any approved constraint.

| Exempted technical family | Physical column(s) | Authoritative values | Named CHECK |
|---|---|---|---|
| SourceSystem | `sync.OutboxMessages.SourceSystem`, `sync.InboxMessages.SourceSystem` | TD-12 §4: `1 = Central`, `2 = Branch` | `CK_OutboxMessages_SourceSystem_Code`, `CK_InboxMessages_SourceSystem_Code` (TD-12 §10.1) |
| Outbox DeliveryStatus | `sync.OutboxMessages.DeliveryStatus` | TD-12 §4: `0 = Pending`, `1 = Leased`, `2 = Acknowledged`, `3 = Quarantined` | `CK_OutboxMessages_DeliveryStatus_Code` (TD-12 §10.1) |
| Inbox ProcessingStatus | `sync.InboxMessages.ProcessingStatus` | TD-12 §4: `0 = Received`, `1 = Processing`, `2 = Applied`, `3 = Rejected`, `4 = Quarantined` | `CK_InboxMessages_ProcessingStatus_Code` (TD-12 §10.1) |
| BranchCommand CommandStatus | `sync.BranchCommands.CommandStatus` | TD-12 §4: `0 = Pending`, `1 = Leased`, `2 = Acknowledged`, `4 = Quarantined` (`3` reserved, never written) | `CK_BranchCommands_CommandStatus_Code` (TD-12 §10.1) |
| SyncCheckpoint Direction | `sync.SyncCheckpoints.Direction` | TD-12 §4: `1 = CentralToBranch`, `2 = BranchToCentral` | `CK_SyncCheckpoints_Direction_Code` (TD-12 §10.1) |

**Rationale:** these are transport and worker runtime-state codes, not business code families. No Domain enum exists or is planned for them; they do not represent approved business meanings consumed by the Domain layer, and no Domain parity test targets them. Their numeric values are technical contracts whose authority is TD-12 §4, and their database enforcement is the named CHECK registry in TD-12 §9.2 and §10.1.

**Effect of the exemption:** no rows are added to TD-38, TD-39 or TD-40; their approved counts and the parity tests asserting them remain unchanged. No value is renumbered, no constraint name is changed, and no Domain enum is created. Rule 4 of §1 above continues to apply to every business code family; this section only records which technical families are out of its scope. SQL Server 2025 positive/negative execution evidence for the named CHECKs is recorded under Phase 6a (PR #294, 2026-12-12).
