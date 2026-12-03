# TD-32J — Operations, Maintenance, Alerts, Audit, Reporting and Branch Execution Physical Mapping

**Version:** 0.1  
**Status:** Implementation baseline — aligned to TD-23 and TD-32  
**Date:** 2026-11-28  
**Depends on:** TD-12, TD-23, TD-26, TD-29, TD-30, TD-31 and TD-32.

> This is a physical implementation mapping, not executable DDL or a migration. Payroll remains a tracking placeholder only; this document does not introduce payroll calculation or payment.

## 1. Ownership boundaries

- Central owns approvals, policy, assignment, alert definitions, security/audit review and reporting definitions.
- Branch owns the local request/execution facts for expenses, maintenance and operational actions performed at that Branch.
- Central stores synchronized projections of Branch-originated requests and execution facts for oversight.
- Cross-database relationships use correlation GUIDs, never cross-database foreign keys.
- Audit and event history is append-only. Corrections are compensating entries or explicit review actions, never destructive rewrites.

## 2. Operations and expenses

Tables in the approved inventory:
- Central: `operations.ExpenseCategories`, `operations.ExpenseApprovals`, `operations.CashDeposits`, `operations.CashDepositLines`, and the synchronized metadata/reference projection of `operations.ExpenseRequestDocuments`.
- Branch source facts: `operations.ExpenseRequests`, `operations.ExpenseRequestDocuments` metadata and `operations.ExpenseExecutions`; Central keeps synchronized request/execution review copies and the protected document-reference/checksum copy under the same document GUID.
- `operations.PayrollTrackingRecords` is a reporting/tracking placeholder only; no salary computation, payslip, attendance-to-payroll calculation or salary payment workflow is authorized.

Physical rules:
- Expense request is created in the originating Branch and carries BranchId, RequestNumber, RequestRevisionNumber, OperationId, amount/currency, category, description, requester and evidence references. RequestNumber is unique with SourceBranchId; each submitted revision receives a new OperationId unique with SourceBranchId. Prior revision state is retained in the append-only audit trail.
- Central approval is required before an expense is executed. Each immutable decision stores approver, decision, RequestRevisionNumber, reason, nullable ApprovedAmount (required for Approve) and timestamp; ApprovedAmount must be positive and no greater than the estimate for that exact request revision.
- Every revised request increments RequestRevisionNumber; an approval is valid only for the revision it records. Execution references ApprovedExpenseApprovalId and is accepted only when it identifies the latest applicable approval for the current request revision.
- Execution is recorded in Branch only after a valid Central approval command. A request can be executed at most once; enforce UNIQUE ExpenseRequestId and idempotent (SourceBranchId, OperationId) handling. The Central copy preserves Branch source GUIDs and cannot become an independent execution authority.
- ActualAmount must equal the referenced ApprovedAmount; if the amount differs, execution is blocked until Branch submits a revised request and Central records a new decision. Post-execution review is recorded separately and does not rewrite the approval or execution.
- Expense documents originate in Branch and are stored in managed object storage; SQL stores metadata, SHA-256 checksum, media type, positive SizeBytes and protected object reference. Central receives a synchronized metadata/reference copy under the same document GUID. Do not store file bytes in ordinary relational rows.
- Cash deposits are recorded as a Central header plus allocation lines to Branch/shift cash evidence. Allocations must belong to one Branch and totals must equal the deposit amount; over-allocation is rejected transactionally.
- Expense approval and execution must not be modeled as a general ledger or accounts-payable ledger.

## 3. Maintenance

Tables:
- Central: `maintenance.MaintainableAssets`, `maintenance.MaintenanceAssignments`, `maintenance.MaintenanceWorkLogs` (technician work/report/cost authority), `maintenance.MaintenanceDocuments`, `maintenance.MaintenanceRequestEvents`.
- Branch source facts: `maintenance.MaintenanceRequests` and the Branch confirmation copy/projection of `maintenance.MaintenanceWorkLogs`; Central keeps workflow/review copies of requests and synchronized confirmation evidence.

