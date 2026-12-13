# TD-50 — Operations, Maintenance, Alerts, Audit and Reporting Physical Audit (Batch 10)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #248 merge (`5344147390774c9dd82aa360fb4d297c17f8ec7c`)  
**Scope:** TD-13 §§3.11–3.12; TD-14 §§10–14; TD-23 Operations/Maintenance/Alerts/Audit/Reporting logical schema; TD-32J physical mapping, unique indexes, CHECK constraints and FK/delete audit.  
**Status:** Source crosswalk completed; one deliberately deferred payroll placeholder remains unmapped. Physical integrity findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles 25 Operations/Maintenance/Alerts/Audit/Reporting inventory entries against TD-23 and TD-32J. It checks Branch request/execution versus Central approval, cash-deposit source identities, maintenance asset/assignment lineage, alert retry history, append-only audit/security records, report-run retention and actor FK policy.

A documented physical rule is not proof of deployed SQL behavior. At the time of the original audit, no SQL Server 2025 catalog or isolated integration environment was available. Subsequent targeted isolated SQL Server 2025 contract evidence was added by PR #311 (2026-12-13), recorded below; it does not authorize EF Core, production DDL or migrations.

## 2. TD-13 inventory-to-source crosswalk

All 25 inventory entries have an identifiable source. Twenty-four have detailed logical/physical column specifications; `operations.PayrollTrackingRecords` is the explicitly deferred placeholder with no approved fields or physical table mapping.

| # | Table | Logical source | Physical source / status |
|---:|---|---|---|
| 1 | `operations.ExpenseCategories` | TD-23 §3.1 | TD-32J §§2, 10, 13.1 |
| 2 | `operations.ExpenseRequests` | TD-23 §3.2 | TD-32J §§2, 10, 13.1 |
| 3 | `operations.ExpenseRequestDocuments` | TD-23 §3.3 | TD-32J §§2, 10, 12.1, 13.1 |
| 4 | `operations.ExpenseApprovals` | TD-23 §3.4 | TD-32J §§2, 10, 13.1 |
| 5 | `operations.ExpenseExecutions` | TD-23 §3.5 | TD-32J §§2, 10, 12.1, 13.1 |
| 6 | `operations.PayrollTrackingRecords` | TD-23 §4.1 | **Deferred placeholder only** — no approved columns, supporting tables, DDL or migration |
| 7 | `operations.CashDeposits` | TD-23 §5.1 | TD-32J §§2, 10, 13.1 |
| 8 | `operations.CashDepositLines` | TD-23 §5.2 | TD-32J §§2, 10, 12.1, 13.1 |
| 9 | `maintenance.MaintainableAssets` | TD-23 §6.1 | TD-32J §§3, 12, 13.2 |
| 10 | `maintenance.MaintenanceRequests` | TD-23 §6.2 | TD-32J §§3, 10, 13.2 |
| 11 | `maintenance.MaintenanceAssignments` | TD-23 §6.3 | TD-32J §§3, 10, 12, 13.2, 14 |
| 12 | `maintenance.MaintenanceWorkLogs` | TD-23 §6.4 | TD-32J §§3, 10, 12, 13.2 |
| 13 | `maintenance.MaintenanceDocuments` | TD-23 §6.5 | TD-32J §§3, 10, 12.1, 13.2 |
| 14 | `maintenance.MaintenanceRequestEvents` | TD-23 §6.5 | TD-32J §§3, 10, 13.2 |
| 15 | `alerts.AlertDefinitions` | TD-23 §7.1 | TD-32J §§4, 10, 13.3 |
| 16 | `alerts.AlertEvents` | TD-23 §7.2 | TD-32J §§4, 10, 12, 13.3 |
| 17 | `alerts.AlertRecipients` | TD-23 §7.3 | TD-32J §§4, 10, 13.3 |
| 18 | `alerts.AlertDeliveries` | TD-23 §7.4 | TD-32J §§4, 10, 12, 13.3 |
| 19 | `alerts.AlertAcknowledgements` | TD-23 §7.5 | TD-32J §§4, 10, 12, 13.3 |
| 20 | `alerts.AlertActions` | TD-23 §7.5 | TD-32J §§4, 10, 13.3 |
| 21 | `audit.AuditEntries` | TD-23 §8.1 | TD-32J §§5, 9, 13.4 |
| 22 | `audit.AuditChangeDetails` | TD-23 §8.1 | TD-32J §§5, 9, 13.4 |
| 23 | `audit.SecurityEvents` | TD-23 §8.2 | TD-32J §§5, 9, 13.4 |
| 24 | `audit.SecurityEventReviews` | TD-23 §8.2 | TD-32J §§5, 9, 13.4 |
| 25 | `reporting.ReportRunRecords` | TD-23 §9 | TD-32J §6 |

