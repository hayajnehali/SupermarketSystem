# TD-34 — Stable Numeric Code Registry (Audit Draft)

**Status:** Draft audit baseline. This is not approval of new numeric assignments and does not authorize DDL or migrations.

## 1. Rules

1. Persisted numeric codes are stable contract values. Never renumber or reuse an assigned value.
2. A symbolic label in a schema table is not a numeric assignment.
3. Never infer values from alphabetical order, UI order, declaration order or an unrelated enum.
4. Every persisted code field ultimately needs an owning table/column, catalogue, matching Domain representation where applicable, named SQL CHECK constraint and parity tests.
5. Domain enums and SQL CHECK constraints must accept the same set and reject unknown values.
6. A tinyint sequence/count/attempt field is not an enum.
7. Cross-database projections preserve the source code meaning; they do not silently define another catalogue.
8. SupplierPaymentMethod and Branch DeviceType/DeviceStatus remain explicit blockers. No values are proposed here.

## 2. Numeric assignments already explicit in approved sources

These are recorded from existing sources, not newly assigned here.

| Code family / logical field | Existing values | Source |
|---|---|---|
| Identity AccountType | Employee=1, Customer=2 | TD-32A |
| Identity Result | Success=1, Failure=2, LockedOut=3 | TD-32A |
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
| StockTransferBranchEventType | DispatchApplied=1, ReceiptApplied=2, DifferenceObserved=3 | TD-32L |
| StockIncreaseRequestStatus | Submitted=1, UnderReview=2, Approved=3, Rejected=4, Cancelled=5, Closed=6 | TD-32L |
| StockIncreaseRequestDecision | Approve=1, Reject=2, Adjust=3 | TD-32L |
| AllocationType | DecreaseExistingBatch=1, IncreaseExistingBatch=2, IncreaseNewAdjustmentBatch=3 | TD-32M |
| CostBasisCode | SupplierEvidence=1, TransferEvidence=2, CentralApprovedValuation=3 | TD-32M |

**Scoping cautions**
- Branch PaymentSourceType currently contains PosInvoice=1 only. TD-21 separately names POSInvoice/OnlineOrder for payment transactions. Do not assume these are the same enum owner or a complete catalogue.
- Branch PaymentConfirmationSource currently contains CashierRecorded=1 only. TD-21 also names CentralProviderVerified. Resolve bounded-context ownership before changing Domain.
- TD-32L assigns numeric values to many inventory concepts that TD-18 leaves symbolic. Those mappings must be reflected consistently in Branch Domain and Central projections where the same contract is used.
- TD-32L/32M preserve MovementType 1–11 and add QuarantineRelease=12.

## 3. Symbolic tinyint fields still lacking a complete numeric catalogue

Unless an explicit assignment is recorded in Section 2, the following fields remain UNASSIGNED. The labels below are the symbolic values in the detailed schema contracts; no numbers are inferred.

### TD-17 — Procurement
- The complete enumerated TD-17 numeric assignments are owner-approved in Section 13 (2026-12-01); implementation remains subject to physical-schema and Domain/SQL parity gates.
- SupplierStatus is already assigned as Pending=1, Approved=2, Suspended=3 (TD-32C / registry Section 2).
- Supplier PaymentStatus is already assigned as Draft=1, Approved=2, Executed=3, Failed=4, Reversed=5 (TD-32C).
- SupplierPaymentMethod remains an explicit blocker until its complete approved catalogue is defined; ReturnReason also remains unassigned because its approved reason catalogue is not enumerated.

### TD-18 — Inventory
- Stocktake, assignment, variance, session-event and acknowledgement code families have assignments in TD-32L (Section 2).
- Transfer status/events, Branch role/events have assignments in TD-32L (Section 2).
- QuarantineReason: Damaged=1 / Expired=2 / NearExpiryHold=3 / Other=4; QuarantineStatus: Active=1 / ReleasedToSellable=2 / DisposalRequested=3 / Disposed=4 (TD-32L).
- Disposal RequestStatus: Submitted=1 / UnderReview=2 / Approved=3 / Rejected=4; Decision: Approve=1 / Reject=2 (TD-32L).
- AlertImportance still needs an explicit mapping.
- CountSequence and RecountSequence are sequence fields, not enum catalogues.

