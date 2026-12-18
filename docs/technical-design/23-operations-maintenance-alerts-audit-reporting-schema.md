# TD-23 — Detailed Logical Schema: Operations, Maintenance, Alerts, Audit and Reporting

**Version:** 0.1  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Branch expense requests and Central approval, central payroll-tracking placeholder, centrally managed branch cash deposits, maintenance requests/assignments/completion, centralized alerts, audit/security history and Central management reports.  
**Depends on:** Approved BRS Unit 12, FIN-01–FIN-07, FIN-08–FIN-10, FIN-03/FIN-04, OPS-01–OPS-04, MNT-01, NTF-01–NTF-03, SEC-01–SEC-03, OPS-RPT-001–004, TD-03, TD-04, TD-06, TD-12, TD-13 and TD-14.

> This is a logical/physical schema proposal, not executable DDL, EF Core code or a migration. It does not add a general ledger, statutory payroll engine, HR attendance/leave system or a separate data warehouse.

## 1. Shared conventions

1. Every PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
2. UTC event times use `datetime2(3)`; business/report periods use `date` where appropriate.
3. JOD amounts use `decimal(18,3)`; no floating-point monetary values.
4. Central owns approvals, policies, cash-deposit management, maintenance assignments/closure, alert definitions, security review and management reporting.
5. Branch-originated requests and execution facts are durably stored in the Branch DB and synchronized with stable GUIDs. Central copies do not create cross-database FKs.
6. Audit, security, approval and financial history is append-only for ordinary users; no cascade deletion.
7. Attachments are stored in managed protected file/object storage. SQL contains metadata and protected storage references, not public arbitrary URLs or large binary payloads.
8. Reports are Central-only. Read models are derived projections, not a second source of truth.

## 2. Database placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| ExpenseCategories | Authoritative | Approved reference projection |
| ExpenseRequests, ExpenseRequestDocuments | Central review copy | Branch request origin and supporting documents |
| ExpenseApprovals | Authoritative | No |
| ExpenseExecutions | Central review copy | Branch actual execution evidence |
| PayrollTrackingRecords | Authoritative | No |
| CashDeposits, CashDepositLines | Authoritative | No; branch cash-shift facts are synchronized references |
| MaintainableAssets | Authoritative | Limited asset/location projection |
| MaintenanceRequests | Central workflow copy | Branch request origin |
| MaintenanceAssignments, WorkLogs, Documents, RequestEvents | Authoritative workflow/history | Branch confirmation/evidence origin where applicable |
| AlertDefinitions, AlertEvents, AlertRecipients, Deliveries, Acknowledgements, Actions | Authoritative | Branch-originating event facts may be synchronized to Central |
| AuditEntries, AuditChangeDetails | Central records and synchronized Branch facts | Local operational audit authority |
| SecurityEvents | Central and synchronized Branch facts | Local security-event origin |
| SecurityEventReviews | Authoritative | No |
| ReportRunRecords and reporting read models | Authoritative/derived | No management reporting authority |

## 3. Branch expenses and Central approval

### 3.1 `operations.ExpenseCategories` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpenseCategoryId | uniqueidentifier | No | PK; UUID v4 |
| CategoryCode | nvarchar(50) | No | Unique stable code |
| Name | nvarchar(150) | No | Display name |
| Description | nvarchar(500) | Yes | Optional |
| IsActive | bit | No | Deactivation only |
| DisplayOrder | int | No | Non-negative |
| RowVersion | rowversion | No | Concurrency token |

### 3.2 `operations.ExpenseRequests` — Branch origin; Central review copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpenseRequestId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| SourceBranchId | uniqueidentifier | No | Branch identity; Central FK only in Central copy |
| RequestNumber | nvarchar(50) | No | Stable request number; unique within SourceBranchId |
| RequestRevisionNumber | int | No | Positive revision; starts at 1 and increments for each revised request |
| OperationId | uniqueidentifier | No | Branch idempotency GUID for this submitted request revision; unique with SourceBranchId; each revision submission receives a new OperationId |
| ExpenseCategoryId | uniqueidentifier | No | Central category GUID |
| EstimatedAmount | decimal(18,3) | No | Positive estimated amount |
| CurrencyCode | char(3) | No | JOD |
| Reason | nvarchar(1000) | No | Required reason |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee GUID |
| RequestedAtUtc | datetime2(3) | No | UTC |
| RequestStatus | tinyint | No | Submitted / UnderReview / ReturnedForCorrection / Approved / Rejected / Executed / Reviewed |
| ReceivedAtCentralUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 3.3 `operations.ExpenseRequestDocuments` — Branch upload origin; Central reference

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpenseRequestDocumentId | uniqueidentifier | No | PK; UUID v4 |
| ExpenseRequestId | uniqueidentifier | No | FK to local request copy |
| DocumentStage | tinyint | No | Quotation / ProForma / FinalInvoice / PaymentProof / OtherApproved |
| StorageKey | nvarchar(500) | No | Protected storage reference |
| OriginalFileName | nvarchar(255) | No | Sanitized original filename |
| ContentType | nvarchar(100) | No | Validated media type |
| UploadedByEmployeeId | uniqueidentifier | No | Actor |
| UploadedAtUtc | datetime2(3) | No | UTC |
| DocumentHash | binary(32) | No | SHA-256 of exact uploaded bytes |
| SizeBytes | bigint | No | Positive file size; validate against shared upload policy |