Physical rules:
- Each asset has a stable Guid and belongs to one Branch; asset code is unique on (BranchId, AssetCode) and immutable after activation.
- A maintenance request originates in one Branch and references a local asset by GUID when registered; MaintainableAssetId remains optional for unregistered equipment. Central review/assignment references the Branch request by correlation GUID, not FK.
- Assignment/reassignment requires Central authority and records assignee, scope, PriorityCode, reason, effective time and actor. PriorityCode is an allowlisted Central policy code; no numeric code family is inferred here.
- Technician work logs are Central-originated, append-only facts recording work performed, materials/notes, actual cost and actor/time; corrections are new entries.
- Operational-ready confirmation is a Branch-originated fact carried in the Branch copy/projection of the same work-log record GUID. The Branch-side projection carries `BranchOperationalConfirmation`, `ConfirmedByEmployeeId`, `ConfirmedAtUtc`, `ConfirmationOperationId` and `ConfirmationNotes`; Central-owned technician work description, report reference and cost remain Central authority and are not Branch-editable. Central synchronizes and preserves this evidence idempotently. It does not itself close the request; final review and closure remain Central-only. The exact Branch-side physical column subset is frozen with the final Central/Branch package audit; no separate business table is introduced.
- Maintenance documents use object storage with metadata/checksum and controlled access.
- Closing a request requires an explicit completion outcome and Central closure/approval where required by TD-23. A request cannot be silently deleted or reopened without a new audited event.

## 4. Alerts and notifications

Central tables:
- `alerts.AlertDefinitions`
- `alerts.AlertEvents`
- `alerts.AlertRecipients`
- `alerts.AlertDeliveries`
- `alerts.AlertAcknowledgements`
- `alerts.AlertActions`

Physical rules:
- AlertDefinitions are centrally versioned, enabled/disabled by authorized Central users, and define severity, routing, deduplication window and permitted action types.
- AlertEvents are immutable facts with a required unique EventKey and CorrelationId; duplicate ingestion of the same source event returns the existing alert.
- Recipients are materialized at alert creation so later role/assignment changes do not rewrite who was notified at the time.
- Each channel delivery attempt is a separate append-only AlertDeliveries row inserted after the attempt completes, with positive AttemptNumber, AttemptedAtUtc, final Sent/Failed outcome and IsTerminalFailure. IsTerminalFailure is true only when a failed attempt exhausts the retry policy. Enforce UNIQUE (AlertRecipientId, Channel, AttemptNumber). A retry inserts a new row; prior outcomes are never overwritten. Queued work is tracked outside this immutable attempt ledger. Failed notification never changes an expense, stock, order, payment or maintenance status.
- Acknowledgement records actor/time and are unique per alert recipient (one-to-zero-or-one); repeated acknowledgements are idempotent. Subsequent AlertActions remain append-only one-to-many history.
- AlertActions must reference an allowlisted action type and a business correlation ID. They do not execute arbitrary SQL, code, URLs or free-form commands.
- External notification provider secrets are held outside SQL and referenced through secure configuration.

## 5. Audit and security events

Central tables:
- `audit.AuditEntries`
- `audit.AuditChangeDetails`
- `audit.SecurityEvents`
- `audit.SecurityEventReviews`

