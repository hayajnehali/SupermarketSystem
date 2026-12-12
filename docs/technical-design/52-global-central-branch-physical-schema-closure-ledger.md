# TD-52 — Global Central/Branch Physical Schema Reconciliation and Closure Ledger

**Date:** 2026-12-05  
**Baseline:** `master` after PR #250 merge (`dfb8aff1ee9492ba6e42c167f98165018592cea2`)  
**Purpose:** Consolidate the eleven bounded table audits, reconcile the inventory count and establish the closure sequence before EF Core implementation.  
**Status:** Inventory source crosswalk complete; physical approval is **not** complete.

## 1. Global inventory reconciliation

The eleven audit batches cover every TD-13 inventory entry. The POS batch discovered one already-approved physical table that TD-13 had omitted; the inventory and TD-14 relationship matrix were corrected in PR #245.

| Batch | Scope | Inventory entries |
|---|---|---:|
| TD-41 | Central Identity and Branch Access | 20 |
| TD-42 | Product Catalog | 15 |
| TD-43 | Procurement | 28 |
| TD-44 | Inventory and Stock | 36 |
| TD-45 | Pricing, Promotions and Coupons | 12 |
| TD-46 | POS, Sales, Returns and Cash Drawers | 24 |
| TD-47 | Payments and Refunds | 15 |
| TD-48 | Online Orders and Fulfillment | 36 |
| TD-49 | Customer CRM, Loyalty and Complaints | 11 |
| TD-50 | Operations, Maintenance, Alerts, Audit and Reporting | 25 |
| TD-51 | Durable Messaging and Offline/Sync | 5 |
| **Total** | **All TD-13 entries** | **227** |

**Reconciled counts:**
- **227/227 inventory entries** have a source disposition.
- **226** have detailed table specifications.
- **1** entry, `operations.PayrollTrackingRecords`, remains an explicitly deferred placeholder with no approved columns or physical table mapping.
- `payments.RefundAttempts` has a proposal specification but is explicitly excluded from first-release physical implementation.
- The 24 POS/Sales entries include `sales.SalesInvoiceDiscountLineAllocations`, now listed in TD-13 and TD-14.

Source crosswalk completion is not physical schema approval, deployed SQL verification or migration readiness.

## 2. Consolidated open findings

The eleven batch reports identify **50 findings** after the post-merge Payments review corrected the Payments finding register and reclassified two explicit release exclusions as guardrails rather than open design findings. Each remains open until its exact physical decision, evidence or approved exception is recorded. Findings are grouped below by the primary closure action; some have dependencies across more than one group.

### A. Local FK, composite-key and typed-source integrity — 31 findings