### TD-19 — Pricing and promotions
- VersionStatus: Draft / Approved / Published / Superseded.
- PromotionScope: ProductLevel / BasketLevel; PromotionStatus: Draft / Approved / Scheduled / Active / Expired / Deactivated.
- CombinationMode: ExclusiveBest / ExplicitStack.
- LogicalOperator and Operator are assigned in TD-32F (Section 2).
- ConditionType: ProductMatch=1, CategoryMatch=2, MinimumQuantity=3, MinimumBasketAmount=4 (TD-32F approved physical catalogue).
- RewardType: PercentageDiscount=1, FixedMonetaryDiscount=2, FixedUnitPrice=3, FreeBonusQuantity=4 (TD-32F approved physical catalogue).
- CouponStatus: Draft / Active / Suspended / Expired.
- TransactionType: POSInvoice / OnlineOrder.
- RedemptionStatus: Applied / Reversed / Rejected.

### TD-20 — POS, sales and returns
- ValueType is assigned in TD-32B (Section 2); use the shared catalogue.
- DiscountSourceType: ProductPromotion / BasketPromotion / Coupon.
- Payment allocation status: Pending / Confirmed / Failed / Reversed.
- PrintType: Original / Reprint.
- POS RequestStatus: Submitted / Approved / Rejected; Decision: Approve / Reject.
- InspectionOutcome: Sellable / QuarantineOrReview / DamagedOrExpired.
- DispositionType: ReturnToSellableStock / Quarantine / AwaitCentralDisposalApproval.

### TD-21 — Payments and refunds
- ProviderStatus: Pending / Active / Suspended.
- MethodType: Cash / Electronic; IntegrationMode: CashierRecorded / CentralProvider.
- Payment SourceType: POSInvoice / OnlineOrder; ConfirmationSource: CashierRecorded / CentralProviderVerified.
- Payment attempt AttemptStatus: Created / Pending / Confirmed / Failed / TimedOut.
- Webhook ProcessingStatus: Received / Verified / Processed / Rejected / Failed.
- Refund SourceType: POSReturn / OnlineOrderReturn / PaidInvoiceCancellation.
- RefundStatus: Requested / PendingApproval / Processing / PartiallyRefunded / Completed / Failed / Cancelled.
- Refund exception RequestStatus: Submitted / Approved / Rejected; Decision: Approve / Reject.
- ReconciliationStatus: Imported / Matching / Matched / Difference / Reviewed / Closed.
- Reconciliation MatchStatus: Matched / MissingInSystem / MissingInProvider / AmountMismatch / Duplicate.
- Reconciliation ResolutionStatus: Open / Resolved / AcceptedDifference.