**Crosswalk result:** 25/25 inventory entries are accounted for; 24 have detailed physical specifications and one is intentionally deferred. No payroll schema is inferred.

## 3. Reconciliations confirmed

1. **Expense authority:** Branch originates expense requests, documents and execution facts. Central owns categories, approval decisions and review. Branch execution is permitted only after a valid Central approval command and is idempotent/at-most-once per request.
2. **Approval revision:** ExpenseApprovals retain immutable decisions by RequestRevisionNumber. ExpenseExecutions preserve the exact ApprovedExpenseApprovalId; Branch stores the Central approval GUID as correlation and the Central synchronized execution copy may use a Central-local FK.
3. **Documents:** Expense and maintenance attachments store metadata, checksum, media type, size and protected object reference; file bytes remain in managed object storage.
4. **Cash deposits:** Central owns deposit headers and lines. Shift/reconciliation IDs originate in Branch and are correlations, never cross-database FKs. A source shift/reconciliation cannot be deposited twice.
5. **Maintenance:** MaintainableAssets is a Central master with Branch reference projection. Requests originate in Branch; Central assigns/records technician work; Branch stores only the confirmation projection defined in TD-32J §14 (same MaintenanceWorkLogId, Branch-local request FK and confirmation evidence); Central retains work/report/cost and final closure authority. Documents and request events preserve history.
6. **Alerts:** AlertEvents are immutable facts with unique EventKey. AlertDeliveries is an append-only completed-attempt ledger; retries append new rows and never overwrite outcomes. Acknowledgements are unique per recipient; AlertActions are append-only.
7. **Audit/security:** AuditEntries and AuditChangeDetails are local to each database; generic ActorId/ActorType and EntityId are intentionally polymorphic. SecurityEvents are Central-authoritative with Branch source synchronization; SecurityEventReviews are Central-local.
8. **Reporting:** ReportRunRecords preserve report key/version, validated non-secret filters, lifecycle timestamps, row count, correlation and protected export expiry. They are execution history, not a new data warehouse.
9. **Payroll:** PayrollTrackingRecords is a tracking placeholder only. No salary calculation, payslip, attendance/leave or statutory payroll workflow is approved.
10. **Delete behavior:** TD-32J §13 enumerates same-database NO ACTION FKs. Cross-database Branch source GUIDs and generic actor/correlation IDs are not SQL FKs.

## 4. Findings requiring resolution

### F-50-01 — Expense execution approval must belong to the same request

**Severity:** High — financial authorization integrity.

TD-23 §3.5 requires ExpenseExecutions to reference the exact approved decision. TD-32J §13.1 lists separate Central-local FKs from the execution projection to ExpenseRequests and ExpenseApprovals, but does not define a composite key proving that ApprovedExpenseApprovalId belongs to the same ExpenseRequestId. Two valid independent FKs could permit an execution for Request A to reference an approval for Request B.

**Required reconciliation:** define an alternate key on ExpenseApprovals (ExpenseApprovalId, ExpenseRequestId) and a composite FK from the Central synchronized ExpenseExecutions projection (ApprovedExpenseApprovalId, ExpenseRequestId). The Branch execution retains the approval GUID as Central correlation only. Add negative tests for cross-request approval IDs and wrong RequestRevisionNumber.