Physical rules:
- AuditEntries are append-only and include ActorId, ActorType, action, module/entity identifiers, UTC timestamp, correlation/operation IDs, source and outcome. ActorId is a generic identity GUID and is not universally FK-constrained to auth.Users.
- AuditChangeDetails store only approved before/after values. Secrets, password hashes, OTP values, access tokens, payment credentials and sensitive provider payloads must be excluded or redacted before persistence.
- SecurityEvents are immutable detection facts; SecurityEventReviews record reviewer, classification, decision, notes and reviewed time without modifying the original event.
- Use indexes on EntityType + EntityId + OccurredAtUtc, ActorId + OccurredAtUtc, CorrelationId and EventType + OccurredAtUtc.
- Application roles and service identities receive insert-only permissions for audit/event tables where practical; ordinary application workflows cannot update/delete historical rows.
- Audit retention and archival duration must be configurable only through an approved retention policy and must preserve statutory/business requirements. No hard-coded destructive purge is introduced by this document.

## 6. Reporting

- `reporting.ReportRunRecords` is optional and may be included only if report execution history is needed.
- Reporting read models are derived projections; they never become an authority for inventory, sales, payment, customer, procurement or accounting facts.
- Every report run stores report key/version, requested filters (validated and non-secret), requester, requested/start/completion timestamps, status, row count and correlation ID.
- Long-running report generation must be asynchronous and idempotent; generated exports live in managed object storage with protected access and expiry metadata. SQL stores only the protected output reference and expiry timestamp.
- No reporting table may be used to update operational source records.

## 7. Concurrency, idempotency and retention

- Mutable request/approval/assignment headers use rowversion.
- Every cross-boundary request, execution acknowledgement and alert ingestion has a stable OperationId/EventKey and durable Inbox/Outbox handling under TD-12.
- Unique constraints prevent duplicate expense execution, duplicate alert event ingestion, duplicate delivery-attempt sequence numbers and duplicate acknowledgement.
- No physical deletion of financial, operational, audit or security history through ordinary user workflows.
- Retention jobs must be bounded, observable, resumable and separately authorized. Deletion/archival must never remove rows still referenced by legal, financial, stock or dispute history.

## 8. Migration gate

Before DbContext/migrations:
1. Reconcile exact TD-23 columns and all table names against TD-13 and TD-14.
2. Confirm Branch-owned request/execution/document-metadata columns, the Branch confirmation-only MaintenanceWorkLogs projection shape, and the corresponding Central synchronized projection shape.
3. Confirm object-storage metadata contracts and access controls.
4. Confirm retention periods and archival authority; do not invent a retention duration.
5. Add SQL Server integration tests for approval-before-execution, duplicate execution, concurrent cash-deposit allocation, alert deduplication, append-only audit and retry-safe retention.


## 9. Approved audit actor column name

The generic audit actor column is `ActorId uniqueidentifier NULL` in both Central and Branch AuditEntries. This replaces any reference to `ActorUserId` in audit indexing or mapping. ActorType identifies the namespace; do not add a universal FK to auth.Users because Service/System actors are valid. The actor/time index is (ActorId, OccurredAtUtc).


## 10. Numeric code CHECK constraints