### TD-22 — Online commerce, CRM and fulfillment
- CustomerStatus: PendingVerification / Active / Suspended / Merged; VerificationStatus: Pending / Verified / Expired / Failed / Locked.
- Customer merge ResolutionStatus: Proposed / Approved / Rejected / Completed.
- CartStatus: Active / ConvertedToOrder / Abandoned.
- Order SourceType: OnlineStore / BranchCreatedPaidPickup; FulfillmentType: Delivery / BranchPickup.
- OrderStatus: PendingPayment / Confirmed / Preparing / Ready / OutForDelivery / Delivered / PickupCompleted / Cancelled / Disputed / Closed.
- ReservationStatus: Pending / Accepted / PaymentConfirmed / Released / Expired / Rejected.
- ReleaseReason: PaymentExpired / Cancelled / FulfillmentConsumed / CentralDecision.
- Delivery/free-delivery ConditionType: Central-approved condition catalogue.
- CancellationStage: BeforePreparation / AfterPreparationStarted.
- Cancellation RequestStatus: Submitted / Approved / Rejected; Decision: Approve / Reject.
- ProductDisposition: AwaitBranchReturnInspection / ReturnToSellableAfterInspection / Quarantine / OtherApprovedDisposition.
- TaskType: Picking / Delivery / Pickup; TaskStatus: Assigned / InProgress / Blocked / Completed / Cancelled.
- ExceptionType: Unavailable / Damaged / BarcodeMismatch / Other; ExceptionStatus: Submitted / UnderCentralReview / Resolved.
- Fulfillment Decision and ApprovedOutcome: Central-approved outcome catalogues.
- NotificationType: order status event type; Channel: Website / Email; NotificationStatus: Pending / Sent / Failed; DeliveryStatus: Sent / Failed.
- Loyalty AccountStatus: Active / Suspended.
- Loyalty TransactionType: Earn / Redeem / Expire / EarnReversal / RedeemReversal / Adjustment.
- Loyalty SourceType: POSInvoice / OnlineOrder / SalesReturn / Expiry / CentralAdjustment.
- Loyalty LotStatus: Active / PartiallyConsumed / Exhausted / Expired / Reversed.
- Loyalty AllocationType: Redeem / Restore / Reverse.
- ComplaintCategory: stable category catalogue; ComplaintStatus: New / Assigned / InProgress / WaitingCustomer / Resolved / Closed.
- Complaint ActionType: Note / StatusChanged / Contacted / Resolved / Reopened / Closed.
- SessionStatus: Started / InProgress / Blocked / Completed.
- LineStatus: Pending / Matched / Mismatch / Unavailable / Completed; ScanResult: Match / Mismatch / UnknownBarcode.
- AssignmentStatus: Assigned / Accepted / InProgress / Completed / Cancelled.
- Delivery AttemptStatus: Delivered / Failed. AttemptNumber is a count constrained to 1, not an enum.
- VerificationMethod: ManualDocumentOrIdentityCheck; HandoverStatus: Completed / Rejected.
- ReturnStatus: Expected / Received / InspectionPending / Inspected / Closed.
- InspectionOutcome: Sellable / QuarantineOrReview / DamagedOrExpired.
- DisputeStatus: Submitted / UnderReview / Accepted / Rejected / Closed; Decision: Accept / Reject.
- RetentionDurationUnit: Hours / Days.
- Retention CaseStatus: Waiting / AwaitingCentralDecision / Decided / Closed; Decision and ProductDisposition use Central-approved catalogues.

### TD-23 — Operations, maintenance, alerts, audit and reporting
- Expense RequestStatus: Submitted / UnderReview / ReturnedForCorrection / Approved / Rejected / Executed / Reviewed.
- DocumentStage: Quotation / ProForma / FinalInvoice / PaymentProof / OtherApproved.
- Expense Decision: Approve / Reject / ReturnForCorrection; ExecutionStatus: SubmittedForReview / Reviewed / ReturnedForCorrection.
- DepositStatus: Expected / Received / Difference / Banked / Reviewed / Closed.
- AssetType: POSDevice / Printer / Scale / NetworkDevice / Refrigerator / Other; AssetStatus: Active / OutOfService / Retired.
- Maintenance Urgency: Low / Normal / High / Critical.
- Maintenance RequestStatus: Submitted / UnderReview / Assigned / InProgress / AwaitingBranchConfirmation / AwaitingCentralReview / Closed / Rejected.
- AssignmentStatus: Assigned / Reassigned / Completed / Cancelled.
- DocumentType: FaultPhoto / FaultVideo / TechnicianReport / Invoice / Other.
- Maintenance EventType: Submitted / Reviewed / Assigned / Reassigned / WorkReported / BranchConfirmed / CentralClosed / Rejected.
- Alert Importance: Info / Low / Medium / High / Critical; AlertStatus: New / Assigned / Acknowledged / Resolved / Closed.
- RecipientStatus: Pending / Delivered / Acknowledged / Resolved.
- Notification Channel: InApp / Email / MobilePush; DeliveryStatus: Pending / Sent / Failed.
- Alert ActionType: Note / FollowUp / Escalated / Resolved.
- Audit ActorType: Employee / Customer / Service / System; Source: Central / Branch / API / Worker; Outcome: Success / Rejected / Failed.
- Security EventType: FailedLogin / UnusualDevice / UnusualLocation / SuspiciousActivity / DeviceRevoked / Other.
- Security Severity: Low / Medium / High / Critical; Source: Central / Branch.
- ReviewStatus: New / UnderReview / Reviewed / Closed; ReviewOutcome: Benign / ConfirmedSuspicious / Escalated / Other.
- Report RunStatus: Queued / Running / Completed / Failed.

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

This draft does not claim every numeric code above already has a named SQL CHECK constraint in every owning database.

