# TD-50 — Operations, Maintenance, Alerts, Audit and Reporting Physical Audit (Batch 10)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #248 merge (`5344147390774c9dd82aa360fb4d297c17f8ec7c`)  
**Scope:** TD-13 §§3.11–3.12; TD-14 §§10–14; TD-23 Operations/Maintenance/Alerts/Audit/Reporting logical schema; TD-32J physical mapping, unique indexes, CHECK constraints and FK/delete audit.  
**Status:** Source crosswalk completed; one deliberately deferred payroll placeholder remains unmapped. Physical integrity findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles 25 Operations/Maintenance/Alerts/Audit/Reporting inventory entries against TD-23 and TD-32J. It checks Branch request/execution versus Central approval, cash-deposit source identities, maintenance asset/assignment lineage, alert retry history, append-only audit/security records, report-run retention and actor FK policy.

A documented physical rule is not proof of deployed SQL behavior. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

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
| 11 | `maintenance.MaintenanceAssignments` | TD-23 §6.3 | TD-32J §§3, 10, 12, 13.2 |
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
5. **Maintenance:** MaintainableAssets is a Central master with Branch reference projection. Requests originate in Branch; Central assigns/records work; Branch confirms operational readiness; Central closes the request. Work logs, documents and request events preserve history.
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

### F-50-02 — Maintenance asset and work-log assignment tuple integrity is incomplete

**Severity:** High — maintenance scope and asset ownership integrity.

TD-13 states MaintainableAssets has a Branch reference projection. TD-23 §6.2 allows MaintenanceRequests.MaintainableAssetId when a registered asset exists; TD-32J §13.2 makes the local FK conditional on the asset projection being persisted. Since the Branch projection is approved, the condition needs an explicit Branch-local mapping. Separate BranchId and MaintainableAssetId references also do not prove the asset belongs to the same Branch as the request.

TD-23 §6.4 and TD-32J §13.2 separately FK MaintenanceWorkLogs.MaintenanceRequestId and MaintenanceAssignmentId, but do not prove that the assignment belongs to that same request.

**Required reconciliation:**
- Define Branch-local NO ACTION FK from MaintenanceRequests.MaintainableAssetId to the Branch MaintainableAssets projection when populated.
- Define/approve an alternate key (MaintainableAssetId, BranchId) and composite FK from MaintenanceRequests to prove same-Branch ownership.
- Define/approve an alternate key (MaintenanceAssignmentId, MaintenanceRequestId) and composite FK from MaintenanceWorkLogs to prove the selected assignment belongs to the same request.
- Preserve optional asset reference for unregistered equipment and Central-local relationships on synchronized copies. No cross-database FK.

### F-50-03 — CashDepositLines source shift/reconciliation correlation needs a Central projection integrity decision

**Severity:** Medium — cash custody and deposit provenance.

TD-23 §5.2 and TD-32J §13.1 describe CashDepositLines.CashierShiftId and CashDrawerReconciliationId as Branch-origin GUID correlations with no cross-database FK. However, TD-32G defines Central synchronized history copies of CashierShifts and CashDrawerReconciliations. The current wording does not state whether a Central-local FK to those synchronized copies is intentionally omitted or merely not yet mapped.

**Required decision:** choose either:
- Add Central-local NO ACTION FKs from CashDepositLines to the synchronized Central CashierShifts and CashDrawerReconciliations copies, including a same-SourceBranchId tuple where needed; or
- Retain correlation-only IDs and specify the exact synchronization/validation transaction that proves both source rows exist, belong to SourceBranchId and cannot be deposited twice.

Never add a cross-database FK to Branch tables.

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

### F-50-05 — Cash deposit source uniqueness and amount reconciliation need physical enforcement

**Severity:** High — cash custody and duplicate-deposit integrity.

TD-23 §5.2 requires that the same cashier shift/reconciliation cannot be included twice in active or closed deposit records and that deposit allocations equal the expected amount. TD-32J §12 lists unique indexes for expense requests/executions, assets and alert delivery/acknowledgement, but no unique index for CashDepositLines.CashierShiftId, CashDrawerReconciliationId or SourceBranchOperationId. TD-32J §13.1 also does not specify a local alternate key or unique source-identity constraint for these Branch-origin correlation GUIDs.

The amount contract is not fully translated into named physical predicates: CashDeposits.DifferenceAmount is defined as ReceivedAmount minus ExpectedAmount, while CashDepositLines.IncludedAmount must be bounded by SourceCashAmount and aggregate line allocations must match the deposit header. The row-local and cross-row parts are not separated in TD-32J §12.1/TD-37.

**Required reconciliation:**
- Define the exact unique key(s) preventing one Branch shift/reconciliation from appearing in more than one active/closed deposit, and an idempotency key for repeated line ingestion.
- Preserve SourceBranchId consistency between the Central deposit header and the referenced Branch source facts using a Central projection tuple or an explicit transaction-only validation contract.
- Name row-local CHECKs for non-negative source/expected/received amounts, positive/bounded IncludedAmount and DifferenceAmount = ReceivedAmount - ExpectedAmount.
- Enforce aggregate line-total versus deposit-header totals transactionally with concurrency protection; do not misrepresent a SUM across rows as a row-local CHECK.
- Add all row-local predicates and unique index names to TD-36/TD-37 and TD-32J §12/§12.1.

PayrollTrackingRecords remains a separately approved deferred placeholder, not a schema finding: keep it out of EF entities/DbSets, repositories, DDL and migrations until FIN-03 is approved and separately designed.


## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for same-request expense approval, same-Branch maintenance asset, same-request work-log assignment, duplicate cash-deposit source rows and amount checks.
- Cash-deposit tests for duplicate shift/reconciliation inclusion, duplicate OperationId replay, same-Branch source identity, line/header total equality and concurrent deposit closure.
- Expense tests for request revisions, exact approval amount, one-time execution, duplicate command replay and branch/central copy consistency.
- Maintenance tests for unregistered assets, wrong-Branch assets, reassignment history, completion confirmation and Central closure.
- Alert tests for duplicate EventKey ingestion, append-only retry sequence, terminal failure and idempotent acknowledgement.
- Audit/security tests for immutable records, ActorType handling, service/system actors, synchronized Branch events and retention/controlled archival.
- ReportRunRecords tests for filter validation, row count, export expiry and secret redaction.
- Payroll placeholder remains excluded from first-release physical implementation.
- Whole-package Central/Branch sign-off and SQL Server runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Operations/Maintenance/Alerts/Audit/Reporting inventory: **25/25 accounted for**.
- Detailed physical table specifications: **24**; PayrollTrackingRecords remains one intentionally deferred placeholder.
- F-50-01 through F-50-05: **open; no schema shape changed by this audit**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover the five Offline/Sync infrastructure tables using TD-12, the sync ownership decisions in TD-10/TD-11 and the relevant physical consistency rules. This is the final inventory batch before the global reconciliation gate.