**Disposition — design reconciled (2026-12-09):** `ExpenseApprovals` exposes alternate key `(ExpenseApprovalId, ExpenseRequestId)` on existing columns and the Central synchronized `ExpenseExecutions` projection enforces composite FK `(ApprovedExpenseApprovalId, ExpenseRequestId)` → `ExpenseApprovals(ExpenseApprovalId, ExpenseRequestId)`, both `ON DELETE NO ACTION` (owner-approved; no column added). The single-column FK `ApprovedExpenseApprovalId` → `ExpenseApprovals` is retained as the parent reference. The Branch execution row keeps the approval GUID as Central correlation only. Recorded in TD-32J §13.1 and TD-23 §3.5; TD-14 §10 is aligned. **SQL Server 2025 contract evidence recorded in PR #311 (2026-12-13):** the matching approval/request tuple is accepted; an approval belonging to a different request is rejected (547); referenced approval deletion is blocked; and the composite FK is enabled/trusted with `ON DELETE NO ACTION`. `RequestRevisionNumber`, approval amount equality, one-time execution, replay/idempotency and Branch/Central transaction consistency remain Application/transaction gates.

### F-50-02 — Maintenance asset and work-log assignment tuple integrity is incomplete

**Severity:** High — maintenance scope and asset ownership integrity.

TD-13 states MaintainableAssets has a Branch reference projection. TD-23 §6.2 allows MaintenanceRequests.MaintainableAssetId when a registered asset exists; TD-32J §13.2 makes the local FK conditional on the asset projection being persisted. Since the Branch projection is approved, the condition needs an explicit Branch-local mapping. Separate BranchId and MaintainableAssetId references also do not prove the asset belongs to the same Branch as the request.

TD-23 §6.4 and TD-32J §13.2 separately FK MaintenanceWorkLogs.MaintenanceRequestId and MaintenanceAssignmentId, but do not prove that the assignment belongs to that same request.

**Required reconciliation:**
- Define Branch-local NO ACTION FK from MaintenanceRequests.MaintainableAssetId to the Branch MaintainableAssets projection when populated.
- Define/approve an alternate key (MaintainableAssetId, BranchId) and composite FK from MaintenanceRequests to prove same-Branch ownership.
- Define/approve an alternate key (MaintenanceAssignmentId, MaintenanceRequestId) and composite FK from MaintenanceWorkLogs to prove the selected assignment belongs to the same request.
- Preserve optional asset reference for unregistered equipment and Central-local relationships on synchronized copies. No cross-database FK.

**Disposition — design reconciled (2026-12-09):** all required tuples use existing columns only (owner-approved; no helper column added). (1) The Branch-local `MaintainableAssets` projection is approved, so `MaintenanceRequests.MaintainableAssetId` now has an explicit Branch-local `ON DELETE NO ACTION` FK when populated, plus composite FK `(BranchId, MaintainableAssetId)` → `MaintainableAssets(BranchId, MaintainableAssetId)` (alternate key on existing columns) proving same-Branch asset ownership; the optional reference for unregistered equipment is preserved and the Central synchronized copy enforces the same local relationships. (2) `MaintenanceAssignments` exposes alternate key `(MaintenanceAssignmentId, MaintenanceRequestId)` and `MaintenanceWorkLogs` enforces composite FK `(MaintenanceRequestId, MaintenanceAssignmentId)` → `MaintenanceAssignments` on the same column set so the selected assignment belongs to the same request, alongside the existing single-column FKs. Recorded in TD-32J §13.2, TD-23 §6.2/§6.4 constraints and TD-14 §10. No cross-database FK. **SQL Server 2025 contract evidence recorded in PR #311 (2026-12-13):** a same-Branch asset tuple rejects an asset owned by another Branch; a work log rejects an assignment belonging to another request; and the relevant FKs are enabled/trusted with `ON DELETE NO ACTION`. Unregistered-asset behavior, reassignment history, completion confirmation and Central closure remain Application/runtime gates.

### F-50-03 — CashDepositLines source shift/reconciliation correlation needs a Central projection integrity decision

**Severity:** Medium — cash custody and deposit provenance.

TD-23 §5.2 and TD-32J §13.1 describe CashDepositLines.CashierShiftId and CashDrawerReconciliationId as Branch-origin GUID correlations with no cross-database FK. However, TD-32G defines Central synchronized history copies of CashierShifts and CashDrawerReconciliations. The current wording does not state whether a Central-local FK to those synchronized copies is intentionally omitted or merely not yet mapped.

**Required decision:** choose either:
- Add Central-local NO ACTION FKs from CashDepositLines to the synchronized Central CashierShifts and CashDrawerReconciliations copies, including a same-SourceBranchId tuple where needed; or
- Retain correlation-only IDs and specify the exact synchronization/validation transaction that proves both source rows exist, belong to SourceBranchId and cannot be deposited twice.