Explicit CHECK coverage visible in inspected sources:
- TD-18: LocationType, BatchStatus, MovementType and ReservationStatus.
- TD-20: ShiftStatus, CashDrawer TransactionType, SuspendedStatus, InvoiceStatus and SalesReturnStatus.
- TD-32L: extensive checks for inventory projections and stock workflows, including stocktake, variance, transfer, quarantine, disposal, reservation and movement.
- TD-32B: typed ProductAttribute value-group checks; ValueType is mapped numerically but is not itself the row-local typed-value CHECK.
- TD-32F: operator/logical-operator mappings; full per-column SQL CHECK inventory still needs verification.
- TD-32A, TD-32C, TD-32D, TD-32G, TD-32H, TD-32I, TD-32J, TD-32K and TD-32M: complete mapping/constraint parity still needs verification against physical DDL mappings.

Required tests before closing the registry:
1. Reflection-based test compares persisted Domain enum numeric values to the registry.
2. Architecture test rejects duplicate values within a code family unless explicitly documented as aliases.
3. SQL Server 2025 integration tests prove each named CHECK accepts assigned values and rejects unknown values.
4. Cross-database projection tests prove the same code preserves its meaning and value.
5. CI verifies registry-to-Domain and registry-to-SQL parity. EF Core InMemory is not a substitute for SQL CHECK behavior.

## 7. Open decisions and blockers

1. Approve the complete SupplierPaymentMethod catalogue before DDL.
2. Define approved DeviceType and DeviceStatus catalogues for Branch device projections.
3. Resolve PaymentSourceType and PaymentConfirmationSource ownership/parity between Branch and Central.
4. Approve the remaining unassigned symbolic catalogues in Section 3 as one consolidated batch; the completed TD-17 numeric families in Section 13 are already owner-approved. No values are inferred for incomplete catalogues.
5. Complete authoritative table/column mapping and named SQL CHECK inventory for every code field.
6. Add or map Domain enums for code fields consumed by Domain logic; do not create meaningless enums for presentation-only or integration-owned codes without a domain owner.
7. Execute SQL Server 2025 parity tests before declaring this registry closed.

## 8. Sequencing guard

This is an audit baseline only. It does not approve new numeric values, authorize migrations, or close final Central/Branch schema reconciliation. BranchDbContext, Branch persistence and migrations remain blocked until every Branch physical schema group and the final Central/Branch projection reconciliation are approved.


## 8. Numeric assignment proposal — TD-23 (NOT APPROVED)

This section proposes numeric identities for the existing symbolic TD-23 values only. It does not change the approved contract. Every mapping below is a proposal for owner review; no DDL, Domain enum or migration may consume it until explicit approval. Values are local to each code family and intentionally start at 1. The order follows the symbolic order in TD-23, not alphabetical sorting.

| TD-23 code family | Proposed mapping | Owning schema area |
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

### TD-23 proposal constraints and review notes

1. AlertImportance and SecuritySeverity are separate code families even though their labels overlap; their meanings and owners differ.
2. AlertNotificationChannel is separate from any customer-notification channel in TD-22. The TD-23 values include MobilePush; TD-22 customer order notifications are Website/Email only.
3. AuditSource and SecuritySource are separate families. Their current symbolic sets differ (Audit includes API/Worker; Security only Central/Branch).
4. ExpenseDecision and MaintenanceRequestStatus are distinct from similarly named decision/status fields in other bounded contexts.
5. These are numeric proposals only. Before approval, verify exact table/column names, existing Domain enum declarations, physical SQL CHECK names and projection ownership against TD-23/TD-32J. Do not copy these numbers into implementation before approval.
6. No code family above has been represented as approved by this proposal. The existing TD-23 schema remains the source for the symbolic values.


## 9. Numeric assignment proposal — TD-22 (NOT APPROVED)

The following values are proposals only for the symbolic TD-22 catalogues. They do not alter the approved contract and must not be consumed by Domain, SQL DDL, CHECK constraints or migrations until explicitly approved. Values are local to each owning code family; repeated numbers across families are intentional.