### 3.4 `operations.ExpenseApprovals` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpenseApprovalId | uniqueidentifier | No | PK; UUID v4 |
| ExpenseRequestId | uniqueidentifier | No | FK → Central ExpenseRequests |
| Decision | tinyint | No | Approve / Reject / ReturnForCorrection |
| RequestRevisionNumber | int | No | Exact request revision evaluated by this immutable decision |
| ApprovedAmount | decimal(18,3) | Yes | Required for Approve; positive and no greater than the evaluated request revision estimate |
| DecisionReason | nvarchar(1000) | No | Required reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 3.5 `operations.ExpenseExecutions` — Branch execution; Central review copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ExpenseExecutionId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| ExpenseRequestId | uniqueidentifier | No | Request GUID; UNIQUE so one request can be executed at most once |
| SourceBranchId | uniqueidentifier | No | Origin Branch GUID; retained on Central projection |
| ApprovedExpenseApprovalId | uniqueidentifier | No | GUID of the exact Central approval decision; Branch correlation only, Central-local FK in projection |
| OperationId | uniqueidentifier | No | Stable execution operation/idempotency GUID; unique with SourceBranchId |
| ActualAmount | decimal(18,3) | No | Actual executed amount |
| CurrencyCode | char(3) | No | JOD |
| ExecutedByEmployeeId | uniqueidentifier | No | Branch employee |
| ExecutedAtUtc | datetime2(3) | No | UTC |
| ExecutionStatus | tinyint | No | SubmittedForReview / Reviewed / ReturnedForCorrection |
| ReviewedByUserId | uniqueidentifier | Yes | Central reviewer |
| ReviewedAtUtc | datetime2(3) | Yes | UTC |
| ReviewReason | nvarchar(1000) | Yes | Central review reason |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and rules**
- ExpenseCategory → ExpenseRequests is 1:N.
- ExpenseRequest → Documents and Approvals is 1:N; approvals are immutable decision history.
- ExpenseRequest → ExpenseExecutions is 1:0..1; enforce UNIQUE ExpenseRequestId in each Branch database and its Central projection.
- The Central synchronized execution projection enforces composite FK `(ApprovedExpenseApprovalId, ExpenseRequestId)` → `ExpenseApprovals(ExpenseApprovalId, ExpenseRequestId)` (alternate key on existing columns, F-50-01, owner-approved 2026-12-09) so an execution can never reference an approval evaluated for a different request; the Branch execution keeps the approval GUID as Central correlation.
- An expense cannot be purchased or paid before a Central Approve decision exists. ApprovedAmount is mandatory for an Approve decision and cannot exceed the current requested estimate.
- If the expected amount changes, Branch increments RequestRevisionNumber and submits the revised request for a new Central decision; previous decisions remain historical and are not overwritten. Each ExpenseApproval records the exact RequestRevisionNumber it evaluated.
- Execution must reference the latest applicable approved ExpenseApprovalId and is blocked unless the request revision, approval revision and approved amount still match. The actual amount must equal the approved amount; a difference requires a revised request and new Central decision before execution.
- Stable (SourceBranchId, OperationId) keys make request and execution synchronization idempotent; duplicate delivery returns the existing outcome.
- After approval and execution, Branch records actual amount and uploads final invoice/payment proof; Central reviews the completed record.
- ExpenseRequests and ExpenseExecutions preserve Branch origin GUIDs when synchronized. Expense document bytes remain in protected object storage; Central receives metadata and access-controlled references.
- An expense is not financially approved/completed until Central review is recorded.
- No general ledger or accounts-payable module is implied.

## 4. Central payroll tracking boundary

### 4.1 `operations.PayrollTrackingRecords` — Central only

The BRS confirms Central manages payroll, but the approved business scope does not yet define the detailed payroll fields, calculations, statutory deductions, pay slips, payment batches, attendance, leave, or payroll accounting. Therefore TD-13 retains one Central placeholder only.

Before columns or supporting tables are designed, the project owner must approve the precise payroll-tracking scope. Do not create an assumed payroll engine, salary calculation model, attendance/leave system, or statutory payroll integration. This is a technical-design deferral, not a request to reopen the approved rule that payroll management belongs to Central.

## 5. Central cash deposits from Branches

### 5.1 `operations.CashDeposits` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CashDepositId | uniqueidentifier | No | PK; UUID v4 |
| DepositNumber | nvarchar(50) | No | Unique Central reference |
| SourceBranchId | uniqueidentifier | No | FK → org.Branches |
| DepositDate | date | No | Business date |
| ExpectedAmount | decimal(18,3) | No | Total branch cash collection expected |
| ReceivedAmount | decimal(18,3) | No | Amount physically received/confirmed centrally |
| DifferenceAmount | decimal(18,3) | No | Received minus expected |
| DepositStatus | tinyint | No | Expected / Received / Difference / Banked / Reviewed / Closed |
| BankReference | nvarchar(150) | Yes | Bank deposit reference |
| ReceivedByUserId | uniqueidentifier | Yes | Central receiving actor |
| ReceivedAtUtc | datetime2(3) | Yes | UTC |
| ReviewedByUserId | uniqueidentifier | Yes | Central reviewer |
| ReviewedAtUtc | datetime2(3) | Yes | UTC |
| ReviewNotes | nvarchar(1000) | Yes | Difference/review notes |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Alternate key `(CashDepositId, SourceBranchId)` on existing columns (F-50-03, owner-approved 2026-12-09) so `CashDepositLines` can reference the deposit together with its source Branch in one composite FK.