The following named CHECK constraints are required for the TD-23 code columns. For Branch-originated facts with Central synchronized copies, the same constraint name and predicate are applied independently in both databases. These are design contracts; no executable DDL or migrations are created by this supplement.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Branch and Central copy | `operations.ExpenseRequests.RequestStatus` | ExpenseRequestStatus | `CK_ExpenseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6,7)` |
| Branch and Central reference | `operations.ExpenseRequestDocuments.DocumentStage` | ExpenseDocumentStage | `CK_ExpenseRequestDocuments_DocumentStage_Code` | `DocumentStage IN (1,2,3,4,5)` |
| Central | `operations.ExpenseApprovals.Decision` | ExpenseDecision | `CK_ExpenseApprovals_Decision_Code` | `Decision IN (1,2,3)` |
| Branch and Central copy | `operations.ExpenseExecutions.ExecutionStatus` | ExpenseExecutionStatus | `CK_ExpenseExecutions_ExecutionStatus_Code` | `ExecutionStatus IN (1,2,3)` |
| Central | `operations.CashDeposits.DepositStatus` | DepositStatus | `CK_CashDeposits_DepositStatus_Code` | `DepositStatus IN (1,2,3,4,5,6)` |
| Central and Branch asset projection | `maintenance.MaintainableAssets.AssetType` | AssetType | `CK_MaintainableAssets_AssetType_Code` | `AssetType IN (1,2,3,4,5,6)` |
| Central and Branch asset projection | `maintenance.MaintainableAssets.AssetStatus` | AssetStatus | `CK_MaintainableAssets_AssetStatus_Code` | `AssetStatus IN (1,2,3)` |
| Branch and Central workflow copy | `maintenance.MaintenanceRequests.Urgency` | MaintenanceUrgency | `CK_MaintenanceRequests_Urgency_Code` | `Urgency IN (1,2,3,4)` |
| Branch and Central workflow copy | `maintenance.MaintenanceRequests.RequestStatus` | MaintenanceRequestStatus | `CK_MaintenanceRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5,6,7,8)` |
| Central | `maintenance.MaintenanceAssignments.AssignmentStatus` | MaintenanceAssignmentStatus | `CK_MaintenanceAssignments_AssignmentStatus_Code` | `AssignmentStatus IN (1,2,3,4)` |
| Central | `maintenance.MaintenanceDocuments.DocumentType` | MaintenanceDocumentType | `CK_MaintenanceDocuments_DocumentType_Code` | `DocumentType IN (1,2,3,4,5)` |
| Central | `maintenance.MaintenanceRequestEvents.EventType` | MaintenanceEventType | `CK_MaintenanceRequestEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6,7,8)` |
| Central | `alerts.AlertDefinitions.Importance` | AlertImportance | `CK_AlertDefinitions_Importance_Code` | `Importance IN (1,2,3,4,5)` |
| Central | `alerts.AlertEvents.ImportanceSnapshot` | AlertImportance | `CK_AlertEvents_ImportanceSnapshot_Code` | `ImportanceSnapshot IN (1,2,3,4,5)` |
| Central | `alerts.AlertEvents.AlertStatus` | AlertStatus | `CK_AlertEvents_AlertStatus_Code` | `AlertStatus IN (1,2,3,4,5)` |
| Central | `alerts.AlertRecipients.RecipientStatus` | AlertRecipientStatus | `CK_AlertRecipients_RecipientStatus_Code` | `RecipientStatus IN (1,2,3,4)` |
| Central | `alerts.AlertDeliveries.Channel` | AlertNotificationChannel | `CK_AlertDeliveries_Channel_Code` | `Channel IN (1,2,3)` |
| Central | `alerts.AlertDeliveries.DeliveryStatus` | AlertDeliveryStatus | `CK_AlertDeliveries_DeliveryStatus_Code` | `DeliveryStatus IN (1,2,3)` |
| Central | `alerts.AlertActions.ActionType` | AlertActionType | `CK_AlertActions_ActionType_Code` | `ActionType IN (1,2,3,4)` |
| Central and Branch local | `audit.AuditEntries.ActorType` | AuditActorType | `CK_AuditEntries_ActorType_Code` | `ActorType IN (1,2,3,4)` |
| Central and Branch local | `audit.AuditEntries.Source` | AuditSource | `CK_AuditEntries_Source_Code` | `Source IN (1,2,3,4)` |
| Central and Branch local | `audit.AuditEntries.Outcome` | AuditOutcome | `CK_AuditEntries_Outcome_Code` | `Outcome IN (1,2,3)` |
| Central and Branch-originated | `audit.SecurityEvents.EventType` | SecurityEventType | `CK_SecurityEvents_EventType_Code` | `EventType IN (1,2,3,4,5,6)` |
| Central and Branch-originated | `audit.SecurityEvents.Severity` | SecuritySeverity | `CK_SecurityEvents_Severity_Code` | `Severity IN (1,2,3,4)` |
| Central and Branch-originated | `audit.SecurityEvents.Source` | SecuritySource | `CK_SecurityEvents_Source_Code` | `Source IN (1,2)` |
| Central and Branch-originated | `audit.SecurityEvents.ReviewStatus` | SecurityReviewStatus | `CK_SecurityEvents_ReviewStatus_Code` | `ReviewStatus IN (1,2,3,4)` |
| Central | `audit.SecurityEventReviews.ReviewOutcome` | SecurityReviewOutcome | `CK_SecurityEventReviews_ReviewOutcome_Code` | `ReviewOutcome IN (1,2,3,4)` |
| Central | `reporting.ReportRunRecords.RunStatus` | ReportRunStatus | `CK_ReportRunRecords_RunStatus_Code` | `RunStatus IN (1,2,3,4)` |