| TD-22 code family | Proposed mapping | Owning area |
|---|---|---|
| CustomerStatus | PendingVerification=1, Active=2, Suspended=3, Merged=4 | Customer |
| CustomerVerificationStatus | Pending=1, Verified=2, Expired=3, Failed=4, Locked=5 | Customer verification |
| CustomerMergeResolutionStatus | Proposed=1, Approved=2, Rejected=3, Completed=4 | Customer merge |
| CartStatus | Active=1, ConvertedToOrder=2, Abandoned=3 | Cart |
| OrderSourceType | OnlineStore=1, BranchCreatedPaidPickup=2 | Orders |
| FulfillmentType | Delivery=1, BranchPickup=2 | Fulfillment |
| OrderStatus | PendingPayment=1, Confirmed=2, Preparing=3, Ready=4, OutForDelivery=5, Delivered=6, PickupCompleted=7, Cancelled=8, Disputed=9, Closed=10 | Orders |
| OrderReservationStatus | Pending=1, Accepted=2, PaymentConfirmed=3, Released=4, Expired=5, Rejected=6 | Reservations |
| ReservationReleaseReason | PaymentExpired=1, Cancelled=2, FulfillmentConsumed=3, CentralDecision=4 | Reservations |
| DeliveryConditionType | Central-approved catalogue required; no numeric values proposed | Delivery pricing |
| CancellationStage | BeforePreparation=1, AfterPreparationStarted=2 | Cancellation |
| CancellationRequestStatus | Submitted=1, Approved=2, Rejected=3 | Cancellation |
| CancellationDecision | Approve=1, Reject=2 | Cancellation |
| ProductDisposition | AwaitBranchReturnInspection=1, ReturnToSellableAfterInspection=2, Quarantine=3, OtherApprovedDisposition=4 | Fulfillment returns |
| FulfillmentTaskType | Picking=1, Delivery=2, Pickup=3 | Fulfillment tasks |
| FulfillmentTaskStatus | Assigned=1, InProgress=2, Blocked=3, Completed=4, Cancelled=5 | Fulfillment tasks |
| FulfillmentExceptionType | Unavailable=1, Damaged=2, BarcodeMismatch=3, Other=4 | Fulfillment exceptions |
| FulfillmentExceptionStatus | Submitted=1, UnderCentralReview=2, Resolved=3 | Fulfillment exceptions |
| NotificationType | Order-status event catalogue; symbolic members must be enumerated in TD-22 before numeric assignment | Customer notifications |
| CustomerNotificationChannel | Website=1, Email=2 | Customer notifications |
| CustomerNotificationStatus | Pending=1, Sent=2, Failed=3 | Customer notifications |
| CustomerNotificationDeliveryStatus | Sent=1, Failed=2 | Customer notification delivery |
| LoyaltyAccountStatus | Active=1, Suspended=2 | Loyalty |
| LoyaltyTransactionType | Earn=1, Redeem=2, Expire=3, EarnReversal=4, RedeemReversal=5, Adjustment=6 | Loyalty |
| LoyaltySourceType | POSInvoice=1, OnlineOrder=2, SalesReturn=3, Expiry=4, CentralAdjustment=5 | Loyalty |
| LoyaltyLotStatus | Active=1, PartiallyConsumed=2, Exhausted=3, Expired=4, Reversed=5 | Loyalty |
| LoyaltyAllocationType | Redeem=1, Restore=2, Reverse=3 | Loyalty |
| ComplaintCategory | Stable category catalogue not enumerated; no numeric values proposed | CRM complaints |
| ComplaintStatus | New=1, Assigned=2, InProgress=3, WaitingCustomer=4, Resolved=5, Closed=6 | CRM complaints |
| ComplaintActionType | Note=1, StatusChanged=2, Contacted=3, Resolved=4, Reopened=5, Closed=6 | CRM complaints |
| CustomerSessionStatus | Started=1, InProgress=2, Blocked=3, Completed=4 | Customer sessions |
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

### TD-22 proposal constraints and unresolved catalogues