### 5.2 `operations.CashDepositLines` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| CashDepositLineId | uniqueidentifier | No | PK; UUID v4 |
| CashDepositId | uniqueidentifier | No | FK → CashDeposits |
| SourceBranchId | uniqueidentifier | No | Deposit's source Branch, denormalized from CashDeposits.SourceBranchId (F-50-03, owner-approved 2026-12-09) |
| CashierShiftId | uniqueidentifier | No | Branch shift GUID; Central-local FK to the synchronized `sales.CashierShifts` copy (see below) |
| CashDrawerReconciliationId | uniqueidentifier | No | Branch reconciliation GUID; Central-local FK to the synchronized `sales.CashDrawerReconciliations` copy (see below) |
| SourceCashAmount | decimal(18,3) | No | Branch reconciled cash amount |
| IncludedAmount | decimal(18,3) | No | Amount included in this deposit |
| SourceBranchOperationId | uniqueidentifier | No | Branch correlation/idempotency reference |

**Constraints and rules**
- CashDeposit → Lines is 1:N.
- Cash deposit management and reconciliation are Central-owned.
- Composite FK `(CashDepositId, SourceBranchId)` → `CashDeposits (CashDepositId, SourceBranchId)` keeps every line on its own deposit's source Branch; no FK ever crosses to Branch tables (F-50-03).
- Central-local `NO ACTION` FKs `(SourceBranchId, CashierShiftId)` → synchronized `sales.CashierShifts (SourceBranchId, SourceRecordId)` and `(SourceBranchId, CashDrawerReconciliationId)` → synchronized `sales.CashDrawerReconciliations (SourceBranchId, SourceRecordId)` prove the referenced Branch cash facts exist in Central and belong to the same source Branch; never a cross-database FK (F-50-03).
- Unique `UX_CashDepositLines_CashierShiftId` and `UX_CashDepositLines_CashDrawerReconciliationId` prevent a Branch shift/reconciliation from appearing in more than one deposit; `UX_CashDepositLines_SourceBranchId_SourceBranchOperationId` makes repeated line ingestion idempotent.
- Difference is retained for Central review; Branch cannot mark its own deposit as received or closed by Central.
- This is cash custody/deposit tracking, not a general ledger.

## 6. Maintenance assets and requests

### 6.1 `maintenance.MaintainableAssets` — Central master; Branch reference projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintainableAssetId | uniqueidentifier | No | PK; UUID v4 |
| AssetCode | nvarchar(50) | No | Stable asset code; UNIQUE (BranchId, AssetCode), immutable after activation |
| BranchId | uniqueidentifier | No | FK → org.Branches |
| AssetType | tinyint | No | POSDevice / Printer / Scale / NetworkDevice / Refrigerator / Other |
| Name | nvarchar(150) | No | Asset display name |
| SerialNumber | nvarchar(100) | Yes | Manufacturer serial |
| LocationDescription | nvarchar(300) | No | Branch location, e.g. cashier desk, sales floor, backroom |
| AssetStatus | tinyint | No | Active / OutOfService / Retired |
| RegisteredAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 6.2 `maintenance.MaintenanceRequests` — Branch origin; Central workflow copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintenanceRequestId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| RequestNumber | nvarchar(50) | No | Unique Central/Branch reference |
| BranchId | uniqueidentifier | No | Branch identity; Central FK only in Central copy |
| MaintainableAssetId | uniqueidentifier | Yes | Asset GUID; required when registered asset exists |
| AssetDescription | nvarchar(200) | No | Device/equipment description |
| LocationDescription | nvarchar(300) | No | Exact location in branch |
| FaultDescription | nvarchar(2000) | No | Fault details |
| Urgency | tinyint | No | Low / Normal / High / Critical |
| RequestStatus | tinyint | No | Submitted / UnderReview / Assigned / InProgress / AwaitingBranchConfirmation / AwaitingCentralReview / Closed / Rejected |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee |
| RequestedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 6.3 `maintenance.MaintenanceAssignments` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintenanceAssignmentId | uniqueidentifier | No | PK; UUID v4 |
| MaintenanceRequestId | uniqueidentifier | No | FK → Central MaintenanceRequests |
| TechnicianName | nvarchar(150) | Yes | Assigned technician where individual |
| ServiceProviderName | nvarchar(200) | Yes | Assigned provider where external |
| AssignedByUserId | uniqueidentifier | No | Central actor |
| AssignedAtUtc | datetime2(3) | No | UTC |
| AssignmentStatus | tinyint | No | Assigned / Reassigned / Completed / Cancelled |
| AssignmentScope | nvarchar(1000) | No | Required scope of work |
| PriorityCode | nvarchar(30) | No | Required allowlisted Central assignment priority code |
| AssignmentReason | nvarchar(1000) | No | Required reason for assignment/reassignment |
| EffectiveAtUtc | datetime2(3) | No | UTC effective time |
| Notes | nvarchar(1000) | Yes | Assignment notes |