| Finding | Required closure |
|---|---|
| F-41-01 | **Design reconciled:** composite same-snapshot local NO ACTION FKs `(BranchAccessSnapshotId, EmployeeId)` → BranchAccessSnapshotEmployees and `(BranchAccessSnapshotId, DeviceId)` → BranchAccessSnapshotDevices on BranchEmployeeSessions; membership unique keys already exist, no column added. SQL Server 2025 evidence pending. |
| F-41-03 | **Design reconciled:** TD-14 §2 lists all three BranchEmployeeSessions dependencies (snapshot FK plus the two composite same-snapshot employee/device FKs). SQL Server 2025 evidence pending. |
| F-42-01 | **Design reconciled:** every Central Product Catalog actor field enumerated with Central-local NO ACTION FKs to auth.Users in TD-32B §14 and TD-14 §3; Branch read-only projections keep the Central actor GUID as correlation with no local FK. SQL Server 2025 evidence pending. |
| F-43-01 | **Design resolved in PR:** original Branch receipt GUID; local NO ACTION FK in Branch and separate local NO ACTION FK in Central synchronized copy. SQL Server 2025 positive/negative FK and delete-behavior evidence remains pending. |
| F-44-01 | **Design reconciled and SQL Server 2025 DDL-contract verified:** Branch Product/ProductUnit projection FKs cover batches, balances, movement lines, reservations (base and commercial RequestedProductUnitId), reservation allocations, transfer receipt lines, stock-increase requests and stocktake locks. Evidence: `InventoryProductProjectionFkTests`, PRs #302 and #304; positive/mismatch rejection, NO ACTION, enabled/trusted metadata. Isolated DDL only; no production deployment claimed. |
| F-44-02 | **Design reconciled and SQL Server 2025 DDL-contract verified in PR #303:** alternate key `(InventoryBatchId, ProductId, ProductUnitId)` and all five dependent tuple FKs for balances, movement lines, reservation allocations (reservation + batch) and transfer receipt lines. Tests cover valid tuples, mismatches, exact ordered columns, NO ACTION and enabled/trusted metadata. Isolated DDL only. |
| F-45-01 | **Design reconciled in PR:** Branch-local NO ACTION FK matrix for pricing/promotion/catalogue/coupon/redemption/quota projections; no cross-database FK. SQL Server 2025 evidence pending. |
| F-45-02 | **Design reconciled in PR:** zero active snapshots only before first publication; price-dependent operations blocked until bootstrap; exactly one active snapshot thereafter through serialized atomic replacement. SQL Server 2025 evidence pending. |
| F-45-03 | **Design reconciled in PR:** POSInvoice and OnlineOrder closed source map; Central CustomerId FKs and Branch correlation rules; TransactionType included in unique redemption indexes. SQL Server 2025 evidence pending. |
| F-45-04 | **Design reconciled in PR:** 22 deterministic row-local Pricing/Promotion CHECK names and exact predicates indexed in TD-36/TD-37; SQL Server 2025 evidence pending. |
| F-45-05 | **Design reconciled in PR:** all populated Central pricing actors reference auth.Users with NO ACTION; pricing actors are Employee-only (no System/Service); Branch preserves Central actor GUID provenance without local FK. SQL Server 2025 evidence pending. |
| F-46-01 | **Design reconciled and SQL Server 2025-verified in PR #276:** optional Branch NO ACTION FKs to InventoryMovements, InventoryQuarantines and Branch-origin InventoryDisposalRequests; Central copy uses `(SourceBranchId, InventoryDisposalRequestId)` → `(SourceBranchId, SourceRecordId)` on its synchronized request projection. Tests cover valid/NULL refs, missing-parent rejection, NO ACTION deletes and wrong-Branch rejection. Movement/quarantine Central tuples remain deferred to F-46-02. Contract DDL tests only; no production migration claimed. |
| F-46-02 | **Design reconciled; partial SQL Server 2025 evidence in PR #277:** Branch-local disposition FKs to movements, quarantines and disposal requests are tested; in Central, only `SalesReturnDispositions` → `InventoryDisposalRequests` is tested for same-Branch enforcement, optional NULL, wrong-Branch/missing-parent rejection and NO ACTION delete protection. Central movement/quarantine projection FKs, remaining TD-32G §19 POS projection relationships, invoice-scoped alternate-key coverage and replay/idempotency evidence remain pending. Contract DDL only. |
| F-46-05 | **Physical design reconciled, owner-approved and SQL Server 2025-verified:** Branch and Central composite keys are defined in TD-20/TD-32G/TD-32L/TD-14. PR #273 passed the dedicated SQL Server 2025 (17.x) tests for normal batch/product/unit mismatch, composite-component batch mismatch, wrong original invoice line, no-invoice exception allocation and Central SourceBranchId/product/unit tuple enforcement. Contract DDL only; production migrations remain blocked pending whole-schema approval. |
| F-46-06 | **Design reconciled in PR #272; SQL Server 2025-verified in PR #273:** required Branch-local NO ACTION FK `SalePaymentAllocations.PaymentTransactionId` → Branch `PaymentTransactions.PaymentTransactionId`. The column is already NOT NULL; cash and electronic POS tenders both create a local Branch transaction row. Missing parent is rejected, NULL is rejected, and referenced parent cannot be deleted. Central synchronized POS source identity and the composite SalePaymentAllocations FK are now specified in TD-32H §17.1–§17.2 and TD-32G §19; SQL Server 2025 Central projection evidence remains pending. |
| F-47-01 | **Design reconciled and SQL Server 2025-verified:** exact Central/Branch PaymentMethods NO ACTION FKs for PaymentTransactions, SalePaymentAllocations, Refunds and refund-method exception requests/decisions; existing stable PaymentMethodId only. Evidence in `PaymentMethodFkMatrixTests`: real-method acceptance, unknown-method rejection (547), wrong-Branch composite-allocation rejection, NO ACTION delete blocking, exactly-one-decision-per-request (2627), and catalog proof that Branch `PaymentMethods` has no FK, no local `PaymentProviderAccounts` table and no `RefundMethodExceptionDecisions` table. Contract DDL tests only; no production migration claimed. |
| F-47-02 | **First-release design reconciled and SQL Server 2025-verified:** Branch-scoped Central PaymentTransactions and RefundTenderAllocations alternate keys/composite FKs are specified in TD-32H §17 and TD-32G §19. POSReturn, PaidInvoiceCancellation and OnlineOrderCancellation=4 use typed transactional validation; OnlineOrderCancellation is tied to the existing OrderCancellationRequests/Decisions workflow. OnlineOrderReturn=2 is reserved/rejected until an approved OrderReturns source model exists. Evidence: PR #286 `Refund_Tender_Allocation_Must_Reference_Exact_Branch_Scoped_Refund_And_Tender`, `BranchAndCentralRefundRelationshipFkTests` (Branch `SourceTransactionId` → `sales.SalesInvoices` FK, `RefundLines.RefundId` FK, Branch tender-allocation FKs and `(RefundId, OriginalPaymentTransactionId)` uniqueness, Central `AK_Refunds_SourceBranch_SourceRecord` and `RefundLines(SourceBranchId, RefundId)` composite FK with wrong-Branch rejection) and the Central `SalePaymentAllocations(SourceBranchId, PaymentTransactionId)` composite FK in `PaymentMethodFkMatrixTests`. Typed polymorphic source checks remain Application-transaction validation by approved design and are not physical-schema gaps. Contract DDL tests only. |
| F-47-03 | **Design reconciled and SQL Server 2025-verified:** nullable Central-local NO ACTION FK from PaymentReconciliationLines.PaymentTransactionId to online PaymentTransactions; unmatched settlement rows remain NULL. Evidence in PR #286 `Reconciliation_Line_May_Be_Unmatched_Or_Reference_Only_A_Central_Payment`: NULL unmatched acceptance, real-parent acceptance, unknown-parent rejection (547) and NO ACTION delete blocking. Contract DDL tests only. |
| F-47-05 | **Design reconciled and SQL Server 2025-verified:** Central auth.Users FKs for Central user actors; Central org.Employees FKs for synchronized Branch employee provenance; Branch actor fields validated against active BranchEmployeeSessions and BranchAccessSnapshotEmployees. Refunds.RequestedByEmployeeId/RequestedByUserId are source-channel specific with a named representation CHECK. Tests prove all seven Central actor FKs (4× auth.Users, 3× org.Employees) exist with the approved nullability, `ON DELETE NO ACTION`, enabled and trusted in `sys.foreign_keys`, with no polymorphic or cross-database FK; positive inserts and missing-parent rejection (error 547) run against real SQL Server 2025. System/Service actor representation follows TD-32A §14.4 (`RevokedByActorKind`/`RevokedByActorReference`) as a contract-parity test only — no Payments actor column and no approved decision changed. Contract DDL tests only; no production migration claimed. |
| F-47-06 | **Design reconciled and SQL Server 2025-verified:** deterministic named row-local CHECKs for PaymentTransactions/Attempts amounts, Refunds/RefundExecutions amounts and command representation, provider configuration effective period, reconciliation line amount bounds/difference arithmetic, refund-method decision and refund actor representation. PaymentProviderAccounts.Environment already uses its named code allowlist. Behavior tests cover positive/negative values, NULL and boundary cases, Central/Branch code allowlists (Branch POS rejects Central-only codes) against real SQL Server 2025; catalog tests assert the exact 25 Central and 12 Branch constraint names are present, enabled and trusted in `sys.check_constraints`. Registry parity tests prove TD-36 ↔ TD-37 ↔ expected 37-name set equality and exact predicate preservation **in both registries** (a predicate present in only one registry fails). Registry gap closed: `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` (TD-21 L294, TD-32H §17.3) is now indexed in both TD-36 and TD-37 with its approved predicate `AllocatedRefundAmount > 0`; no business rule or approved decision changed. Contract DDL tests only; no production migration claimed. |
| F-47-07 | **Design reconciled:** SupportedCurrencies JSON ARRAY v1/4 KiB; PublicConfiguration JSON OBJECT v1/16 KiB; provider events JSON/XML/TEXT with adapter/provider versions, sanitized 64 KiB payload and 256 KiB ingress cap; reconciliation metadata JSON OBJECT v1/16 KiB. SQL Server ISJSON and size CHECKs are indexed in TD-36/TD-37; adapter/security/retention runtime evidence pending. |
| F-48-01 | **Design reconciled:** optional Branch-local NO ACTION FKs from DeliveryReturnInspections.InventoryMovementId/InventoryQuarantineId to the exact Branch inventory PKs; recorded in TD-18 §5.1/§9.1, TD-32E §12, TD-22 §11.2 and TD-32I §8.4; no Central copy exists. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): both optional Branch inventory FKs accept NULL and valid parents and reject missing parents (error 547), `ON DELETE NO ACTION`, enabled and trusted in `sys.foreign_keys`. |
| F-48-02 | **Design reconciled:** composite-key package on existing columns — alternate keys `Orders (OrderId, BranchId)` and `Orders (OrderId, CustomerId)`, `DeliveryAreas (DeliveryAreaId, DeliveryCityId)` with composite FKs from FulfillmentTasks, OrderDeliveryDetails (city/area), OrderNotifications and DeliveryDisputes (order/customer); OrderCancellationDecisionLines same-order ownership and DeliveryAssignments same-Branch ownership stay documented atomic Application contracts with negative/concurrency tests; recorded in TD-22 §3.2/§4.3/§5.1/§5.2/§6.1/§10.2/§11.3, TD-32I §4/§8.1–§8.3/§8.5 and TD-14 §8; no new column, no cross-database FK. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12) for the two Orders alternate keys and the four composite FKs (task order/branch, notification order/customer, dispute order/customer, city/area) with wrong-parent rejection (547) and NO ACTION delete blocking; the OrderCancellationDecisionLines and DeliveryAssignments tuples remain non-expressible in contract DDL and stay Application runtime gates. |
| F-49-01 | **Design reconciled:** Central-local NO ACTION FK LoyaltyPointTransactions.LoyaltyAccountId → LoyaltyAccounts plus the closed SourceType map (POSInvoice=1/OnlineOrder=2/SalesReturn=3/Expiry=4/CentralAdjustment=5) recorded in TD-22 §7.3, TD-14 §9 and TD-32I §8.3; SourceTransactionId stays a typed correlation, no polymorphic FK, no new column. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): missing LoyaltyAccountId parent rejected (547), closed SourceType map accepts 1..5 and rejects 0 and 6 (547), FK NO ACTION enabled and trusted. |
| F-49-02 | **Design reconciled (owner-approved schema shape):** `LoyaltyPointLotAllocations.LoyaltyAccountId` new NOT NULL column; alternate keys `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` and `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` with two composite same-account FKs from the allocation; EarnTransactionId-must-be-Earn and AllocationType compatibility remain atomic cross-row Application contracts; recorded in TD-22 §7.4, TD-32I §4/§8.3 and TD-14 §9. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): NOT NULL `LoyaltyAccountId` rejects NULL (515), both composite same-account FKs reject a foreign account (547), the preserved three-column allocation unique rejects duplicates (2601/2627), all enabled and trusted. |
| F-49-03 | **Design reconciled:** Orders alternate key (OrderId, CustomerId) + CustomerComplaints composite FK; ComplaintAssignments alternate key (ComplaintAssignmentId, CustomerComplaintId) + ComplaintActions composite FK; one active assignment per complaint enforced by filtered unique index UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): complaint order/customer composite FK rejects a foreign customer or missing order (547), action-to-assignment composite FK rejects a mismatched pair (547), and the filtered unique index allows one active assignment per complaint, rejects a second active one (2601) and allows further assignments after unassignment. |
| F-49-04 | **Design reconciled:** Central CRM/Loyalty actor fields mapped per field to Central-local NO ACTION FKs (auth.Users for typed UserIds, org.Employees for ComplaintAssignments.AssignedEmployeeId) in TD-32I §8.3; Branch rows keep correlations, no Branch FK to Central identity tables. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): all six actor FKs (5× auth.Users, 1× org.Employees) accept valid parents and reject missing parents (547), `DecidedByUserId` alone is nullable, the other five columns are NOT NULL, all `ON DELETE NO ACTION` enabled and trusted. |
| F-50-01 | **Design reconciled:** ExpenseApprovals alternate key (ExpenseApprovalId, ExpenseRequestId) + composite FK (ApprovedExpenseApprovalId, ExpenseRequestId) on the Central synchronized ExpenseExecutions projection, both NO ACTION; Branch keeps the approval GUID as correlation; no new column. SQL Server 2025 evidence pending. |
| F-50-02 | **Design reconciled:** Branch-local conditional MaintainableAssetId FK plus composite (BranchId, MaintainableAssetId) → MaintainableAssets for same-Branch ownership; MaintenanceAssignments alternate key (MaintenanceAssignmentId, MaintenanceRequestId) + MaintenanceWorkLogs composite FK; optional unregistered-equipment reference preserved; no new column. SQL Server 2025 evidence pending. |
| F-50-03 | **Design reconciled (owner-approved schema shape):** Central-local `NO ACTION` FKs — `CashDepositLines` gains `SourceBranchId`, composite `(CashDepositId, SourceBranchId)` → `CashDeposits (CashDepositId, SourceBranchId)` new alternate key, `(SourceBranchId, CashierShiftId)` → synchronized `sales.CashierShifts (SourceBranchId, SourceRecordId)` and `(SourceBranchId, CashDrawerReconciliationId)` → synchronized `sales.CashDrawerReconciliations (SourceBranchId, SourceRecordId)`; unique `UX_CashDepositLines_CashierShiftId`/`UX_CashDepositLines_CashDrawerReconciliationId` and idempotency `UX_CashDepositLines_SourceBranchId_SourceBranchOperationId`; recorded in TD-23 §5.1/§5.2, TD-32J §12/§13.1/§13.5 and TD-14 §10; never a cross-database FK. Re-attributed from a mislabeled F-50-05 row on 2026-12-08; the "row/aggregate amount rules" element has no basis in TD-41–TD-51 and was dropped as undefined. SQL Server 2025 evidence pending. |
| F-50-04 | **Design reconciled:** per-field Central actor matrix (18 rows) recorded in TD-32J §13.7 and TD-14 §10 — typed Central UserIds → auth.Users and AlertRecipients.EmployeeId → org.Employees with NO ACTION; SecurityEvents.ActorUserId, mixed-actor fields and Branch-origin actors stay typed correlations; AuditEntries.ActorId stays polymorphic; AssignedEmployeeId/TechnicianEmployeeId documented as absent from TD-23. SQL Server 2025 evidence pending. |