Never add a cross-database FK to Branch tables.

**Disposition — design reconciled (2026-12-09):** the owner approved option 1 — Central-local `NO ACTION` FKs with the `SourceBranchId` helper shape. `operations.CashDepositLines` gains a required `SourceBranchId` column (the deposit's source Branch, denormalized from `CashDeposits.SourceBranchId`) with composite FK `(CashDepositId, SourceBranchId)` → `operations.CashDeposits (CashDepositId, SourceBranchId)` (new alternate key on existing columns), plus `(SourceBranchId, CashierShiftId)` → Central synchronized `sales.CashierShifts (SourceBranchId, SourceRecordId)` and `(SourceBranchId, CashDrawerReconciliationId)` → Central synchronized `sales.CashDrawerReconciliations (SourceBranchId, SourceRecordId)` — both same-database Central projection FKs, never a cross-database FK to Branch tables. Unique source keys `UX_CashDepositLines_CashierShiftId` and `UX_CashDepositLines_CashDrawerReconciliationId` prevent a Branch shift/reconciliation from appearing in more than one deposit, and `UX_CashDepositLines_SourceBranchId_SourceBranchOperationId` makes repeated line ingestion idempotent. Recorded in TD-23 §5.1/§5.2, TD-32J §12/§13.1/§13.5 and TD-14 §10. This is an owner-approved schema-shape change (one new column plus keys). **SQL Server 2025 contract evidence recorded in PR #311 (2026-12-13):** matching deposit/source-Branch, shift and reconciliation tuples are accepted; wrong-Branch tuples are rejected (547); duplicate shift/reconciliation/source-operation facts are rejected by unique constraints (2627); FK metadata is enabled/trusted with `ON DELETE NO ACTION`. Deposit ingestion race/idempotency and transactional reconciliation remain runtime gates.

### F-50-04 — Central actor/employee FK policy requires explicit per-field disposition

**Severity:** Medium — audit attribution and referential-integrity ambiguity.

TD-32J §13.5 deliberately does not infer FKs for generic actor/user/employee columns. That is correct for Branch employee GUID correlations and polymorphic AuditEntries.ActorId, but several Central-owned fields have typed local identities and Central auth/organization tables are present.

Fields requiring an explicit local-FK or correlation decision include:
- ExpenseApprovals.DecidedByUserId; ExpenseExecutions.ReviewedByUserId.
- CashDeposits.ReceivedByUserId and ReviewedByUserId.
- MaintenanceAssignments.AssignedByUserId and AssignedEmployeeId; MaintenanceWorkLogs.TechnicianEmployeeId.
- MaintenanceDocuments.UploadedByUserId; MaintenanceRequestEvents.ActorUserId.
- AlertDefinitions.CreatedByUserId; AlertRecipients.EmployeeId; AlertAcknowledgements.AcknowledgedByUserId; AlertActions.RecordedByUserId.
- SecurityEvents.ActorUserId and SecurityEventReviews.ReviewedByUserId.
- ReportRunRecords.RequestedByUserId.

**Required reconciliation:** map each Central typed UserId to auth.Users.UserId and each EmployeeId to org.Employees.EmployeeId where valid, using NO ACTION; where an actor may be Service/System/provider or a Branch-origin employee, document ActorType/ActorKind and the non-FK correlation policy. Keep generic audit ActorId polymorphic and do not add universal FKs.

**Disposition — design reconciled (2026-12-09):** a per-field actor matrix (18 rows) is recorded in TD-32J §13.7 and summarized in TD-14 §10 (owner-approved policy). Typed Central `UserId` fields labelled Central actor/reviewer/user get Central-local `ON DELETE NO ACTION` FKs to `auth.Users(UserId)`: `ExpenseApprovals.DecidedByUserId`, `ExpenseExecutions.ReviewedByUserId` (Central synchronized projection only — the Branch origin row keeps the Central reviewer GUID as correlation, same split as `ApprovedExpenseApprovalId`), `CashDeposits.ReceivedByUserId`/`ReviewedByUserId`, `MaintenanceAssignments.AssignedByUserId`, `AlertDefinitions.CreatedByUserId`, `AlertAcknowledgements.AcknowledgedByUserId`, `AlertActions.RecordedByUserId`, `SecurityEventReviews.ReviewedByUserId` and `ReportRunRecords.RequestedByUserId`. `alerts.AlertRecipients.EmployeeId` gets a Central-local NO ACTION FK to `org.Employees(EmployeeId)`. Typed correlations with no FK: `SecurityEvents.ActorUserId` (employee/customer/service multi-namespace identity), `MaintenanceDocuments.UploadedByUserId` and `MaintenanceRequestEvents.ActorUserId` (mixed Central and Branch-origin actors), and Branch-origin actor values on Branch rows (validated through the session/snapshot context, never FK to Central identity tables). `AuditEntries.ActorId` stays polymorphic. Two fields named in this finding — `MaintenanceAssignments.AssignedEmployeeId` and `MaintenanceWorkLogs.TechnicianEmployeeId` — are **not present** in the approved TD-23 §6.3/§6.4 column sets (assignment identifies the technician by `TechnicianName`/`ServiceProviderName`; work logs carry Branch `ConfirmedByEmployeeId` only); they are documented as absent with no FK, and any future addition requires explicit owner approval and the `org.Employees` policy. No column or table is added. **SQL Server 2025 contract evidence recorded in PR #311 (2026-12-13):** eleven typed Central User/Employee actor FKs are instantiated; valid principals are accepted, unknown principals rejected (547), referenced principal deletion blocked, and every FK is enabled/trusted with `ON DELETE NO ACTION`. Mixed actor namespaces and runtime actor/session validation remain outside this DDL proof.

### F-50-05 — PayrollTrackingRecords remains intentionally unmapped

**Severity:** Release-scope guardrail.

TD-13 §3.11 and TD-23 §4.1 define PayrollTrackingRecords as a Central tracking placeholder. FIN-03 scope, columns, supporting entities and business calculations remain deferred. TD-32J explicitly prohibits inventing a payroll engine or statutory payroll workflow.

**Required implementation guardrail:** keep PayrollTrackingRecords out of EF entities/DbSets, repositories, DDL and migrations until FIN-03 is explicitly approved and the schema is separately designed. Retain the inventory placeholder without adding assumed fields.

## 5. Additional evidence gates

- **Completed in PR #311:** isolated SQL Server 2025 positive/negative contract tests for same-request expense approval, same-Branch maintenance asset, same-request work-log assignment, cash-deposit source/Branch/shift/reconciliation tuples and source uniqueness, plus typed Central actor FKs. FK metadata and NO ACTION behavior are verified.
- Remaining Application/transaction gates: expense request-revision matching, exact approval amount, one-time execution, duplicate command replay and Branch/Central copy consistency.
- Remaining Maintenance runtime gates: unregistered assets, reassignment history, completion confirmation and Central closure (wrong-Branch asset tuple is covered by PR #311).
- Alert tests for duplicate EventKey ingestion, append-only retry sequence, terminal failure and idempotent acknowledgement.
- Remaining Audit/security runtime gates: immutable records, ActorType handling, service/system actors, synchronized Branch events and retention/controlled archival; PR #311 covers only typed User/Employee FK subset.
- ReportRunRecords tests for filter validation, row count, export expiry and secret redaction.
- Payroll placeholder remains excluded from first-release physical implementation.
- Whole-package Central/Branch sign-off and SQL Server runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Operations/Maintenance/Alerts/Audit/Reporting inventory: **25/25 accounted for**.
- Detailed physical table specifications: **24**; PayrollTrackingRecords remains one intentionally deferred placeholder.
- F-50-01, F-50-02, F-50-03 and F-50-04: **design reconciled 2026-12-09 and targeted SQL Server 2025 contract evidence recorded in PR #311 (2026-12-13)**. The tests use isolated contract DDL and do not establish production deployment, migration parity or runtime transaction behavior. F-50-05: **release-scope guardrail** (PayrollTrackingRecords placeholder, recorded as such in TD-52). No schema shape was changed by this audit itself; the F-50-03 helper column and keys are a separately owner-approved phase-5d design decision recorded in TD-23 §5 and TD-32J §12/§13.1.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover the five Offline/Sync infrastructure tables using TD-12, the sync ownership decisions in TD-10/TD-11 and the relevant physical consistency rules. This is the final inventory batch before the global reconciliation gate.