### 6.4 `maintenance.MaintenanceWorkLogs` — Central workflow; technician report and Branch confirmation

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintenanceWorkLogId | uniqueidentifier | No | PK; UUID v4 |
| MaintenanceRequestId | uniqueidentifier | No | FK → Central MaintenanceRequests |
| MaintenanceAssignmentId | uniqueidentifier | No | FK → MaintenanceAssignments |
| WorkDescription | nvarchar(2000) | No | Work performed/report |
| ActualCost | decimal(18,3) | No | Actual maintenance cost |
| CurrencyCode | char(3) | No | JOD |
| TechnicianReportedAtUtc | datetime2(3) | No | UTC |
| TechnicianReportReference | nvarchar(500) | Yes | Protected report reference |
| BranchOperationalConfirmation | bit | Yes | Branch-originated confirmation that device is operational again; synchronized to Central |
| ConfirmedByEmployeeId | uniqueidentifier | Yes | Central Employee GUID validated against the authenticated Branch session and active access snapshot; no Branch-local Employee FK |
| ConfirmedAtUtc | datetime2(3) | Yes | UTC; Branch event time |
| ConfirmationOperationId | uniqueidentifier | Yes | Stable Branch idempotency GUID |
| ConfirmationNotes | nvarchar(1000) | Yes | Branch confirmation details |
| RowVersion | rowversion | No | Concurrency token |

**Central/Branch boundary:** Central stores the complete technician work report, assignment, description, cost and report reference. The Branch database stores only the confirmation projection under the same `MaintenanceWorkLogId`: the local `MaintenanceRequestId`, `BranchOperationalConfirmation`, `ConfirmedByEmployeeId`, `ConfirmedAtUtc`, `ConfirmationOperationId`, `ConfirmationNotes` and Branch-local `RowVersion`. The Branch projection has no `MaintenanceAssignmentId`, technician description, cost or report reference; its `MaintenanceRequestId` FK is Branch-local, while `MaintenanceWorkLogId` is a GUID correlation with no cross-database FK. Exact Branch shape and constraint names are defined in TD-32J §14.

### 6.5 `maintenance.MaintenanceDocuments` and `MaintenanceRequestEvents`

**`MaintenanceDocuments`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintenanceDocumentId | uniqueidentifier | No | PK; UUID v4 |
| MaintenanceRequestId | uniqueidentifier | No | FK → MaintenanceRequests |
| DocumentType | tinyint | No | FaultPhoto / FaultVideo / TechnicianReport / Invoice / Other |
| StorageKey | nvarchar(500) | No | Protected storage reference |
| OriginalFileName | nvarchar(255) | No | Sanitized filename |
| ContentType | nvarchar(100) | No | Validated type |
| UploadedByUserId | uniqueidentifier | No | Actor |
| UploadedAtUtc | datetime2(3) | No | UTC |
| DocumentHash | binary(32) | No | SHA-256 |

**`MaintenanceRequestEvents`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| MaintenanceRequestEventId | uniqueidentifier | No | PK; UUID v4 |
| MaintenanceRequestId | uniqueidentifier | No | FK → MaintenanceRequests |
| EventType | tinyint | No | Submitted / Reviewed / Assigned / Reassigned / WorkReported / BranchConfirmed / CentralClosed / Rejected |
| ActorUserId | uniqueidentifier | No | Actor |
| OccurredAtUtc | datetime2(3) | No | UTC |
| ReasonOrNotes | nvarchar(1000) | Yes | Event notes |

**Constraints and rules**
- MaintainableAsset → MaintenanceRequests is 1:N where an asset record exists.
- The Branch-local MaintainableAssets projection is approved, so Branch enforces NO ACTION FK `MaintainableAssetId` when populated plus composite FK `(BranchId, MaintainableAssetId)` → `MaintainableAssets(BranchId, MaintainableAssetId)` for same-Branch asset ownership; unregistered equipment keeps the optional reference (F-50-02, owner-approved 2026-12-09).
- MaintenanceRequest → Assignments, WorkLogs, Documents and Events is 1:N.
- Work logs enforce composite FK `(MaintenanceRequestId, MaintenanceAssignmentId)` → `MaintenanceAssignments(MaintenanceRequestId, MaintenanceAssignmentId)` (alternate key on existing columns, F-50-02) so the selected assignment belongs to the same request.
- AssetCode is unique only within its owning Branch.
- Branch submits device/asset, location, fault description, urgency and photo/video evidence. MaintainableAssetId remains optional for unregistered equipment.
- Central reviews, assigns technician/provider and follows the request through completion. Each assignment/reassignment preserves scope, priority, reason, effective time and actor.
- Technician work descriptions, reports and costs are Central-originated facts. Operational-ready confirmation is a separate Branch-originated fact carried in the Branch copy/projection of the work-log record and synchronized idempotently to Central.
- Branch confirmation does not close the request. Only Central may perform final review and closure after considering the technician report and Branch confirmation.
- The complete chronological history is preserved; confirmation corrections are new audited events, not destructive rewrites.

## 7. Central alert definitions, events and recipient actions