Table A holds 31 rows after the 2026-12-08 correction: the row that mislabeled `F-50-05` with CashDepositLines uniqueness content was merged into F-50-03 (its true scope), and source finding F-50-05 (the PayrollTrackingRecords release guardrail) is recorded under the release-exclusion note after table D. Four IDs (F-45-02, F-45-04, F-47-06, F-47-07) are cross-listed in more than one table and are counted once in the 50-finding total.

**Recommended default:** when both parent and child are persisted in the same database, use explicit local NO ACTION FKs and composite alternate keys to enforce same-owner/same-parent invariants. Across Central/Branch databases, never create cross-database FKs; use typed correlation IDs, authenticated source scope and atomic validation. Do not infer actor FKs from a column name—decide each typed UserId/EmployeeId target. For F-49-02, adding LoyaltyAccountId to LoyaltyPointLotAllocations with composite FKs to both the lot and transaction is the owner-approved shape (2026-12-09) and is now recorded in TD-22 §7.4 and TD-32I §4/§8.3.

### B. JSON, structured payload and schema-version contracts — 6 findings

| Finding | Required closure |
|---|---|
| F-42-03 | **Design reconciled:** ProposedAdditionalInfo is a version-1 JSON proposal envelope (`product-request-proposal/v1`, 16 KiB) with named ISJSON/size CHECKs in TD-32B §15, recorded in TD-16 and indexed in TD-36 §13/TD-37. SQL Server 2025 evidence pending. |
| F-43-02 | **Design reconciled:** TermsPayload, AcceptedReasons and SnapshotPayload have versioned JSON envelopes, strict application validation, byte limits and named ISJSON/size CHECKs. ProductRequestLines.ProposedAdditionalInfo remains F-42-03. SQL Server 2025 evidence pending. |
| F-48-05 | **Design reconciled:** ConditionPayload is a version-1 JSON condition envelope (`free-delivery-rule/v1`, 8 KiB); the existing IsJson CHECK is completed by a named size CHECK in TD-32I §16.1, indexed in TD-36 §13/TD-37. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): the 8192-byte boundary is accepted exactly, oversize payloads and non-JSON text are rejected (547), both CHECKs enabled and trusted. |
| F-49-05 | **Design reconciled:** ten deterministic CRM/Loyalty row-local CHECK names plus versioned loyalty rule-payload contracts (16 KiB, named ISJSON/size) recorded in TD-32I §16, TD-22 and TD-36 §13/TD-37. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): LoyaltyProgramRules payload/period/duration checks, LoyaltyPointLots bounds, allocation positivity, phone-verification attempt/expiry, duplicate-resolution difference and unassignment ordering all accept approved values and reject violations (547); the 16384-byte payload boundary is enforced exactly; all enabled and trusted. |
| F-51-01 | **Design reconciled:** all six messaging payload fields designated JSON in TD-12 §9 with 12 named ISJSON/size CHECKs; result/outcome schema versions bound to OperationType/OutcomeCode (no new column). Full TD-12 CHECK registry indexing is recorded in TD-36 §16/TD-37 under F-51-02. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |
| F-47-07 | Define provider/settlement payload format, schema version, size, validation and redaction contracts. |