1. `DeliveryConditionType`, `NotificationType` and `ComplaintCategory` are intentionally left without numeric assignments because their symbolic catalogues are not enumerated sufficiently to define a stable closed set.
2. `OrderReservationStatus` is distinct from stock reservation status in TD-18. Do not share one enum merely because both use the word Reservation.
3. `ProductDisposition` and `ReturnInspectionOutcome` are different concepts: one records the authorized destination/disposition, the other records the inspection finding.
4. `FulfillmentTaskStatus`, `FulfillmentAssignmentStatus` and `DeliveryAttemptStatus` are separate lifecycle contracts.
5. `CustomerNotificationChannel` is separate from TD-23 AlertNotificationChannel. TD-22 currently specifies Website/Email, while TD-23 alert delivery specifies InApp/Email/MobilePush.
6. `NotificationType` is not assigned by guessing from the phrase “order status event type”; TD-22 must first publish the complete event catalogue.
7. `AttemptNumber` remains a count/sequence field, not an enum.
8. Before approval, verify every proposal against exact TD-22 table/column names, TD-32I physical ownership, existing Domain declarations, and SQL CHECK constraints. No code implementation is authorized by this proposal.


## 10. Numeric assignment proposal — TD-20 (NOT APPROVED)

This section proposes numeric identities only for TD-20 symbolic code families that do not already have approved assignments in Sections 2–3. The mappings are proposals, not persisted contracts. They must not be consumed by Domain enums, SQL DDL/CHECK constraints or migrations until explicit owner approval and exact physical-column reconciliation. Values are local to each code family; repeated numbers across families are intentional.

| TD-20 code family | Proposed mapping | Owning table / column |
|---|---|---|
| DiscountSourceType | ProductPromotion=1, BasketPromotion=2, Coupon=3 | sales.SalesInvoiceDiscounts.DiscountSourceType |
| SalePaymentAllocationStatus | Pending=1, Confirmed=2, Failed=3, Reversed=4 | sales.SalePaymentAllocations.AllocationStatus |
| InvoicePrintType | Original=1, Reprint=2 | sales.InvoicePrintRecords.PrintType |
| InvoiceCancellationRequestStatus | Submitted=1, Approved=2, Rejected=3 | sales.InvoiceCancellationRequests.RequestStatus |
| InvoiceCancellationDecision | Approve=1, Reject=2 | sales.InvoiceCancellationDecisions.Decision |
| SalesReturnInspectionOutcome | Sellable=1, QuarantineOrReview=2, DamagedOrExpired=3 | sales.SalesReturnInspections.InspectionOutcome |
| SalesReturnDispositionType | ReturnToSellableStock=1, Quarantine=2, AwaitCentralDisposalApproval=3 | sales.SalesReturnDispositions.DispositionType |

### TD-20 proposal constraints and review notes

1. WeightSource is already approved by TD-20/TD-32G: Scale=1, Manual=2; NULL means not applicable and is not a code. Existing approved assignments remain unchanged: ShiftStatus (Open=1, Closing=2, Closed=3), CashDrawer TransactionType (OpeningFloat=1 through ApprovedAdjustment=6), SuspendedStatus (Suspended=1, Resumed=2, Cancelled=3), InvoiceStatus (Draft=1, Completed=2, Cancelled=3), SalesReturnStatus (Requested=1 through Rejected=6), and shared ValueType (Text=1, Number=2, Boolean=3, Date=4).
2. WeightSource is nullable. NULL means the invoice line is not a weighed/manual-weight entry; the proposed values apply only when a weight source is recorded. The existing actor rule remains: Manual requires ManualWeightEnteredByEmployeeId; NULL/Scale requires it to be NULL.
3. SalePaymentAllocationStatus is a distinct lifecycle from PaymentTransactionStatus in TD-21. Do not reuse the payment transaction enum: allocation confirmation/reversal and provider transaction lifecycle have different owners and meanings.
4. InvoiceCancellationRequestStatus and InvoiceCancellationDecision are separate request and decision contracts. A decision does not itself mean the Branch has applied the cancellation or its compensating effects.
5. SalesReturnInspectionOutcome records the inspection finding; SalesReturnDispositionType records the authorized operational destination. They must remain separate code families.
6. InspectionOutcome and DispositionType are applied per inspected quantity portion under the TD-20/TD-32G refinement; a line may have multiple inspection outcomes and dispositions.
7. Before approval, verify each table/column against TD-20 and TD-32G, existing Branch Domain declarations, SQL CHECK names and any Central synchronized projection. No Domain enum or SQL CHECK is added by this proposal.
8. This proposal does not resolve monetary rounding, SQL concurrency, or Branch persistence gates. It does not authorize BranchDbContext, persistence or migrations.


## 11. Numeric assignment proposal — TD-19 (NOT APPROVED)