### 7.1 `alerts.AlertDefinitions` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertDefinitionId | uniqueidentifier | No | PK; UUID v4 |
| AlertCode | nvarchar(80) | No | Unique stable code |
| Name | nvarchar(150) | No | Display name |
| Description | nvarchar(500) | Yes | Description |
| Importance | tinyint | No | Info / Low / Medium / High / Critical |
| DeliveryChannels | nvarchar(200) | No | Allowlisted InApp / Email / MobilePush |
| ThresholdConfiguration | nvarchar(max) | Yes | Centrally managed validated threshold/config payload |
| IsActive | bit | No | Central enable/disable |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 7.2 `alerts.AlertEvents` — Central authoritative; Branch source events synchronized

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertEventId | uniqueidentifier | No | PK; UUID v4 |
| EventKey | uniqueidentifier | No | Stable source-event idempotency key; UNIQUE |
| AlertDefinitionId | uniqueidentifier | No | FK → AlertDefinitions |
| SourceEntityType | nvarchar(80) | No | Stable source module/entity type |
| SourceEntityId | uniqueidentifier | Yes | Source entity GUID |
| BranchId | uniqueidentifier | Yes | FK → org.Branches when branch-scoped |
| ImportanceSnapshot | tinyint | No | Importance at event creation |
| Title | nvarchar(200) | No | Alert title |
| Description | nvarchar(1500) | No | Alert details |
| CreatedAtUtc | datetime2(3) | No | UTC |
| AlertStatus | tinyint | No | New / Assigned / Acknowledged / Resolved / Closed |
| CorrelationId | uniqueidentifier | No | Workflow trace |
| RowVersion | rowversion | No | Concurrency token |

### 7.3 `alerts.AlertRecipients` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertRecipientId | uniqueidentifier | No | PK; UUID v4 |
| AlertEventId | uniqueidentifier | No | FK → AlertEvents |
| EmployeeId | uniqueidentifier | No | Central employee GUID |
| AssignedRoleCode | nvarchar(50) | Yes | Role-based recipient context |
| AssignedAtUtc | datetime2(3) | No | UTC |
| RecipientStatus | tinyint | No | Pending / Delivered / Acknowledged / Resolved |

### 7.4 `alerts.AlertDeliveries` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertDeliveryId | uniqueidentifier | No | PK; UUID v4; one immutable delivery-attempt record |
| AlertRecipientId | uniqueidentifier | No | FK → AlertRecipients |
| Channel | tinyint | No | InApp / Email / MobilePush |
| AttemptNumber | int | No | Positive attempt sequence; UNIQUE with (AlertRecipientId, Channel) |
| AttemptedAtUtc | datetime2(3) | No | UTC; time this attempt was dispatched |
| DeliveryStatus | tinyint | No | Final outcome for this immutable attempt (Sent / Failed); queued work is tracked outside the attempt ledger |
| IsTerminalFailure | bit | No | True only when this failed attempt exhausts the configured retry policy |
| DeliveredAtUtc | datetime2(3) | Yes | UTC when this attempt succeeded |
| ProviderReference | nvarchar(150) | Yes | Provider reference for this attempt |
| FailureReason | nvarchar(500) | Yes | Sanitized failure reason for this attempt |

### 7.5 `alerts.AlertAcknowledgements` and `AlertActions` — Central

**`AlertAcknowledgements`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertAcknowledgementId | uniqueidentifier | No | PK; UUID v4 |
| AlertRecipientId | uniqueidentifier | No | Unique FK → AlertRecipients |
| AcknowledgedByUserId | uniqueidentifier | No | Recipient/authorized actor |
| AcknowledgedAtUtc | datetime2(3) | No | UTC |
| AcknowledgementNote | nvarchar(1000) | Yes | Initial note |