**Recommended default:** use versioned JSON only for genuinely structured payloads, a strict allowlisted Application schema, a bounded size, canonical serialization and named ISJSON CHECKs where supported. Never store executable expressions, arbitrary SQL or credentials in rule/payload fields.

### C. Stable CHECK naming and code-registry parity — 8 findings

| Finding | Required closure |
|---|---|
| F-42-02 | **Design reconciled:** 17 Product Catalog row-local and localized-pair CHECK names with exact predicates and owning copies assigned in TD-32B §16 and indexed in TD-36 §14/TD-37; SQL Server 2025 evidence pending. |
| F-43-03 | **Design reconciled:** deterministic names/predicates assigned for supplier payment amounts and PO revision pointer/revision/payload JSON; SQL Server 2025 evidence pending. |
| F-44-03 | **Design reconciled and all 29 SQL Server 2025 row-local CHECK contracts verified:** shared 9 predicates in Branch and Central plus the remaining Branch/Central inventory predicates and two Central stocktake snapshot predicates. Evidence: `InventoryRowLocalCheckContractTests` (PR #301) and `InventoryRemainingRowLocalCheckTests` (PR #304); positive/negative boundaries and enabled/trusted metadata. Isolated DDL only. |
| F-45-04 | Name Pricing/Promotion row-local CHECKs. |
| F-46-03 | **Design reconciled:** 12 deterministic POS/Sales/Returns row-local CHECK names and exact predicates are indexed in TD-36/TD-37; SQL Server 2025 positive/negative evidence and Architecture.Tests parity remain pending. |
| F-47-06 | **SQL Server 2025-verified:** 37 Payments/Refunds CHECK names and exact predicates indexed in TD-36/TD-37 are parity-tested both ways (set equality plus per-check predicate preservation **required in each registry**, not either-or), and contract-DDL names are a subset of both registries; catalog tests assert enabled+trusted. Registry gap closed: `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` (approved predicate `AllocatedRefundAmount > 0`, TD-21 L294 / TD-32H §17.3) is now indexed in both TD-36 and TD-37. |
| F-48-04 | **Design reconciled:** 10 Online/Fulfillment row-local CHECK names with exact predicates and owning databases assigned in TD-32I §17 and indexed in TD-36 §15/TD-37; DeliveryReturnInspections has no inspected-quantity column (cross-reference TD-32G). SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): all seven Central and three Branch row-local CHECKs accept approved values and reject violations (547), enabled and trusted in `sys.check_constraints`. |
| F-51-02 | **Design reconciled:** 13 TD-12 row-local CHECK names with exact predicates/owning databases in TD-12 §10.1, plus the 12 payload CHECKs, indexed in TD-36 §16/TD-37; SourceSystem mapping `1 = Central`, `2 = Branch` in TD-12 §4; the five technical messaging families are explicitly exempted per TD-34 §23 with no renumbering. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |

F-49-05 also includes CRM/Loyalty row-local checks and is counted under payload contracts above to avoid double-counting.

**Recommended default:** apply TD-26 deterministic `CK_{Table}_{Rule}` names, update TD-36/TD-37 manifests and enforce bidirectional registry-to-SQL predicate parity in Architecture.Tests. Do not rename or renumber existing persisted codes without an explicit compatibility decision.

### D. Lifecycle, concurrency and retention — 8 findings

| Finding | Required closure |
|---|---|
| F-41-02 | **Design reconciled:** owner-approved lifecycle — zero active snapshots only during initial Branch provisioning before first successful activation, exactly one active snapshot thereafter; filtered `IsActive = 1` index stays as the at-most-one guarantee; the atomic activation transaction (stage + validate + switch, TD-32D §10.2 step 5) establishes the post-activation state, with negative tests for both failure modes; recorded in TD-41, TD-32D §2.1/§10.2; no column added. SQL Server 2025 evidence pending. |
| F-45-02 | Define BranchPricingSnapshots initial provisioning and exactly-one-active lifecycle. |
| F-46-04 | **Domain path implemented; acceptance tests added:** returns consume the original line-level discount plus immutable saved basket allocations; tests cover partial returns, multiple basket discounts, zero-share rows and largest-remainder ties. Branch CI and SQL Server 2025 persistence/concurrency evidence pending. |
| F-47-04 | **Owner-approved (commit `203e5bb`, 2026-12-05) and physically mapped:** one Refund aggregate with a required `payments.RefundTenderAllocations` child per original successful tender, including per-tender caps. Logical model in TD-13/TD-14/TD-21 §5.2A; physical keys and FKs in TD-32H §17.3 and TD-32G §19. SQL Server 2025 key evidence recorded under F-47-02. Per-tender cap and allocation-sum arithmetic remain Application transaction rules, not schema gaps. |
| F-48-03 | **Design reconciled:** atomic task-creation transaction contract — one Central transaction creates exactly the two required task rows (one Picking plus one terminal Delivery/Pickup matching `FulfillmentType`, both on the order's assigned Branch) when the paid order is accepted; required-task existence and type matching are not row-local-checkable and stay Application/transaction invariants with negative tests; `UNIQUE (OrderId, TaskType)` and one-active-assignment semantics preserved; recorded in TD-48, TD-22 §5.2, TD-32I §2.4 and TD-14 §8; no column, table or index added. SQL Server 2025 evidence pending. |
| F-51-03 | **Design reconciled:** ten deterministic row-local lease/status/outcome pairing CHECKs with exact predicates added to TD-12 §10.1 (3 named CHECKs on OutboxMessages, 4 on InboxMessages, 3 on BranchCommands) and indexed in TD-36 §17/TD-37; transitions, lease ownership and worker concurrency stay atomic transaction logic with integration tests; recorded in TD-51 and TD-12 §10.1; no column added. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |
| F-51-04 | **Design reconciled:** owner-approved retention windows and lifecycle rules recorded in TD-12 §11 — Outbox terminal 90d; Inbox terminal diagnostics clearable 90d with identity/outcome retained 365d; ProcessedOperations 365d after `CompletedAtUtc` and never before the (configurable, <365d) maximum replay/recovery horizon; BranchCommands terminal 180d; SyncCheckpoints permanent; quarantine evidence until remediation + 180d; purge ordering, legal/security holds and operator-controlled correction/replay (unchanged MessageId/OperationId, no repeated completed effect, explicit same-key/different-hash adjudication) specified; TD-10 §10 updated. No column added. SQL Server 2025 evidence pending. |
| F-51-05 | **Owner-approved (2026-12-09):** the complete TD-10 logical model is approved; TD-10 status line and the technical-design register now read owner-approved, no clause remains listed as unapproved, and the approved semantics are unchanged (business rejection = `OutcomeCode` on `Acknowledged`, code 3 reserved, Direction 1=C2B/2=B2C). Governance status change only; no column, table, predicate or numeric reassignment. |

PayrollTrackingRecords (source finding **F-50-05** in TD-50) and RefundAttempts are confirmed release exclusions, not open schema findings and not requests to add those tables. The TD-50 batch line discrepancy noted on 2026-12-08 is now resolved: that line records F-50-01/F-50-02/F-50-04 and F-50-03 as design reconciled 2026-12-09 and F-50-05 as a release-scope guardrail, matching this register; no finding was closed by the alignment.

### E. Finding status matrix (all 50 findings, recorded 2026-12-08; updated 2026-12-09)

This matrix documents the recorded state of every finding from TD-41 through TD-51. It does not close any finding: closure still requires recorded evidence or an explicit owner exception plus whole-package sign-off. "Design disposition" means the source batch report contains a `**Disposition`/`**Owner disposition`/`**Implementation disposition` paragraph. "SQL evidence" means the source report records SQL Server 2025 test evidence, usually naming a merged PR.

| Finding | Design disposition | SQL Server 2025 evidence | Recorded state |
|---|---|---|---|
| F-41-01 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-41-02 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-41-03 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-42-01 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-42-02 | Yes (design reconciled 2026-12-08) | Pending | Design recorded; evidence gate open |
| F-42-03 | Yes (design reconciled 2026-12-08) | Pending | Design recorded; evidence gate open |
| F-43-01 | Yes (design resolved 2026-12-05) | Pending | Design recorded; evidence gate open |
| F-43-02 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-43-03 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-44-01 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-44-02 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-44-03 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-45-01 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-45-02 | Yes (lifecycle resolved) | Pending | Design recorded; evidence gate open |
| F-45-03 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-45-04 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-45-05 | Yes (actor policy reconciled) | Pending | Design recorded; evidence gate open |
| F-46-01 | Yes (design reconciled) | Recorded — PR #276 | Contract-DDL evidence recorded |
| F-46-02 | Yes (design reconciled) | Partial — PR #277 | Central movement/quarantine tuples pending |
| F-46-03 | Yes (design reconciled) | Pending | Design recorded; evidence gate open |
| F-46-04 | Yes (implementation disposition; tests PR #269) | Pending (persistence/concurrency) | Domain path recorded; evidence gate open |
| F-46-05 | Yes (owner-approved; disposition line aligned this pass) | Recorded — PR #273 | Contract-DDL evidence recorded |
| F-46-06 | Yes (disposition recorded this pass from §5/§6 evidence) | Recorded — PRs #272/#273 | Branch scope recorded; Central projection evidence pending |
| F-47-01 | Yes (design reconciled) | Recorded — 2026-12-08 `PaymentMethodFkMatrixTests` | Contract-DDL evidence recorded |
| F-47-02 | Yes (first-release design reconciled) | Recorded — PR #286 | OnlineOrderReturn reserved; typed source validation = Application gate |
| F-47-03 | Yes (design reconciled) | Recorded — PR #286 | Contract-DDL evidence recorded |
| F-47-04 | Yes (owner-approved `203e5bb`) | By reference — F-47-02 | Per-tender cap arithmetic = Application runtime gate |
| F-47-05 | Yes (design reconciled; disposition line aligned this pass) | Recorded — PR #287 | Contract-DDL evidence recorded |
| F-47-06 | Yes (design reconciled; disposition line aligned this pass) | Recorded — §6 batch disposition (2026-12-08) | Contract-DDL evidence recorded |
| F-47-07 | Yes (design reconciled; disposition line aligned this pass) | Recorded — PR #285 | Adapter/security/retention = runtime gate |
| F-48-01 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-48-02 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded for the four composite FKs and the Orders/DeliveryAreas keys; the OrderCancellationDecisionLines and DeliveryAssignments tuples remain Application runtime gates |
| F-48-03 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-48-04 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-48-05 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-01 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-02 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded; EarnTransactionId-must-be-Earn stays an Application runtime gate |
| F-49-03 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-04 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-05 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-50-01 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-50-02 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-50-03 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open; CashDepositLines uniqueness content re-attributed here 2026-12-08 |
| F-50-04 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-50-05 | Release guardrail (PayrollTrackingRecords) | n/a | Guardrail/release exclusion per this register; the TD-50 batch line now records F-50-05 as a release-scope guardrail (aligned 2026-12-09); no closure |
| F-51-01 | Yes (design reconciled 2026-12-08) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-02 | Yes (design reconciled 2026-12-08) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-03 | Yes (design reconciled 2026-12-09) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-04 | Yes (design reconciled 2026-12-09) | Pending | Design recorded; evidence gate open |
| F-51-05 | Yes (owner-approved 2026-12-09) | n/a (governance status) | TD-10 approved; no evidence gate |

**Counts (2026-12-12, updated after the Phase 6b Online/Fulfillment + CRM/Loyalty contract evidence):** 0 findings have no recorded disposition — all 49 non-guardrail findings now carry a recorded design disposition. Of those, 22 record SQL Server 2025 contract evidence (F-46-01, F-46-02 partial, F-46-05, F-46-06, F-47-01, F-47-02, F-47-03, F-47-05, F-47-06, F-47-07, F-48-01, F-48-02 partial, F-48-04, F-48-05, F-49-01, F-49-02, F-49-03, F-49-04, F-49-05, F-51-01, F-51-02, F-51-03) and 27 remain design-only (F-41-01, F-41-02, F-41-03, F-42-01, F-42-02, F-42-03, F-43-01..03, F-44-01..03, F-45-01..05, F-46-03, F-46-04, F-47-04, F-48-03, F-50-01, F-50-02, F-50-03, F-50-04, F-51-04, F-51-05 — F-51-05 is a governance approval requiring no SQL evidence). F-50-05 is a release guardrail. 0 + 49 + 1 = 50. The 2026-12-09 FK/tuple workstream (owner-approved design decisions) moved F-41-01, F-41-03, F-42-01, F-48-01, F-49-01, F-49-03, F-49-04, F-50-01, F-50-02 and F-50-04 from open to design-disposition recorded. The 2026-12-09 lifecycle/retention workstream (phase 5d, owner-approved design decisions) moved the remaining 8 findings — F-41-02, F-48-02, F-48-03, F-49-02, F-50-03, F-51-03, F-51-04 and F-51-05 — from open to design-disposition recorded, including two owner-approved schema-shape changes (`LoyaltyPointLotAllocations.LoyaltyAccountId` and `CashDepositLines.SourceBranchId`) and the ten new TD-12 pairing CHECKs. No finding was closed, no business rule changed, and no migration or EF Core work was started; SQL Server 2025 evidence for the remaining findings and whole-package sign-off remain open gates. The 2026-12-12 Phase 6a messaging CHECK evidence pass (PR #294) moved F-51-01, F-51-02 and F-51-03 from evidence-pending to SQL Server 2025 contract evidence recorded. The 2026-12-12 Phase 6b fulfillment/CRM contract evidence pass (PR #295) moved F-48-01, F-48-02 (four composite FKs and Orders/DeliveryAreas keys; the OrderCancellationDecisionLines and DeliveryAssignments tuples remain Application runtime gates), F-48-04, F-48-05, F-49-01, F-49-02 (composite keys and NOT NULL LoyaltyAccountId; EarnTransactionId-must-be-Earn remains an Application runtime gate), F-49-03, F-49-04 and F-49-05 from evidence-pending to SQL Server 2025 contract evidence recorded; F-48-03 stays design-only as a non-DDL transaction contract.

**Corrections recorded in this pass (owner-approved, 2026-12-08):** (a) the F-50-05/CashDepositLines mislabel in this ledger and in TD-53 was corrected by re-attribution to F-50-03, and the "row/aggregate amount rules" element was dropped as undefined in TD-41–TD-51; (b) stale `**Status:**` lines in TD-43, TD-44, TD-45, TD-46 and TD-47 were updated to match the dispositions already recorded in those files; (c) stale per-finding "SQL evidence pending" lines in TD-46 (F-46-05) and TD-47 (F-47-05/06/07) were aligned with the batch-section evidence already recorded in the same files; (d) a finding-level disposition was added for F-46-06 from its existing §5/§6 evidence; (e) TD-53 rows F-43-01 and F-46-01 were marked superseded by the later recorded dispositions. No finding was closed, no schema shape changed and no business rule changed by this pass.

## 3. Cross-cutting closure workstreams

The 50 findings should be closed through a small number of reviewable workstreams, with one PR open at a time:

1. **FK and tuple decision package:** finalize the Central/Branch local FK matrix, composite alternate keys, typed source mappings, Branch correlation rules and actor identity disposition. TD-53 proposes a disposition for 27 of the 31 workstream-A findings (the four cross-listed IDs F-45-02/F-45-04/F-47-06/F-47-07 are covered where they are listed, and source F-50-05 is a release guardrail outside this workstream). Owner approval for the schema-shape proposals has been obtained (F-46-05 on 2026-12-05; F-49-02, F-48-02 and F-50-03 on 2026-12-09) and all four are recorded in the physical specs; design workstream complete, SQL Server 2025 evidence still pending.
2. **Payload contract package:** finalize serialization, schema versions, size limits, ISJSON and compatibility rules for Product, Procurement, Online, Loyalty and Sync payloads.
3. **CHECK/registry package:** assign deterministic names, reconcile TD-34 where applicable, update TD-36/TD-37 and extend Architecture.Tests to compare exact predicates and code values.
4. **Lifecycle/retention package:** close bootstrap, return valuation, task cardinality, lease/recovery, retention/purge/quarantine and release-exclusion decisions. Complete at design level on 2026-12-09 (phase 5d): F-41-02 snapshot lifecycle, F-48-03 task cardinality, F-51-03 pairing CHECKs, F-51-04 retention windows (TD-12 §11) and F-51-05 TD-10 approval are owner-approved and recorded; F-46-04 return valuation carries its implementation disposition. SQL Server 2025 evidence for the new CHECKs is recorded in PR #294 (2026-12-12); retention/purge behavior remains pending.
5. **SQL Server evidence package:** run positive/negative tests on an isolated SQL Server 2025 instance for FKs, composite tuples, unique/filtered indexes, CHECKs, concurrency, replay, rollback and delete behavior. Existing EnsureCreated-based tests are not a substitute for the approved migration/DDL verification gate. Progress: Phase 6a (durable messaging CHECK/unique-index evidence) recorded in PR #294 (2026-12-12); phases 6b–6d remain.
6. **Final owner sign-off:** approve Central and Branch physical schema packages independently, record exceptions, and confirm no unreviewed inventory delta remains.

## 4. EF Core readiness gate

**EF Core implementation is not yet authorized by the physical design gate.** Source crosswalk is complete, and the 2026-12-12 status recount (§2.E) shows 0 findings with no recorded disposition, 36 with design-level dispositions lacking SQL Server 2025 evidence, 13 with recorded SQL Server 2025 contract evidence (contract DDL only) and 1 release guardrail; whole-package owner sign-off is still missing.

Start EF Core only after:
- All schema-shape findings have an approved decision and the physical source documents are updated.
- All local FK/composite tuple, payload, CHECK and code-registry decisions are reconciled.
- TD-36/TD-37 and Architecture.Tests pass against the approved inventory and physical predicates.
- SQL Server 2025 integration evidence is green.
- Central and Branch physical schema packages receive explicit final approval.

Then proceed in a separate implementation sequence: shared primitives/conventions, Central DbContext and mappings, Branch DbContext and mappings, model parity tests, migration generation/review, then isolated migration execution. Do not generate migrations from a partially approved model.

## 5. Current disposition

- Inventory source crosswalk: **227/227 complete**.
- Detailed table specifications: **226/226 accounted for**; PayrollTrackingRecords remains a nonphysical placeholder.
- Consolidated findings: **50 total — none formally closed**; per-finding recorded states are in §2.E (0 open with no disposition, 36 design-disposition recorded with evidence pending, 13 with SQL Server 2025 contract evidence, 1 release guardrail).
- SQL Server 2025 physical execution evidence: **not yet complete**.
- Final Central/Branch physical sign-off: **not yet granted**.
- EF Core/DbContext/migrations: **blocked pending closure gate**.

### Payments/Refunds scope closure note (2026-12-08)

Within the Payments/Refunds scope (TD-47) there is **no remaining open design gap**: F-47-01 through F-47-07 each carry a recorded physical decision and, where a physical constraint exists, SQL Server 2025 contract evidence. The global figure was recounted across all eleven batches on 2026-12-08 and is recorded per finding in §2.E; that recount records states and does not close any finding — final closure still requires the SQL Server 2025 evidence gate and whole-package owner sign-off.

Three same-class documentation contradictions were found in this pass and corrected with the owner's approval, aligning them to the dominant correlation-without-FK rule already enforced by TD-21 §5.5, TD-32G §12.1/§18.1, TD-13 and the `Branch_Actor_Fields_Are_Correlation_Identity_Without_Local_Employee_Fk` test:

1. **TD-32G `RefundExecutions.ExecutedByEmployeeId`** claimed a local FK to `org.Employees`; corrected to a Central Employee GUID correlation, because Branch has no `org.Employees` table.
2. **TD-14 `payments.Refunds → payments.RefundExecutions`** claimed a row-conditional Branch-local execution FK; corrected to no physical FK in any database, because Branch executes Central-approved Online refunds with no local `Refunds` row and SQL Server cannot express a row-conditional FK.
3. **TD-32H §16.2** repeated the same conditional `RefundExecutions.RefundId` FK row; the row was removed and the §16.3 paragraph now records the correlation-without-FK rule and its reason.

Also recorded with the owner's approval: **Branch `payments.Refunds` stores `RefundStatus` with the same `CK_Refunds_RefundStatus_Code`** as Central, so the registry authority is "Central and Branch" in TD-32H §13, TD-34, TD-36, TD-37, TD-38, TD-39 and TD-40, and the Branch contract DDL, row-local CHECK tests and constraint catalog were extended accordingly.

Remaining Payments items are **runtime gates, not design gaps**: adapter/security/retention runtime evidence (F-47-07), typed polymorphic `SourceTransactionId`/`SourceLineId` Application-transaction validation, per-tender cap and allocation-sum arithmetic (F-47-04), and the deferred OnlineOrderReturn source aggregate.

This ledger supersedes “source crosswalk incomplete” status statements in the bounded reports, but it does not supersede or silently close any finding. The original TD-41–TD-51 batch reports remain the detailed source of truth for each finding.