This section records proposed numeric identities for TD-19 code families not already explicitly assigned in approved physical sources. These proposals are not persisted contracts and must not be consumed by Domain enums, SQL DDL, CHECK constraints or migrations until explicit owner approval. Values are local to each code family.

| TD-19 code family | Proposed mapping | Scope / notes |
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

TD-20 proposal families already recorded in Section 10 remain the single consolidated proposal entries; they are not duplicated here under alternate names. The following additional family from the PR change is retained separately:

| TD-20 code family | Proposed mapping | Owning field |
|---|---|---|
| SalesReturnExceptionDecision | Approve=1, Reject=2 | sales.SalesReturnExceptionDecisions.Decision |

TD-20 WeightSource is not a proposal: TD-20 and TD-32G explicitly assign Scale=1 and Manual=2, with NULL representing not applicable. The Section 10 proposal entry has therefore been removed and the approved mapping is reflected in Sections 2 and 3.

### 11.3 Proposal constraints and required validation

1. All mappings in the Section 11 main table and SalesReturnExceptionDecision above remain NOT APPROVED; do not implement them before explicit owner approval.
2. Keep promotion redemption and coupon redemption transaction types as separate proposed families until shared ownership and projection semantics are confirmed.
3. Do not merge similarly named fields across TD-19, TD-20, TD-21, TD-22 or TD-23 solely because labels overlap.
4. Before approval, verify exact TD-19/TD-20 table and column names, TD-32F/TD-32G physical ownership, existing Domain declarations and named SQL CHECK constraints.
5. No Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations are changed by these proposals.


## 12. Numeric assignment proposal — TD-21 (NOT APPROVED)

The mappings below are proposals for the symbolic TD-21 payment/refund code families. They are not approved persisted contracts and must not be consumed by Domain enums, SQL DDL, CHECK constraints or migrations until explicit owner approval and exact physical-column reconciliation. Values are local to each code family; repeated numbers across families are intentional.

| TD-21 code family | Proposed mapping | Owning table / column |
|---|---|---|
| PaymentProviderStatus | Pending=1, Active=2, Suspended=3 | payments.PaymentProviders.ProviderStatus |
| PaymentMethodType | Cash=1, Electronic=2 | payments.PaymentMethods.MethodType |
| PaymentIntegrationMode | CashierRecorded=1, CentralProvider=2 | payments.PaymentMethods.IntegrationMode |
| PaymentTransactionSourceType | POSInvoice=1, OnlineOrder=2 | payments.PaymentTransactions.SourceType |
| PaymentConfirmationSource | CashierRecorded=1, CentralProviderVerified=2 | payments.PaymentTransactions.ConfirmationSource |
| PaymentAttemptStatus | Created=1, Pending=2, Confirmed=3, Failed=4, TimedOut=5 | payments.PaymentAttempts.AttemptStatus |
| PaymentProviderEventProcessingStatus | Received=1, Verified=2, Processed=3, Rejected=4, Failed=5 | payments.PaymentProviderEvents.ProcessingStatus |
| PaymentRefundSourceType | POSReturn=1, OnlineOrderReturn=2, PaidInvoiceCancellation=3 | payments.Refunds.SourceType |
| PaymentRefundStatus | Requested=1, PendingApproval=2, Processing=3, PartiallyRefunded=4, Completed=5, Failed=6, Cancelled=7 | payments.Refunds.RefundStatus |
| RefundMethodExceptionRequestStatus | Submitted=1, Approved=2, Rejected=3 | payments.RefundMethodExceptionRequests.RequestStatus |
| RefundMethodExceptionDecision | Approve=1, Reject=2 | payments.RefundMethodExceptionDecisions.Decision |
| PaymentReconciliationStatus | Imported=1, Matching=2, Matched=3, Difference=4, Reviewed=5, Closed=6 | payments.PaymentReconciliations.ReconciliationStatus |
| PaymentReconciliationMatchStatus | Matched=1, MissingInSystem=2, MissingInProvider=3, AmountMismatch=4, Duplicate=5 | payments.PaymentReconciliationLines.MatchStatus |
| PaymentReconciliationResolutionStatus | Open=1, Resolved=2, AcceptedDifference=3 | payments.PaymentReconciliationLines.ResolutionStatus |

### TD-21 existing assignments and ownership cautions