**`AlertActions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AlertActionId | uniqueidentifier | No | PK; UUID v4 |
| AlertAcknowledgementId | uniqueidentifier | No | FK → AlertAcknowledgements |
| ActionType | tinyint | No | Note / FollowUp / Escalated / Resolved |
| ActionDescription | nvarchar(1500) | No | Recorded action/note |
| RecordedByUserId | uniqueidentifier | No | Actor |
| RecordedAtUtc | datetime2(3) | No | UTC |

**Constraints and rules**
- AlertDefinition → Events → Recipients → DeliveryAttempts is 1:N at each parent-child boundary.
- Each AlertEvent has a unique EventKey; duplicate source-event ingestion resolves to the existing event.
- Each AlertRecipient may have multiple delivery-attempt rows per channel. Each row is inserted after the attempt completes with its final Sent/Failed outcome; it is immutable and unique by (AlertRecipientId, Channel, AttemptNumber). A retry inserts a new row and never overwrites an earlier attempt. IsTerminalFailure is true only on the final failed attempt after the retry policy is exhausted. Queued work is not represented as a mutable attempt row.
- Recipient has at most one acknowledgement (1:0..1); acknowledgement may have multiple actions/notes.
- Reading/acknowledging an alert never deletes it or its delivery history.
- Central configures alert types, importance, channels and recipients.
- Internal alerts support InApp, Email and MobilePush as approved; this is separate from customer order notifications (Website/Email only).
- Alert delivery failure does not delete or alter the source business event.

## 8. Audit and security event records

### 8.1 `audit.AuditEntries` — Central and Branch local

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AuditEntryId | uniqueidentifier | No | PK; UUID v4 |
| ActorType | tinyint | No | Employee / Customer / Service / System |
| ActorId | uniqueidentifier | Yes | Actor GUID; null only for unauthenticated/system event |
| ActionCode | nvarchar(100) | No | Stable action code |
| EntityType | nvarchar(100) | No | Stable target entity type |
| EntityId | uniqueidentifier | Yes | Target entity GUID |
| BranchId | uniqueidentifier | Yes | Branch GUID; local context or Central reference |
| DeviceId | uniqueidentifier | Yes | Device GUID |
| OccurredAtUtc | datetime2(3) | No | UTC |
| CorrelationId | uniqueidentifier | No | Workflow trace |
| Source | tinyint | No | Central / Branch / API / Worker |
| Outcome | tinyint | No | Success / Rejected / Failed |

### 8.2 `audit.AuditChangeDetails` — Same database as AuditEntries

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| AuditChangeDetailId | uniqueidentifier | No | PK; UUID v4 |
| AuditEntryId | uniqueidentifier | No | FK → AuditEntries |
| FieldName | nvarchar(150) | No | Changed field |
| OldValue | nvarchar(max) | Yes | Redacted before value |
| NewValue | nvarchar(max) | Yes | Redacted after value |
| IsSensitiveRedacted | bit | No | Marks protected/redacted fields |

**Constraints and rules**
- AuditEntry → AuditChangeDetails is 1:N.
- Append-only; application roles cannot update/delete protected audit history.
- Passwords, OTPs, access/refresh tokens, provider secrets, card data and other credentials must never be captured in audit before/after values.
- Administrative changes include branch/employee creation/update/suspension, role/permission changes, employee assignments, approvals, pricing/promotion changes and central policy changes.
- Branch operational facts are recorded locally and synchronized to Central; no cross-database FK.

### 8.3 `audit.SecurityEvents` — Central and Branch-originated facts

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SecurityEventId | uniqueidentifier | No | PK; generated at origin and preserved centrally |
| EventType | tinyint | No | FailedLogin / UnusualDevice / UnusualLocation / SuspiciousActivity / DeviceRevoked / Other |
| ActorUserId | uniqueidentifier | Yes | Employee/customer/service identity GUID |
| DeviceId | uniqueidentifier | Yes | Device GUID |
| BranchId | uniqueidentifier | Yes | Branch GUID |
| OccurredAtUtc | datetime2(3) | No | UTC |
| DetectionRuleCode | nvarchar(100) | No | Stable rule code |
| Severity | tinyint | No | Low / Medium / High / Critical |
| Details | nvarchar(1500) | Yes | Sanitized event details; no secrets |
| Source | tinyint | No | Central / Branch |
| ReviewStatus | tinyint | No | New / UnderReview / Reviewed / Closed |
| CorrelationId | uniqueidentifier | No | Trace |
| RowVersion | rowversion | No | Concurrency token |

### 8.4 `audit.SecurityEventReviews` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SecurityEventReviewId | uniqueidentifier | No | PK; UUID v4 |
| SecurityEventId | uniqueidentifier | No | Central event GUID |
| ReviewOutcome | tinyint | No | Benign / ConfirmedSuspicious / Escalated / Other |
| ActionTaken | nvarchar(1000) | Yes | Recorded Central action |
| ReviewedByUserId | uniqueidentifier | No | Central reviewer |
| ReviewedAtUtc | datetime2(3) | No | UTC |
| ReviewNotes | nvarchar(1500) | Yes | Notes |

**Constraints and rules**
- SecurityEvent → Reviews is 1:N; reviews are Central-only.
- Suspicious patterns include repeated failed logins and unusual device/location activity.
- Events raise Central alerts according to configured definitions.
- Central reviews and records outcome/action. No automatic account suspension or lockout is implied by the approved decision.
- Preserve source security event; do not delete it after review.

## 9. Central management reporting

### 9.1 `reporting.ReportRunRecords` — Central, optional audit record

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| ReportRunRecordId | uniqueidentifier | No | PK; UUID v4 |
| ReportCode | nvarchar(80) | No | Stable report identifier |
| ReportVersion | int | No | Positive immutable calculation/contract version |
| RequestedByUserId | uniqueidentifier | No | Central user |
| BranchFilterId | uniqueidentifier | Yes | Optional Central Branch FK |
| ProductFilterId | uniqueidentifier | Yes | Optional central Product GUID |
| PeriodStart | date | No | Selected report start date |
| PeriodEnd | date | No | Selected report end date |
| FilterPayload | nvarchar(max) | Yes | Validated additional filters |
| RunStatus | tinyint | No | Queued / Running / Completed / Failed |
| RequestedAtUtc | datetime2(3) | No | UTC |
| StartedAtUtc | datetime2(3) | Yes | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| RowCount | bigint | Yes | Non-negative result row count |
| CorrelationId | uniqueidentifier | No | End-to-end report execution trace |
| OutputReference | nvarchar(500) | Yes | Protected object-storage reference |
| OutputExpiresAtUtc | datetime2(3) | Yes | UTC export expiry; access/retention policy remains centrally governed |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and rules**
- ReportRunRecords is optional and records versioned execution/filter history only; it is not a reporting fact table.
- Long-running reports run asynchronously and idempotently. Output files remain in protected object storage; SQL stores only the protected reference and expiry metadata.
- Each report's formula, rounding, filters, treatment of returns/discounts/costs and source-data lineage must be defined and validated before implementation; this schema does not invent report formulas.
- Central Administration alone can access sales, profit and inventory management reports.
- Reports support company-wide and per-branch views, with Central-selected period and filters for branch, period and product.
- Profit reporting uses actual batch cost/issue history from Inventory; do not introduce weighted-average costing.
- Initial reporting uses Central relational read models/projections. No separate data warehouse is assumed.
- Report outputs are protected references; do not store arbitrary large exports in relational rows.


## 9.2 Approved physical unique indexes and row-local CHECK constraints

The following physical constraints are part of the approved TD-32J contract and apply independently in each database where the corresponding table copy is persisted.

**Unique indexes and idempotency keys**

| Table | Required unique index | Key columns | Purpose |
|---|---|---|---|
| `operations.ExpenseRequests` | `UX_ExpenseRequests_SourceBranchId_RequestNumber` | (SourceBranchId, RequestNumber) | Branch-scoped request number |
| `operations.ExpenseRequests` | `UX_ExpenseRequests_SourceBranchId_OperationId` | (SourceBranchId, OperationId) | Request revision ingestion idempotency |
| `operations.ExpenseExecutions` | `UX_ExpenseExecutions_ExpenseRequestId` | (ExpenseRequestId) | At most one execution per request |
| `operations.ExpenseExecutions` | `UX_ExpenseExecutions_SourceBranchId_OperationId` | (SourceBranchId, OperationId) | Execution ingestion idempotency |
| `maintenance.MaintainableAssets` | `UX_MaintainableAssets_BranchId_AssetCode` | (BranchId, AssetCode) | Asset code unique within Branch |
| `alerts.AlertEvents` | `UX_AlertEvents_EventKey` | (EventKey) | Source-event deduplication |
| `alerts.AlertDeliveries` | `UX_AlertDeliveries_Recipient_Channel_AttemptNumber` | (AlertRecipientId, Channel, AttemptNumber) | Unique append-only attempt sequence |
| `alerts.AlertAcknowledgements` | `UX_AlertAcknowledgements_AlertRecipientId` | (AlertRecipientId) | At most one acknowledgement per recipient |

**Row-local CHECK constraints**

| Table | Required named CHECK | Exact predicate |
|---|---|---|
| `operations.ExpenseRequests` | `CK_ExpenseRequests_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
| `operations.ExpenseApprovals` | `CK_ExpenseApprovals_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
| `operations.ExpenseApprovals` | `CK_ExpenseApprovals_ApprovedAmount_ByDecision` | Approve requires `(Decision = 1 AND ApprovedAmount > 0) OR (Decision IN (2,3) AND ApprovedAmount IS NULL)` |
| `operations.ExpenseRequestDocuments` | `CK_ExpenseRequestDocuments_SizeBytes_Positive` | `SizeBytes > 0` |
| `maintenance.MaintenanceWorkLogs` | `CK_MaintenanceWorkLogs_BranchConfirmation_Complete` | (`BranchOperationalConfirmation IS NULL AND ConfirmedByEmployeeId IS NULL AND ConfirmedAtUtc IS NULL AND ConfirmationOperationId IS NULL`) OR (`BranchOperationalConfirmation IS NOT NULL AND ConfirmedByEmployeeId IS NOT NULL AND ConfirmedAtUtc IS NOT NULL AND ConfirmationOperationId IS NOT NULL`) |
| `alerts.AlertDeliveries` | `CK_AlertDeliveries_AttemptNumber_Positive` | `AttemptNumber > 0` |
| `alerts.AlertDeliveries` | `CK_AlertDeliveries_TerminalFailure_Outcome` | `IsTerminalFailure = 0 OR DeliveryStatus = 3` |
| `reporting.ReportRunRecords` | `CK_ReportRunRecords_ReportVersion_Positive` | `ReportVersion > 0` |
| `reporting.ReportRunRecords` | `CK_ReportRunRecords_RowCount_NonNegative` | `RowCount IS NULL OR RowCount >= 0` |

`ExpenseApprovals.RequestRevisionNumber` identifies the exact request revision evaluated. The Branch execution stores ApprovedExpenseApprovalId as a GUID correlation; Central's synchronized execution projection may enforce a Central-local FK to the corresponding approval row. No cross-database FK is introduced. These constraints are design contracts, not deployed SQL evidence; SQL Server 2025 integration tests remain required.


## 10. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| FIN-01, FIN-02, FIN-08–FIN-10 | ExpenseRequests, documents, Central approvals, Branch execution and Central review |
| FIN-03 | Central PayrollTrackingRecords placeholder; exact payroll scope deferred |
| FIN-04 | Central CashDeposits and CashDepositLines |
| FIN-05–FIN-07, OPS-RPT-001–004 | Central ReportRunRecords/read models and Central-only report access |
| OPS-01–OPS-04, MNT-01, OPS-MNT-001–004 | MaintainableAssets, MaintenanceRequests, assignments, work logs, documents and chronological events |
| OPS-ALT-001–004, NTF-01–NTF-03 | Alert definitions/events/recipients/deliveries/acknowledgements/actions |
| SEC-01–SEC-03 | SecurityEvents and Central SecurityEventReviews |
| BRS-ORG-027–029 | AuditEntries and AuditChangeDetails |
| FIN-04 and cashier shift data | CashDepositLines correlated to Branch shift/reconciliation GUIDs |

## 11. Technical risks for review

1. Define the exact limited payroll tracking fields only after the owner-approved FIN-03 scope is mapped; do not infer a statutory payroll system.
2. Define how cash physically moves from Branch to Central and what constitutes Central receipt confirmation; schema records source shifts, expected/received amounts and bank reference but does not invent a cash transport procedure.
3. Define whether one Central cash deposit may include multiple shifts from one branch; current header is branch-scoped and lines are shift-scoped.
4. Define attachment size/type/retention policy and secure file/object storage.
5. Define maintenance asset catalogue lifecycle and whether unregistered equipment can be reported; the request supports asset description when no registered asset exists.
6. Define alert threshold evaluation cadence and delivery retry policy in the worker design; no timer/polling behavior is specified here.
7. Define audit retention, partitioning and archival without permitting operational deletion.
8. Define the report calculation contracts for sales, profit, inventory valuation and branch comparison; preserve source data lineage.
9. Define privacy/redaction rules for AuditChangeDetails, SecurityEvents and maintenance/expense documents.

## 12. Approval boundary and next step

TD-23 specifies Operations, Maintenance, Alerts, Audit and Reporting. It does not create SQL tables, EF Core entities, DDL or migrations. The next step is a cross-document schema consistency review: compare TD-13 inventory against TD-14 relationships and TD-15–TD-23 detailed specifications, reconcile all missing/duplicate entities, then produce the final ERD and implementation-ready schema package.



## 13. Owner-approved decisions — 2026-11-28

The project owner reviewed and approved the following TD-23 decisions. These decisions refine the proposed schema and implementation boundaries; they do not authorize DDL, EF Core entities or migrations.

1. **Expenses:** Central approval is mandatory before a Branch executes an expense. After execution, the Branch records the actual amount and supporting final documents; Central reviews the execution before the expense is considered reviewed/complete.
2. **Payroll:** Keep payroll tracking as a Central-only placeholder. Detailed payroll fields, calculations and supporting workflows remain deferred; no payroll engine, attendance/leave system or statutory payroll integration is implied.
3. **Cash deposits:** A single Central cash deposit may include multiple cashier shifts from the same Branch. Each shift/reconciliation remains separately represented by a deposit line and cannot be included more than once.
4. **Cash receipt:** Only an authorized Central employee can confirm physical receipt, record the received amount and difference, and perform Central review/closure. Branch users cannot confirm Central receipt or close the deposit.
5. **Maintenance:** A Branch may submit a maintenance request for equipment that is not yet registered in the asset catalogue. The request must capture a device/equipment description and exact location; the asset link remains optional.
6. **Alert evaluation:** Evaluate event-driven alerts immediately when their source event occurs; evaluate threshold/time-window alerts periodically through Workers, according to each alert definition.
7. **Alert delivery retry:** Failed alert deliveries are retried automatically under a defined retry policy. Attempt history and final failure remain recorded; delivery failure does not change or delete the source business event.
8. **Audit retention:** Ordinary application users cannot update or delete audit history. Retention is handled through controlled periodic archival/partition management under a centrally governed retention policy; archival must preserve audit integrity and traceability.
9. **Reporting:** Use Central relational read models/projections initially; no separate data warehouse is introduced. Each report must have an explicit calculation definition and source-data lineage, including sales, profit, returns, discounts, costs and inventory valuation as applicable.

### Remaining implementation details (not owner-decision blockers)

- Payroll field-level scope remains deferred as stated above.
- Attachment size, allowed file types, storage lifecycle and retention require a shared security/storage policy.
- Exact alert retry counts, backoff intervals and terminal delivery status are Worker configuration details to be specified during implementation design.
- Exact audit retention duration and archival schedule require a centrally approved policy; the approved rule is that ordinary users cannot delete or alter audit history.
- Detailed report formulas and validation examples must be specified per report before implementing each report. This includes treatment of returns, discounts and cost lineage; no formula is invented by this approval.
- Cash handover logistics are outside this schema approval; Central receipt confirmation and shift-level deposit traceability are approved.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 14. Approved audit actor identifier reconciliation (2026-11-29)

Use `ActorId uniqueidentifier NULL` consistently in `audit.AuditEntries` in Central and Branch. Do not use `ActorUserId` for the generic audit actor column because ActorType also supports Service and System actors and the ID is not guaranteed to reference auth.Users.

- ActorType remains required and determines the identifier namespace (Employee, Customer, Service, System).
- ActorId is the identifier in that namespace; nullable only for an unauthenticated/system event that has no stable actor identity.
- Do not add a universal FK from ActorId to auth.Users. Where an actor is guaranteed to be a Central user, the Application Layer validates the identity; service/system identities use their own registered identity namespace.
- TD-32J and the audit index use the same column name `ActorId`; index (ActorId, OccurredAtUtc).


## 15. Operations / Maintenance / Alerts / Reporting physical reconciliation — OWNER APPROVED (2026-12-03)

The owner approved the following physical-contract reconciliation, reflected across TD-23, TD-32J, TD-13, TD-14 and TD-24:

1. **Expenses:** Expense requests carry stable request and operation identifiers. Central approval records the approved amount. A request may be executed at most once; Branch execution and its Central projection preserve source identity and are idempotent. A changed amount requires a revised request and a new Central decision before execution proceeds.
2. **Maintenance:** Asset codes are unique within a Branch. Technician work logs/costs are Central-originated facts; operational-ready confirmation is Branch-originated evidence synchronized to Central. Branch confirmation is not final closure; Central retains closure authority.
3. **Alerts:** Each source event has a stable unique EventKey. Every channel delivery attempt is a separate append-only row inserted after completion, with attempt number, timestamp and final Sent/Failed outcome; `IsTerminalFailure` marks the final failed attempt after retries are exhausted. Retries insert new rows. A recipient may acknowledge an alert at most once, while subsequent actions remain a one-to-many history.
4. **Reporting:** Report execution records carry report version, start/completion timestamps, row count, correlation ID and protected export reference/expiry metadata. Reports remain Central-only relational read models, with formulas and source lineage specified per report before implementation.

These changes reconcile existing table contracts; they do not introduce a new business module or payroll scope. No EF Core entities, DbContexts, DDL or migrations are authorized by this documentation approval. SQL Server uniqueness, idempotency, append-only and concurrency behavior remain implementation evidence gates.