### 10.1 Semantic safeguards

1. TD-23 `AssetType` is a general maintainable-asset catalogue. It is not the TD-15 `RegisteredDeviceType`; Refrigerator is valid here but intentionally excluded from the registered access-device catalogue.
2. `AlertImportance` is shared by AlertDefinitions.Importance and AlertEvents.ImportanceSnapshot. It is not interchangeable with TD-23 `SecuritySeverity`, despite overlapping labels.
3. `AlertNotificationChannel` (InApp/Email/MobilePush) is distinct from TD-22 customer-notification channels (Website/Email).
4. `AuditSource` (Central/Branch/API/Worker) and `SecuritySource` (Central/Branch) are separate code families with different allowlists. Do not share an enum or constraint.
5. AuditEntries are stored locally in both databases; apply the same code contracts to each local copy. SecurityEvents may originate in Branch and synchronize to Central; preserve the source values exactly.
6. PayrollTrackingRecords has no status/code catalogue in this release. Do not invent payroll codes or a payroll workflow.
7. CHECK allowlists do not replace Application workflow transition rules, authorization, actor validation or append-only history requirements.
8. AlertDeliveryStatus retains the registry's Pending/Sent/Failed catalogue, but immutable attempt rows are inserted only after dispatch completes and therefore persist final Sent/Failed outcomes. Pending work is tracked outside AlertDeliveries.


## 11. Approved Operations / Maintenance / Alerts / Reporting reconciliation — 2026-12-03

This section records the owner's approval of the following physical mapping clarifications:

- ExpenseRequests use unique (SourceBranchId, RequestNumber) and (SourceBranchId, OperationId) keys. ExpenseApprovals retain decision history tied to RequestRevisionNumber and require ApprovedAmount for approval; ExpenseExecutions reference the exact approved decision, have UNIQUE ExpenseRequestId and retain SourceBranchId plus idempotent operation identity.
- Expense document metadata includes a positive SizeBytes value and SHA-256 of exact file bytes; object storage remains the file authority.
- MaintainableAssets enforce UNIQUE (BranchId, AssetCode). MaintenanceAssignments preserve assignee, scope, priority, reason, effective time and actor.
- Technician work/cost originates in Central. Branch operational-ready confirmation is Branch-originated, idempotently synchronized evidence; only Central may close the request.
- AlertEvents enforce a unique EventKey. AlertDeliveries is an append-only attempt ledger inserted after each completed attempt, with final Sent/Failed outcome, IsTerminalFailure and UNIQUE (AlertRecipientId, Channel, AttemptNumber); retries append rows rather than updating earlier attempts. AlertAcknowledgements are unique per AlertRecipientId.
- ReportRunRecords retain report version, lifecycle timestamps, row count, correlation ID and protected export expiry metadata.

The physical constraints are design contracts only. SQL Server 2025 unique-index, idempotency, append-only and transaction tests remain required. No EF Core mapping, DbContext, DDL or migration is created by this document.


## 12. Required unique indexes and idempotency keys

The following named unique indexes are required by the TD-23 / TD-32J reconciliation. For Branch-originated tables with Central synchronized copies, apply the relevant source-identity constraint independently within each database:

| Table | Required unique index | Key columns | Purpose |
|---|---|---|---|
| `operations.ExpenseRequests` | `UX_ExpenseRequests_SourceBranchId_RequestNumber` | `(SourceBranchId, RequestNumber)` | Stable Branch-scoped request number |
| `operations.ExpenseRequests` | `UX_ExpenseRequests_SourceBranchId_OperationId` | `(SourceBranchId, OperationId)` | Request ingestion idempotency |
| `operations.ExpenseExecutions` | `UX_ExpenseExecutions_ExpenseRequestId` | `(ExpenseRequestId)` | At most one execution per request |
| `operations.ExpenseExecutions` | `UX_ExpenseExecutions_SourceBranchId_OperationId` | `(SourceBranchId, OperationId)` | Execution ingestion idempotency |
| `maintenance.MaintainableAssets` | `UX_MaintainableAssets_BranchId_AssetCode` | `(BranchId, AssetCode)` | Asset code unique within Branch |
| `alerts.AlertEvents` | `UX_AlertEvents_EventKey` | `(EventKey)` | Source-event deduplication |
| `alerts.AlertDeliveries` | `UX_AlertDeliveries_Recipient_Channel_AttemptNumber` | `(AlertRecipientId, Channel, AttemptNumber)` | Unique append-only attempt sequence |
| `alerts.AlertAcknowledgements` | `UX_AlertAcknowledgements_AlertRecipientId` | `(AlertRecipientId)` | At most one acknowledgement per recipient |

`ExpenseApprovals.RequestRevisionNumber` identifies the exact request revision evaluated. The Branch execution stores `ApprovedExpenseApprovalId` as a GUID correlation; Central's synchronized execution projection may enforce a Central-local FK to the corresponding approval row. No cross-database FK is introduced.

All listed indexes are design contracts, not deployed SQL evidence. They must be implemented and tested against SQL Server 2025 before physical approval.


### 12.1 Supporting row-local CHECK constraints

| Table | Required named CHECK | Predicate |
|---|---|---|
| `operations.ExpenseRequests` | `CK_ExpenseRequests_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
| `operations.ExpenseApprovals` | `CK_ExpenseApprovals_RequestRevisionNumber_Positive` | `RequestRevisionNumber > 0` |
| `operations.ExpenseApprovals` | `CK_ExpenseApprovals_ApprovedAmount_ByDecision` | Approve requires `(Decision = 1 AND ApprovedAmount > 0) OR (Decision IN (2,3) AND ApprovedAmount IS NULL)` |
| `operations.ExpenseRequestDocuments` | `CK_ExpenseRequestDocuments_SizeBytes_Positive` | `SizeBytes > 0` |
| `maintenance.MaintenanceWorkLogs` | `CK_MaintenanceWorkLogs_BranchConfirmation_Complete` | When `BranchOperationalConfirmation IS NOT NULL`, `ConfirmedByEmployeeId`, `ConfirmedAtUtc` and `ConfirmationOperationId` are all NOT NULL |
| `alerts.AlertDeliveries` | `CK_AlertDeliveries_AttemptNumber_Positive` | `AttemptNumber > 0` |
| `alerts.AlertDeliveries` | `CK_AlertDeliveries_TerminalFailure_Outcome` | `IsTerminalFailure = 0 OR DeliveryStatus = 3` |
| `reporting.ReportRunRecords` | `CK_ReportRunRecords_ReportVersion_Positive` | `ReportVersion > 0` |
| `reporting.ReportRunRecords` | `CK_ReportRunRecords_RowCount_NonNegative` | `RowCount IS NULL OR RowCount >= 0` |

`MaintenanceAssignments.EffectiveAtUtc` is enforced as NOT NULL, not by a CHECK constraint. Cross-row rules (approval revision matching, actual-versus-approved amount and Central closure authority) remain transactional Application/SQL workflow invariants, not row-local CHECK constraints.