1. Payment TransactionStatus is already assigned and implemented as Initiated=1, Pending=2, Confirmed=3, Failed=4, Cancelled=5; this proposal does not change it.
2. Provider Environment is already assigned by TD-32H as Sandbox=1 and Production=2; no new values are proposed.
3. The Branch Domain PaymentSourceType currently has PosInvoice=1 only. PaymentTransactionSourceType above is a proposed complete table-level catalogue for the TD-21 SourceType field; confirm Central/Branch ownership and projection parity before extending or reusing any Domain enum.
4. The Branch Domain PaymentConfirmationSource currently has CashierRecorded=1 only. CentralProviderVerified=2 is proposed for the TD-21 field; confirm the Central provider-verification owner and projection semantics before changing Domain.
5. PaymentRefundSourceType is deliberately separate from the TD-32G Refund SourceType catalogue (POSRefund=1, OnlineOrderRefund=2). The fields represent different source concepts and must not share an enum solely because both are named SourceType.
6. PaymentAttemptStatus applies to online provider payment attempts. The reserved RefundAttempts table is not part of the approved customer cash-refund workflow; do not implement its AttemptStatus unless a separate provider-initiated reversal use case is approved.
7. EventType in PaymentProviderEvents is nvarchar and is not a tinyint catalogue.
8. Do not merge PaymentRefundStatus with PaymentTransactionStatus, or reconciliation MatchStatus with ResolutionStatus; each has a separate owner and lifecycle.
9. Before approval, verify each family against TD-21 table/column names, TD-32H physical provider-account ownership, existing Central/Branch Domain declarations, named SQL CHECK constraints and synchronized projections.
10. All mappings in Section 12 remain NOT APPROVED. No Domain enums, SQL DDL/CHECK constraints, DbContext, persistence or migrations are changed by this proposal.


## 13. TD-17 numeric assignments — OWNER APPROVED (2026-12-01)

This section records the owner-approved numeric assignments for TD-17 Procurement tinyint fields with complete symbolic catalogues and no prior numeric assignment. Approval establishes stable registry-level numeric contracts for these code families. It does not by itself authorize Domain enum changes, SQL DDL/CHECK constraints, persistence or migrations; implementation must first reconcile exact physical columns, named CHECK constraints, projections and Domain parity. Values are local to each owning code family; similar labels in separate request/decision workflows remain distinct.

| TD-17 code family | Proposed mapping | Owning table / column |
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
- SupplierPaymentMethod is not assigned. TD-32C explicitly states that the approved SupplierPaymentMethod code list is not defined and must be resolved before DDL/migration.
- SupplierReturnLines.ReturnReason is not assigned. TD-17 requires an approved reason code, but does not enumerate the complete reason catalogue.

### 13.2 Scope and naming safeguards

1. SupplierReturnCompensationMethod is one shared code family because TD-17 uses the same compensation choices in SupplierReturnTerms and SupplierReturnSettlements. Do not create divergent numeric meanings for those two columns.
2. PurchaseRequestDecision and PurchaseRequestLineDecision are separate code families. The line-level Adjust option is not valid for the request-header decision.
3. PurchaseReceiptDecision, PurchaseReceiptDecisionType and PurchaseReceiptDecisionLine are three distinct code families with different owning columns and meanings.
4. SupplierInvoiceMatchStatus describes three-way match results; SupplierInvoiceDiscrepancyType classifies the discrepancy; SupplierInvoiceDiscrepancyResolutionStatus records the Central resolution lifecycle. Do not combine them.
5. SupplierReturnStatus and SupplierReturnSettlementStatus are separate lifecycles. SupplierReturnEventType is an append-only event classification, not a status.
6. The numeric assignments in TD-32C for Supplier PaymentStatus remain unchanged. No numeric value is proposed for SupplierPaymentMethod or ReturnReason.
7. TD-32C currently supplies a physical payment status CHECK but does not enumerate physical CHECK mappings for the other TD-17 code families. Before implementation, verify exact DDL, named CHECK constraints, Central/Branch projections and Domain parity for every approved assignment.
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
5. The TD-17 approved mappings in Section 13 and this AlertImportance mapping are the only new owner-approved assignments in this update. Other numeric mappings elsewhere in this registry remain proposals unless explicitly marked approved.
