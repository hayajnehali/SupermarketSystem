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

### Phase 4 audit completion record (2026-12-13)
The TD-41 through TD-51 audit batches have completed their inventory/source reconciliation and finding-disposition pass. All 227 inventory entries are crosswalked to authoritative sources, all 226 detailed physical table specifications are accounted for, and all 49 non-guardrail findings have a recorded design disposition; F-50-05 remains the explicitly documented first-release guardrail. The batch reports preserve the distinction between schema-shape decisions, SQL Server 2025 contract evidence, and non-DDL Application/transaction/runtime gates. This closes roadmap Phase 4 (audit and disposition documentation) only. It does not close any TD-52 finding, complete the SQL Server 2025 evidence gate, or grant Central/Branch physical-schema approval. The Phase 5 finding-closure ledger and Phase 6 comprehensive SQL Server 2025 verification remain mandatory.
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
| F-41-01 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #307:** isolated tests prove valid and mismatched same-snapshot employee/device composite FKs, NO ACTION delete blocking, and enabled/trusted FK metadata. No production deployment claimed. |
| F-41-03 | **Design reconciled:** TD-14 §2 lists all three BranchEmployeeSessions dependencies (snapshot FK plus the two composite same-snapshot employee/device FKs). This is a relationship-matrix reconciliation; whole-package verification remains open. |
| F-42-01 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #313:** nine Central actor FKs accept valid principals, reject unknown actors, block referenced-user deletion and are enabled/trusted with NO ACTION; Branch actor GUIDs remain correlations without local identity FKs. Isolated DDL only. |
| F-43-01 | **SQL Server 2025 contract evidence recorded:** `ProcurementSupplierReturnReceiptFkTests` runs the local receipt-header FK contract independently for Branch and Central; accepts valid parents, rejects missing parents (547), blocks parent deletion (NO ACTION), and verifies FK enabled/trusted metadata. Supplemental `CentralSupplierReturnBatchProvenanceFkTests` verifies Branch/Central SupplierReturnLines batch/receipt/product/unit composite FKs, exact referenced alternate-key/index, ProductUnit local FKs, NO ACTION and invalid tuple rejection. No cross-database FK. Isolated contract DDL only. |
| F-44-01 | **Design reconciled and SQL Server 2025 DDL-contract verified:** Branch Product/ProductUnit projection FKs cover batches, balances, movement lines, reservations (base and commercial RequestedProductUnitId), reservation allocations, transfer receipt lines, stock-increase requests and stocktake locks. Evidence: `InventoryProductProjectionFkTests`, PRs #302 and #304; positive/mismatch rejection, NO ACTION, enabled/trusted metadata. Isolated DDL only; no production deployment claimed. |
| F-44-02 | **Design reconciled and SQL Server 2025 DDL-contract verified in PR #303:** alternate key `(InventoryBatchId, ProductId, ProductUnitId)` and all five dependent tuple FKs for balances, movement lines, reservation allocations (reservation + batch) and transfer receipt lines. Tests cover valid tuples, mismatches, exact ordered columns, NO ACTION and enabled/trusted metadata. Isolated DDL only. |
| F-45-01 | **SQL Server 2025 contract evidence recorded in PR #305:** Central and Branch local Pricing/Promotion FK matrices are instantiated and catalog-checked; valid parents accepted, missing references rejected, all FKs enabled/trusted with NO ACTION. Branch CustomerId, BranchId and Central actor GUIDs remain correlation-only with no local identity FK. Isolated DDL only. |
| F-45-02 | **SQL Server 2025 contract evidence recorded in PR #305:** bootstrap zero-active state, filtered at-most-one-active index, serialized same-Branch activation, successful replacement, injected-failure rollback preserving prior active snapshot, and concurrent activation leaving exactly one active row. Complete publication payload/hash/replay and price-dependent service gating remain runtime gates. Isolated DDL only. |
| F-45-03 | **Partial SQL Server 2025 contract evidence recorded in PR #305:** Central nullable CustomerId FKs, TransactionType allowlists, transaction-scoped redemption unique indexes and filtered Branch-wide/customer quota indexes are tested. Typed POSInvoice/OnlineOrder header/line/customer/Branch validation and coupon-to-promotion matching remain atomic Application transaction gates; no polymorphic FK is invented. |
| F-45-04 | **All 22 row-local Pricing/Promotion CHECKs plus 15 code allowlists SQL Server 2025-verified in PR #305** on Central and Branch contract copies; positive/negative cases, exact catalog set, enabled/trusted state and TD-36/TD-37 predicate parity verified. Isolated DDL only. |
| F-45-05 | **Partial SQL Server 2025 contract evidence recorded in PR #305:** all enumerated Central pricing actor FKs to auth.Users are present, enabled/trusted and NO ACTION; missing actors rejected. Employee-only AccountType and permission checks remain Application authorization gates; FK evidence proves existence only. |
| F-46-01 | **Design reconciled and SQL Server 2025-verified in PR #276:** optional Branch NO ACTION FKs to InventoryMovements, InventoryQuarantines and Branch-origin InventoryDisposalRequests; Central copy uses `(SourceBranchId, InventoryDisposalRequestId)` → `(SourceBranchId, SourceRecordId)` on its synchronized request projection. Tests cover valid/NULL refs, missing-parent rejection, NO ACTION deletes and wrong-Branch rejection. Central movement/quarantine projection tuples are now covered by the full F-46-02 matrix evidence in PR #305. Contract DDL tests only; no production migration claimed. |
| F-46-02 | **Complete SQL Server 2025 contract evidence recorded in PR #305** for all 30 Central POS projection FK relationships in TD-32G §19, including source-Branch-scoped invoice, discount allocation, batch provenance, return, inventory movement/quarantine/disposal and payment-transaction tuples. All are enabled/trusted NO ACTION; valid same-Branch rows accepted, wrong-Branch reference rejected and parent deletion blocked. Duplicate source replay/idempotency and immutable projection transaction behavior remain runtime gates. Isolated DDL only. |
| F-46-05 | **Physical design reconciled, owner-approved and SQL Server 2025-verified:** Branch and Central composite keys are defined in TD-20/TD-32G/TD-32L/TD-14. PR #273 passed the dedicated SQL Server 2025 (17.x) tests for normal batch/product/unit mismatch, composite-component batch mismatch, wrong original invoice line, no-invoice exception allocation and Central SourceBranchId/product/unit tuple enforcement. Contract DDL only; production migrations remain blocked pending whole-schema approval. |
| F-46-06 | **Design reconciled in PR #272; SQL Server 2025-verified in PR #273:** required Branch-local NO ACTION FK `SalePaymentAllocations.PaymentTransactionId` → Branch `PaymentTransactions.PaymentTransactionId`. The column is already NOT NULL; cash and electronic POS tenders both create a local Branch transaction row. Missing parent is rejected, NULL is rejected, and referenced parent cannot be deleted. Central synchronized POS source identity and the composite SalePaymentAllocations FK are now specified in TD-32H §17.1–§17.2 and TD-32G §19; SQL Server 2025 Central projection evidence remains pending. |
| F-47-01 | **Design reconciled and SQL Server 2025-verified:** exact Central/Branch PaymentMethods NO ACTION FKs for PaymentTransactions, SalePaymentAllocations, Refunds and refund-method exception requests/decisions; existing stable PaymentMethodId only. Evidence in `PaymentMethodFkMatrixTests`: real-method acceptance, unknown-method rejection (547), wrong-Branch composite-allocation rejection, NO ACTION delete blocking, exactly-one-decision-per-request (2627), and catalog proof that Branch `PaymentMethods` has no FK, no local `PaymentProviderAccounts` table and no `RefundMethodExceptionDecisions` table. Contract DDL tests only; no production migration claimed. |
| F-47-02 | **First-release design reconciled and SQL Server 2025-verified:** Branch-scoped Central PaymentTransactions and RefundTenderAllocations alternate keys/composite FKs are specified in TD-32H §17 and TD-32G §19. POSReturn, PaidInvoiceCancellation and OnlineOrderCancellation=4 use typed transactional validation; OnlineOrderCancellation is tied to the existing OrderCancellationRequests/Decisions workflow. OnlineOrderReturn=2 is reserved/rejected until an approved OrderReturns source model exists. Evidence: PR #286 `Refund_Tender_Allocation_Must_Reference_Exact_Branch_Scoped_Refund_And_Tender`, `BranchAndCentralRefundRelationshipFkTests` (Branch `SourceTransactionId` → `sales.SalesInvoices` FK, `RefundLines.RefundId` FK, Branch tender-allocation FKs and `(RefundId, OriginalPaymentTransactionId)` uniqueness, Central `AK_Refunds_SourceBranch_SourceRecord` and `RefundLines(SourceBranchId, RefundId)` composite FK with wrong-Branch rejection) and the Central `SalePaymentAllocations(SourceBranchId, PaymentTransactionId)` composite FK in `PaymentMethodFkMatrixTests`. Typed polymorphic source checks remain Application-transaction validation by approved design and are not physical-schema gaps. Contract DDL tests only. |
| F-47-03 | **Design reconciled and SQL Server 2025-verified:** nullable Central-local NO ACTION FK from PaymentReconciliationLines.PaymentTransactionId to online PaymentTransactions; unmatched settlement rows remain NULL. Evidence in PR #286 `Reconciliation_Line_May_Be_Unmatched_Or_Reference_Only_A_Central_Payment`: NULL unmatched acceptance, real-parent acceptance, unknown-parent rejection (547) and NO ACTION delete blocking. Contract DDL tests only. |
| F-47-05 | **Design reconciled and SQL Server 2025-verified:** Central auth.Users FKs for Central user actors; Central org.Employees FKs for synchronized Branch employee provenance; Branch actor fields validated against active BranchEmployeeSessions and BranchAccessSnapshotEmployees. Refunds.RequestedByEmployeeId/RequestedByUserId are source-channel specific with a named representation CHECK. Tests prove all seven Central actor FKs (4× auth.Users, 3× org.Employees) exist with the approved nullability, `ON DELETE NO ACTION`, enabled and trusted in `sys.foreign_keys`, with no polymorphic or cross-database FK; positive inserts and missing-parent rejection (error 547) run against real SQL Server 2025. System/Service actor representation follows TD-32A §14.4 (`RevokedByActorKind`/`RevokedByActorReference`) as a contract-parity test only — no Payments actor column and no approved decision changed. Contract DDL tests only; no production migration claimed. |
| F-47-06 | **Design reconciled and SQL Server 2025-verified:** deterministic named row-local CHECKs for PaymentTransactions/Attempts amounts, Refunds/RefundExecutions amounts and command representation, provider configuration effective period, reconciliation line amount bounds/difference arithmetic, refund-method decision and refund actor representation. PaymentProviderAccounts.Environment already uses its named code allowlist. Behavior tests cover positive/negative values, NULL and boundary cases, Central/Branch code allowlists (Branch POS rejects Central-only codes) against real SQL Server 2025; catalog tests assert the exact 25 Central and 12 Branch constraint names are present, enabled and trusted in `sys.check_constraints`. Registry parity tests prove TD-36 ↔ TD-37 ↔ expected 37-name set equality and exact predicate preservation **in both registries** (a predicate present in only one registry fails). Registry gap closed: `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` (TD-21 L294, TD-32H §17.3) is now indexed in both TD-36 and TD-37 with its approved predicate `AllocatedRefundAmount > 0`; no business rule or approved decision changed. Contract DDL tests only; no production migration claimed. |
| F-47-07 | **Design reconciled:** SupportedCurrencies JSON ARRAY v1/4 KiB; PublicConfiguration JSON OBJECT v1/16 KiB; provider events JSON/XML/TEXT with adapter/provider versions, sanitized 64 KiB payload and 256 KiB ingress cap; reconciliation metadata JSON OBJECT v1/16 KiB. SQL Server ISJSON and size CHECKs are indexed in TD-36/TD-37; adapter/security/retention runtime evidence pending. |
| F-48-01 | **Design reconciled:** optional Branch-local NO ACTION FKs from DeliveryReturnInspections.InventoryMovementId/InventoryQuarantineId to the exact Branch inventory PKs; recorded in TD-18 §5.1/§9.1, TD-32E Appendix A, TD-22 §11.2 and TD-32I §8.4; no Central copy exists. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): both optional Branch inventory FKs accept NULL and valid parents and reject missing parents (error 547), `ON DELETE NO ACTION`, enabled and trusted in `sys.foreign_keys`. |
| F-48-02 | **Design reconciled:** composite-key package on existing columns — alternate keys `Orders (OrderId, BranchId)` and `Orders (OrderId, CustomerId)`, `DeliveryAreas (DeliveryAreaId, DeliveryCityId)` with composite FKs from FulfillmentTasks, OrderDeliveryDetails (city/area), OrderNotifications and DeliveryDisputes (order/customer); OrderCancellationDecisionLines same-order ownership and DeliveryAssignments same-Branch ownership stay documented atomic Application contracts with negative/concurrency tests; recorded in TD-22 §3.2/§4.3/§5.1/§5.2/§6.1/§10.2/§11.3, TD-32I §4/§8.1–§8.3/§8.5 and TD-14 §8; no new column, no cross-database FK. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12) for the two Orders alternate keys and the four composite FKs (task order/branch, notification order/customer, dispute order/customer, city/area) with wrong-parent rejection (547) and NO ACTION delete blocking; the OrderCancellationDecisionLines and DeliveryAssignments tuples remain non-expressible in contract DDL and stay Application runtime gates. |
| F-49-01 | **Design reconciled:** Central-local NO ACTION FK LoyaltyPointTransactions.LoyaltyAccountId → LoyaltyAccounts plus the closed SourceType map (POSInvoice=1/OnlineOrder=2/SalesReturn=3/Expiry=4/CentralAdjustment=5) recorded in TD-22 §7.3, TD-14 §9 and TD-32I §8.3; SourceTransactionId stays a typed correlation, no polymorphic FK, no new column. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): missing LoyaltyAccountId parent rejected (547), closed SourceType map accepts 1..5 and rejects 0 and 6 (547), FK NO ACTION enabled and trusted. |
| F-49-02 | **Design reconciled (owner-approved schema shape):** `LoyaltyPointLotAllocations.LoyaltyAccountId` new NOT NULL column; alternate keys `LoyaltyPointTransactions (LoyaltyPointTransactionId, LoyaltyAccountId)` and `LoyaltyPointLots (LoyaltyPointLotId, LoyaltyAccountId)` with two composite same-account FKs from the allocation; EarnTransactionId-must-be-Earn and AllocationType compatibility remain atomic cross-row Application contracts; recorded in TD-22 §7.4, TD-32I §4/§8.3 and TD-14 §9. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): NOT NULL `LoyaltyAccountId` rejects NULL (515), both composite same-account FKs reject a foreign account (547), the preserved three-column allocation unique rejects duplicates (2601/2627), all enabled and trusted. |
| F-49-03 | **Design reconciled:** Orders alternate key (OrderId, CustomerId) + CustomerComplaints composite FK; ComplaintAssignments alternate key (ComplaintAssignmentId, CustomerComplaintId) + ComplaintActions composite FK; one active assignment per complaint enforced by filtered unique index UNIQUE (CustomerComplaintId) WHERE UnassignedAtUtc IS NULL. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): complaint order/customer composite FK rejects a foreign customer or missing order (547), action-to-assignment composite FK rejects a mismatched pair (547), and the filtered unique index allows one active assignment per complaint, rejects a second active one (2601) and allows further assignments after unassignment. |
| F-49-04 | **Design reconciled:** Central CRM/Loyalty actor fields mapped per field to Central-local NO ACTION FKs (auth.Users for typed UserIds, org.Employees for ComplaintAssignments.AssignedEmployeeId) in TD-32I §8.3; Branch rows keep correlations, no Branch FK to Central identity tables. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): all six actor FKs (5× auth.Users, 1× org.Employees) accept valid parents and reject missing parents (547), `DecidedByUserId` alone is nullable, the other five columns are NOT NULL, all `ON DELETE NO ACTION` enabled and trusted. |
| F-50-01 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #311:** Expense approval/request composite FK accepts matching approval and rejects cross-request approval; NO ACTION and enabled/trusted metadata verified. Isolated DDL only. |
| F-50-02 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #311:** same-Branch asset and same-request assignment tuples reject mismatches; NO ACTION and enabled/trusted metadata verified. Isolated DDL only. |
| F-50-03 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #311:** deposit/source-Branch, shift and reconciliation tuples reject mismatches; duplicate source facts rejected; enabled/trusted NO ACTION FKs verified. Isolated DDL only. |
| F-50-04 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #311:** eleven typed Central User/Employee actor FKs accept valid principals, reject unknown principals, block deletion and are enabled/trusted with NO ACTION. Mixed-actor correlations remain outside this DDL proof. |

Table A holds 31 rows after the 2026-12-08 correction: the row that mislabeled `F-50-05` with CashDepositLines uniqueness content was merged into F-50-03 (its true scope), and source finding F-50-05 (the PayrollTrackingRecords release guardrail) is recorded under the release-exclusion note after table D. Four IDs (F-45-02, F-45-04, F-47-06, F-47-07) are cross-listed in more than one table and are counted once in the 50-finding total.

**Recommended default:** when both parent and child are persisted in the same database, use explicit local NO ACTION FKs and composite alternate keys to enforce same-owner/same-parent invariants. Across Central/Branch databases, never create cross-database FKs; use typed correlation IDs, authenticated source scope and atomic validation. Do not infer actor FKs from a column name—decide each typed UserId/EmployeeId target. For F-49-02, adding LoyaltyAccountId to LoyaltyPointLotAllocations with composite FKs to both the lot and transaction is the owner-approved shape (2026-12-09) and is now recorded in TD-22 §7.4 and TD-32I §4/§8.3.

### B. JSON, structured payload and schema-version contracts — 6 findings

| Finding | Required closure |
|---|---|
| F-42-03 | **SQL Server 2025 contract evidence recorded:** `ProductRequestPayloadContractTests` accepts NULL, a version-1 JSON object and the exact 16,384-byte boundary; rejects malformed JSON, arrays and 16,386-byte payloads; verifies both named CHECKs enabled/trusted. Strict schemaVersion/property validation remains an Application gate. Isolated contract DDL only. |
| F-43-02 | **SQL Server 2025 contract evidence recorded:** `ProcurementPayloadContractTests` verifies all three JSON OBJECT and byte-limit CHECK pairs, NULL optionality, exact byte boundaries, malformed/array rejection, over-limit rejection, enabled/trusted metadata and NOT NULL SnapshotPayload behavior. Version-1 property/allowed-reason validation remains an Application gate. Isolated contract DDL only. |
| F-48-05 | **Design reconciled:** ConditionPayload is a version-1 JSON condition envelope (`free-delivery-rule/v1`, 8 KiB); the existing IsJson CHECK is completed by a named size CHECK in TD-32I §16.1, indexed in TD-36 §13/TD-37. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): the 8192-byte boundary is accepted exactly, oversize payloads and non-JSON text are rejected (547), both CHECKs enabled and trusted. |
| F-49-05 | **Design reconciled:** ten deterministic CRM/Loyalty row-local CHECK names plus versioned loyalty rule-payload contracts (16 KiB, named ISJSON/size) recorded in TD-32I §16, TD-22 and TD-36 §13/TD-37. SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): LoyaltyProgramRules payload/period/duration checks, LoyaltyPointLots bounds, allocation positivity, phone-verification attempt/expiry, duplicate-resolution difference and unassignment ordering all accept approved values and reject violations (547); the 16384-byte payload boundary is enforced exactly; all enabled and trusted. |
| F-51-01 | **Design reconciled:** all six messaging payload fields designated JSON in TD-12 §9 with 12 named ISJSON/size CHECKs; result/outcome schema versions bound to OperationType/OutcomeCode (no new column). Full TD-12 CHECK registry indexing is recorded in TD-36 §16/TD-37 under F-51-02. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |
| F-47-07 | Define provider/settlement payload format, schema version, size, validation and redaction contracts. |

**Recommended default:** use versioned JSON only for genuinely structured payloads, a strict allowlisted Application schema, a bounded size, canonical serialization and named ISJSON CHECKs where supported. Never store executable expressions, arbitrary SQL or credentials in rule/payload fields.

### C. Stable CHECK naming and code-registry parity — 8 findings

| Finding | Required closure |
|---|---|
| F-42-02 | **Design reconciled; SQL Server 2025 contract evidence recorded in PR #313:** all 17 named row-local/localized-pair CHECKs accepted valid rows, rejected invalid rows and were enabled/trusted on both Central and Branch contract databases. Isolated DDL only. |
| F-43-03 | **Evidence-complete for the named row-local CHECK scope (2026-12-15); formal closure remains part of whole-package sign-off.** All 77 unique TD-32C CHECK identifiers are referenced by six SQL Server 2025 Procurement test suites (11 + 6 + 22 + 19 + 21 + 8 references, overlapping; union 77/77). Positive/negative cases and enabled/trusted metadata are covered; Branch/Central copies are tested independently where specified. Architecture tests require source CHECK names in TD-36/TD-37 and numeric predicate parity against TD-34/TD-32C. PR #330 strengthened numeric tests for 255 rejection and nullable SupplierReturnTerms codes (NULL accepted), added the exact 77-name Architecture coverage guard, and passed SQL Server 2025 CI (107/107 Physical Schema tests); this evidence is accepted. Aggregate invoice/payment/return concurrency and transaction rules remain separate Application/runtime gates. |
| F-44-03 | **Design reconciled and all 29 SQL Server 2025 row-local CHECK contracts verified:** shared 9 predicates in Branch and Central plus the remaining Branch/Central inventory predicates and two Central stocktake snapshot predicates. Evidence: `InventoryRowLocalCheckContractTests` (PR #301) and `InventoryRemainingRowLocalCheckTests` (PR #304); positive/negative boundaries and enabled/trusted metadata. Isolated DDL only. |
| F-45-04 | **SQL Server 2025-verified in PR #305:** all 22 named Pricing/Promotion row-local CHECKs plus 15 code allowlists, Central/Branch catalog equality, enabled/trusted metadata and TD-36/TD-37 predicate parity. |
| F-46-03 | **All 12 named POS/Sales/Return row-local CHECKs SQL Server 2025-verified in PR #305** on Branch and Central synchronized-history contract copies; positive/negative cases, exact catalog names, enabled/trusted metadata and TD-36/TD-37 predicate parity verified. Isolated DDL only. |
| F-47-06 | **SQL Server 2025-verified:** 37 Payments/Refunds CHECK names and exact predicates indexed in TD-36/TD-37 are parity-tested both ways (set equality plus per-check predicate preservation **required in each registry**, not either-or), and contract-DDL names are a subset of both registries; catalog tests assert enabled+trusted. Registry gap closed: `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` (approved predicate `AllocatedRefundAmount > 0`, TD-21 L294 / TD-32H §17.3) is now indexed in both TD-36 and TD-37. |
| F-48-04 | **Design reconciled:** 10 Online/Fulfillment row-local CHECK names with exact predicates and owning databases assigned in TD-32I §17 and indexed in TD-36 §15/TD-37; DeliveryReturnInspections has no inspected-quantity column (cross-reference TD-32G). SQL Server 2025 contract evidence recorded in PR #295 (2026-12-12): all seven Central and three Branch row-local CHECKs accept approved values and reject violations (547), enabled and trusted in `sys.check_constraints`. |
| F-51-02 | **Design reconciled:** 13 TD-12 row-local CHECK names with exact predicates/owning databases in TD-12 §10.1, plus the 12 payload CHECKs, indexed in TD-36 §16/TD-37; SourceSystem mapping `1 = Central`, `2 = Branch` in TD-12 §4; the five technical messaging families are explicitly exempted per TD-34 §23 with no renumbering. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |

F-49-05 also includes CRM/Loyalty row-local checks and is counted under payload contracts above to avoid double-counting.

**Recommended default:** apply TD-26 deterministic `CK_{Table}_{Rule}` names, update TD-36/TD-37 manifests and enforce bidirectional registry-to-SQL predicate parity in Architecture.Tests. Do not rename or renumber existing persisted codes without an explicit compatibility decision.

### D. Lifecycle, concurrency and retention — 8 findings

| Finding | Required closure |
|---|---|
| F-41-02 | **Design reconciled; SQL transaction-contract evidence recorded in PR #331.** The owner-approved lifecycle remains: zero active snapshots only during initial Branch provisioning; exactly one after first activation. PR #307 verifies the filtered at-most-one index. PR #331 verifies post-activation exactly-one, operational zero-active rejection, child-count/relationship validation, atomic rollback, concurrent monotonic SourceVersion publication, idempotency/hash conflicts, session rebinding/revocation and deadline preservation (Physical Schema CI 111/111). The fixture is test-only and does not prove production Application-service integration; that remains required. No column or table is added. |
| F-45-02 | **SQL Server 2025 contract evidence recorded in PR #305** for bootstrap, filtered uniqueness, serialized activation, rollback and concurrent replacement; complete publication payload/hash/replay remains open. |
| F-46-04 | **Domain acceptance tests passed in PR #305 CI (178/178 Branch.Domain tests):** returns consume immutable original basket-discount allocations across partial returns, multiple discounts, eligible zero-share rows and largest-remainder ties. SQL persistence/transaction proof and concurrent return/refund caps remain runtime gates; no persistence evidence is claimed. |
| F-47-04 | **Owner-approved (commit `203e5bb`, 2026-12-05) and physically mapped:** one Refund aggregate with a required `payments.RefundTenderAllocations` child per original successful tender, including per-tender caps. Logical model in TD-13/TD-14/TD-21 §5.2A; physical keys and FKs in TD-32H §17.3 and TD-32G §19. SQL Server 2025 key evidence recorded under F-47-02. Per-tender cap and allocation-sum arithmetic remain Application transaction rules, not schema gaps. |
| F-48-03 | **Design reconciled:** atomic task-creation transaction contract — one Central transaction creates exactly the two required task rows (one Picking plus one terminal Delivery/Pickup matching `FulfillmentType`, both on the order's assigned Branch) when the paid order is accepted; required-task existence and type matching are not row-local-checkable and stay Application/transaction invariants with negative tests; `UNIQUE (OrderId, TaskType)` and one-active-assignment semantics preserved; recorded in TD-48, TD-22 §5.2, TD-32I §2.4 and TD-14 §8; no column, table or index added. No additional row-local SQL Server constraint is applicable; required-task existence/type matching remain Application transaction tests and are not SQL DDL evidence gates. |
| F-51-03 | **Design reconciled:** ten deterministic row-local lease/status/outcome pairing CHECKs with exact predicates added to TD-12 §10.1 (3 named CHECKs on OutboxMessages, 4 on InboxMessages, 3 on BranchCommands) and indexed in TD-36 §17/TD-37; transitions, lease ownership and worker concurrency stay atomic transaction logic with integration tests; recorded in TD-51 and TD-12 §10.1; no column added. SQL Server 2025 positive/negative execution evidence recorded in PR #294 (2026-12-12). |
| F-51-04 | **Design reconciled:** owner-approved retention windows and lifecycle rules recorded in TD-12 §11 — Outbox terminal 90d; Inbox terminal diagnostics clearable 90d with identity/outcome retained 365d; ProcessedOperations 365d after `CompletedAtUtc` and never before the (configurable, <365d) maximum replay/recovery horizon; BranchCommands terminal 180d; SyncCheckpoints permanent; quarantine evidence until remediation + 180d; purge ordering, legal/security holds and operator-controlled correction/replay (unchanged MessageId/OperationId, no repeated completed effect, explicit same-key/different-hash adjudication) specified; TD-10 §10 updated. No column added. Retention/purge ordering, legal/security holds and recovery are runtime/operations evidence gates; SQL Server CHECK/FK evidence is not applicable to these lifecycle behaviors. |
| F-51-05 | **Owner-approved (2026-12-09):** the complete TD-10 logical model is approved; TD-10 status line and the technical-design register now read owner-approved, no clause remains listed as unapproved, and the approved semantics are unchanged (business rejection = `OutcomeCode` on `Acknowledged`, code 3 reserved, Direction 1=C2B/2=B2C). Governance status change only; no column, table, predicate or numeric reassignment. |

PayrollTrackingRecords (source finding **F-50-05** in TD-50) and RefundAttempts are confirmed release exclusions, not open schema findings and not requests to add those tables. The TD-50 batch line discrepancy noted on 2026-12-08 is now resolved: that line records F-50-01/F-50-02/F-50-04 and F-50-03 as design reconciled 2026-12-09 and F-50-05 as a release-scope guardrail, matching this register; no finding was closed by the alignment.

### E. Finding status matrix (all 50 findings, recorded 2026-12-08; updated 2026-12-09)

This matrix documents the recorded state of every finding from TD-41 through TD-51. It does not close any finding: closure still requires recorded evidence or an explicit owner exception plus whole-package sign-off. "Design disposition" means the source batch report contains a `**Disposition`/`**Owner disposition`/`**Implementation disposition` paragraph. "SQL evidence" means the source report records SQL Server 2025 test evidence, usually naming a merged PR.

| Finding | Design disposition | SQL Server 2025 evidence | Recorded state |
|---|---|---|---|
| F-41-01 | Yes (design reconciled 2026-12-09) | Recorded — PR #307 | Same-snapshot composite FK contract evidence; isolated DDL only |
| F-41-02 | Yes (design reconciled 2026-12-09) | Partial transaction-contract evidence — PR #307 + PR #331 | Filtered index and SQL transaction contract verified (111/111 Physical Schema tests); production Application-service integration remains open |
| F-41-03 | Yes (design reconciled 2026-12-09) | Relationship-matrix evidence | TD-14 dependency inventory reconciled; whole-package verification remains open |
| F-42-01 | Yes (design reconciled 2026-12-09) | Recorded — PR #313 | Nine Central actor FKs; unknown actor rejected; NO ACTION delete block; Branch correlation-only behavior; enabled/trusted metadata |
| F-42-02 | Yes (design reconciled 2026-12-08) | Recorded — PR #313 | All 17 named CHECKs tested positive/negative on Central and Branch; enabled/trusted metadata |
| F-42-03 | Yes (design reconciled 2026-12-08) | Recorded — `ProductRequestPayloadContractTests` | JSON OBJECT/16 KiB SQL contract verified; strict version/property validation remains Application gate |
| F-43-01 | Yes (design resolved 2026-12-05) | Recorded — `ProcurementSupplierReturnReceiptFkTests` + `CentralSupplierReturnBatchProvenanceFkTests` | Branch and Central local FK contract, missing-parent rejection, NO ACTION and enabled/trusted metadata verified |
| F-43-02 | Yes (design reconciled) | Recorded — `ProcurementPayloadContractTests` | Three JSON payload contracts and exact byte boundaries verified; strict Application schema validation remains open |
| F-43-03 | Yes (design reconciled) | Evidence complete for named CHECK scope — 77/77 source identifiers | All 77 TD-32C CHECK names have positive/negative SQL Server 2025 test-source coverage with enabled/trusted metadata; final formal closure remains whole-package owner sign-off |
| F-44-01 | Yes (design reconciled) | Recorded — PRs #302/#304 | SQL Server 2025 Product/ProductUnit FK contract evidence recorded; isolated DDL only |
| F-44-02 | Yes (design reconciled) | Recorded — PR #303 | SQL Server 2025 same-batch composite-FK contract evidence recorded; isolated DDL only |
| F-44-03 | Yes (design reconciled) | Recorded — PRs #301/#304 | All 29 Branch/Central row-local CHECK contract tests recorded; isolated DDL only |
| F-45-01 | Yes (design reconciled) | Recorded — PR #305 | Central/Branch local FK matrix and NO ACTION contract evidence recorded |
| F-45-02 | Yes (lifecycle resolved) | Recorded — PR #305 | Bootstrap, filtered uniqueness, serialized activation, rollback and concurrency contract evidence; runtime publisher gates remain |
| F-45-03 | Yes (design reconciled) | Partial — PR #305 | Customer FKs and redemption/quota indexes verified; typed source transaction rules remain Application gates |
| F-45-04 | Yes (design reconciled) | Recorded — PR #305 | 22 row-local checks + 15 code allowlists and TD-36/TD-37 predicate parity verified |
| F-45-05 | Yes (actor policy reconciled) | Partial — PR #305 | Central actor FK existence verified; Employee-only authorization remains an Application gate |
| F-46-01 | Yes (design reconciled) | Recorded — PR #276 | Contract-DDL evidence recorded |
| F-46-02 | Yes (design reconciled) | Recorded — PR #305 | Full 30-relationship Central POS projection FK matrix verified; replay/idempotency remains a runtime gate |
| F-46-03 | Yes (design reconciled) | Recorded — PR #305 | All 12 Branch/Central row-local CHECKs and TD-36/TD-37 predicate parity verified |
| F-46-04 | Yes (implementation disposition; tests PR #269) | Domain tests passed — PR #305 CI; persistence pending | Immutable basket-discount return calculation verified at Domain level; persistence/transaction and concurrency remain open |
| F-46-05 | Yes (owner-approved; disposition line aligned this pass) | Recorded — PR #273 | Contract-DDL evidence recorded |
| F-46-06 | Yes (disposition recorded this pass from §5/§6 evidence) | Recorded — PRs #272/#273/#305 | Branch FK and Central synchronized PaymentTransaction projection tuple contract evidence recorded; replay/runtime gates remain |
| F-47-01 | Yes (design reconciled) | Recorded — 2026-12-08 `PaymentMethodFkMatrixTests` | Contract-DDL evidence recorded |
| F-47-02 | Yes (first-release design reconciled) | Recorded — PR #286 | OnlineOrderReturn reserved; typed source validation = Application gate |
| F-47-03 | Yes (design reconciled) | Recorded — PR #286 | Contract-DDL evidence recorded |
| F-47-04 | Yes (owner-approved `203e5bb`) | By reference — F-47-02 | Per-tender cap arithmetic = Application runtime gate |
| F-47-05 | Yes (design reconciled; disposition line aligned this pass) | Recorded — PR #287 | Contract-DDL evidence recorded |
| F-47-06 | Yes (design reconciled; disposition line aligned this pass) | Recorded — §6 batch disposition (2026-12-08) | Contract-DDL evidence recorded |
| F-47-07 | Yes (design reconciled; disposition line aligned this pass) | Recorded — PR #285 | Adapter/security/retention = runtime gate |
| F-48-01 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-48-02 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded for the four composite FKs and the Orders/DeliveryAreas keys; the OrderCancellationDecisionLines and DeliveryAssignments tuples remain Application runtime gates |
| F-48-03 | Yes (design reconciled 2026-12-09) | Application transaction evidence pending | Atomic two-task creation, Branch assignment and negative/concurrency cases; no row-local SQL DDL proof is applicable |
| F-48-04 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-48-05 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-01 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-02 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded; EarnTransactionId-must-be-Earn stays an Application runtime gate |
| F-49-03 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-04 | Yes (design reconciled 2026-12-09) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-49-05 | Yes (design reconciled 2026-12-08) | Recorded - PR #295 | Contract-DDL evidence recorded |
| F-50-01 | Yes (design reconciled 2026-12-09) | Recorded — PR #311 | Matching approval/request accepted; cross-request approval rejected; NO ACTION and enabled/trusted FK metadata verified on SQL Server 2025 isolated contract DDL |
| F-50-02 | Yes (design reconciled 2026-12-09) | Recorded — PR #311 | Same-Branch asset and same-request assignment mismatches rejected; NO ACTION and enabled/trusted FK metadata verified on SQL Server 2025 isolated contract DDL |
| F-50-03 | Yes (design reconciled 2026-12-09) | Recorded — PR #311 | Deposit/source-Branch and shift/reconciliation tuples reject mismatches; duplicate source facts rejected; SQL Server 2025 isolated contract DDL |
| F-50-04 | Yes (design reconciled 2026-12-09) | Recorded — PR #311 | Eleven typed Central User/Employee actor FKs accept known principals, reject unknown principals, block deletes and are enabled/trusted with NO ACTION on SQL Server 2025 isolated contract DDL |
| F-50-05 | Release guardrail (PayrollTrackingRecords) | n/a | Guardrail/release exclusion per this register; the TD-50 batch line now records F-50-05 as a release-scope guardrail (aligned 2026-12-09); no closure |
| F-51-01 | Yes (design reconciled 2026-12-08) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-02 | Yes (design reconciled 2026-12-08) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-03 | Yes (design reconciled 2026-12-09) | Recorded — PR #294 | Contract-DDL evidence recorded |
| F-51-04 | Yes (design reconciled 2026-12-09) | Runtime/operations evidence pending | Retention purge ordering, holds, replay/recovery and operational safeguards; not a row-local SQL DDL gate |
| F-51-05 | Yes (owner-approved 2026-12-09) | n/a (governance status) | TD-10 approved; no evidence gate |

**Counts (2026-12-13, updated 2026-12-15 after PR #318 and the F-43-03 reconciliation):** 0 findings have no recorded disposition — all 49 non-guardrail findings carry a recorded design disposition. **43 findings have at least partial SQL Server 2025 contract evidence** (the previously recorded 33: F-41-01, F-41-02 transaction-contract evidence recorded (PR #331; production Application integration still open), F-44-01, F-44-02, F-44-03, F-45-01, F-45-02, F-45-03 partial, F-45-04, F-45-05 partial, F-46-01, F-46-02, F-46-03, F-46-05, F-46-06, F-47-01, F-47-02, F-47-03, F-47-05, F-47-06, F-47-07, F-48-01, F-48-02 partial, F-48-04, F-48-05, F-49-01, F-49-02, F-49-03, F-49-04, F-49-05, F-51-01, F-51-02, F-51-03; plus F-42-03, F-43-01 and F-43-02 with recorded contract tests, and F-43-03 named CHECK evidence complete (77/77 test-source references), plus F-50-01..04 contract tests recorded in PR #311, and F-42-01/F-42-02 contract tests recorded in PR #313). **Four findings remain with explicit non-DDL/runtime evidence gates** (F-46-04, F-47-04, F-48-03 and F-51-04). F-41-03 is covered by the reconciled TD-14 relationship matrix and does not require a SQL test; F-51-05 is owner-approved governance with no evidence gate. F-41-02 has SQL Server 2025 transaction-contract evidence in PR #331 (111/111 Physical Schema tests), but remains partial until the production Application service implements and integration-tests the same transaction boundary. F-43-03 is evidence-complete for its named row-local CHECK scope: the full 77/77 TD-32C identifier set is referenced by the six Procurement SQL Server 2025 test suites, including PRs #327 and #328; PR #330 added explicit NULL acceptance for the two nullable SupplierReturnTerms code fields, 255 rejection and the exact 77-name Architecture guard; its CI passed 107/107 Physical Schema tests, so the strengthened cases are accepted. Aggregate transaction/concurrency rules remain separate runtime gates. F-50-05 is a release guardrail. 0 + 49 + 1 = 50. The existing tests were included in successful CI runs on their respective PRs; PR #311 adds four F-50 contract tests; PR #313 adds F-42-01/02; PR #315 adds six Procurement CHECK contracts and source-to-registry coverage for all named CHECK references in TD-32A..TD-32M. PR #318 CI passed: SQL Server 2025 physical tests 102/102, Architecture tests 41/41, Central SQL tests 2/2, Central Domain 68/68, Branch Domain 178/178, .NET 10 build and NuGet license audit. Total across these suites: 391/391. PR #318 adds five physical SQL test cases and supplemental supplier-return/maintenance contract evidence. These tests execute isolated contract DDL and do not prove production deployment. PR #294 recorded F-51-01..03; PR #295 F-48/49; PRs #301–#304 F-44; PR #305 F-45-01..05 and F-46-02/03; PR #307 F-41-01 and partial F-41-02. F-46-04 Domain tests passed but persistence/transaction/concurrency remain open. Whole-package Central/Branch sign-off and physical approval remain open.

**Corrections recorded in this pass (owner-approved, 2026-12-08):** (a) the F-50-05/CashDepositLines mislabel in this ledger and in TD-53 was corrected by re-attribution to F-50-03, and the "row/aggregate amount rules" element was dropped as undefined in TD-41–TD-51; (b) stale `**Status:**` lines in TD-43, TD-44, TD-45, TD-46 and TD-47 were updated to match the dispositions already recorded in those files; (c) stale per-finding "SQL evidence pending" lines in TD-46 (F-46-05) and TD-47 (F-47-05/06/07) were aligned with the batch-section evidence already recorded in the same files; (d) a finding-level disposition was added for F-46-06 from its existing §5/§6 evidence; (e) TD-53 rows F-43-01 and F-46-01 were marked superseded by the later recorded dispositions. No finding was closed, no schema shape changed and no business rule changed by this pass.

## 3. Cross-cutting closure workstreams

The 50 findings should be closed through a small number of reviewable workstreams, with one PR open at a time:

1. **FK and tuple decision package:** finalize the Central/Branch local FK matrix, composite alternate keys, typed source mappings, Branch correlation rules and actor identity disposition. TD-53 proposes a disposition for 27 of the 31 workstream-A findings (the four cross-listed IDs F-45-02/F-45-04/F-47-06/F-47-07 are covered where they are listed, and source F-50-05 is a release guardrail outside this workstream). Owner approval for the schema-shape proposals has been obtained (F-46-05 on 2026-12-05; F-49-02, F-48-02 and F-50-03 on 2026-12-09) and all four are recorded in the physical specs; PR #311 adds targeted SQL Server 2025 contract evidence for F-50-01..04. Whole-schema and runtime verification remain open.
2. **Payload contract package:** finalize serialization, schema versions, size limits, ISJSON and compatibility rules for Product, Procurement, Online, Loyalty and Sync payloads.
3. **CHECK/registry package:** assign deterministic names, reconcile TD-34 where applicable, update TD-36/TD-37 and extend Architecture.Tests to compare exact predicates and code values.
4. **Lifecycle/retention package:** close bootstrap, return valuation, task cardinality, lease/recovery, retention/purge/quarantine and release-exclusion decisions. Complete at design level on 2026-12-09 (phase 5d): F-41-02 snapshot lifecycle, F-48-03 task cardinality, F-51-03 pairing CHECKs, F-51-04 retention windows (TD-12 §11) and F-51-05 TD-10 approval are owner-approved and recorded; F-46-04 return valuation carries its implementation disposition. SQL Server 2025 evidence for the new CHECKs is recorded in PR #294 (2026-12-12); retention/purge behavior remains pending.
5. **SQL Server evidence package:** run positive/negative tests on an isolated SQL Server 2025 instance for FKs, composite tuples, unique/filtered indexes, CHECKs, concurrency, replay, rollback and delete behavior. Existing EnsureCreated-based tests are not a substitute for the approved migration/DDL verification gate. Progress: Phase 6a (durable messaging CHECK/unique-index evidence) recorded in PR #294 (2026-12-12); PR #311 adds isolated SQL Server 2025 contract evidence for F-50-01..04. Whole-schema execution and non-DDL/runtime gates remain open.
6. **Final owner sign-off:** approve Central and Branch physical schema packages independently, record exceptions, and confirm no unreviewed inventory delta remains.

## 4. EF Core readiness gate

**EF Core implementation is not yet authorized by the physical design gate.** Source crosswalk is complete, and the post-PR #313 recount in §2.E shows 0 findings without a recorded disposition, **four findings with explicit non-DDL/runtime evidence gates**, **43 findings with at least partial SQL Server 2025 contract evidence** (isolated contract DDL only; F-41-02 has test-fixture transaction evidence, but production Application integration remains open), and 1 release guardrail. Whole-package Central/Branch owner sign-off is still missing.

Start EF Core only after:
- All schema-shape findings have an approved decision and the physical source documents are updated.
- All local FK/composite tuple, payload, CHECK and code-registry decisions are reconciled.
- TD-36/TD-37 and Architecture.Tests pass against the approved inventory and physical predicates.
- SQL Server 2025 integration evidence is green.
- Central and Branch physical schema packages receive explicit final approval.

Then proceed in a separate implementation sequence: shared primitives/conventions, Central DbContext and mappings, Branch DbContext and mappings, model parity tests, migration generation/review, then isolated migration execution. Do not generate migrations from a partially approved model.

## 5. Current disposition

- Inventory source crosswalk: **227/227 active inventory entries complete**. TD-13 has 228 named rows because `payments.RefundAttempts` is separately listed as a reserved proposal excluded from the initial inventory/physical scope; TD-41–TD-51 crosswalks cover all 228 named rows including that exclusion.
- Detailed table specifications: **226/226 accounted for**; PayrollTrackingRecords remains a nonphysical placeholder.
- Consolidated findings: **50 total — none formally closed pending whole-package closure/sign-off**; per-finding recorded states are in §2.E (0 without disposition, four findings with explicit non-DDL/runtime gates, 43 with at least partial SQL Server 2025 contract evidence, 1 release guardrail; F-41-03 has relationship-matrix evidence and F-51-05 is owner-approved governance).
- SQL Server 2025 physical execution evidence: **CI verification suite completed successfully on 2026-12-13, but not a whole-schema production approval**; PR #311 adds F-50-01..04, PR #313 adds F-42-01/02, PR #315 extends F-43-03 to eleven core Procurement CHECK contracts, and PR #318 adds eight supplemental supplier-return CHECK contracts plus composite return-line FK and maintenance projection tests. Source-to-registry coverage across TD-32A..TD-32M remains enforced. F-41-02 remains partial; F-43-03 named CHECK evidence is complete (77/77 test-source references); four non-DDL/runtime gates remain. Production DDL/migration parity and final Central/Branch sign-off are still open.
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


## 6. Phase 7 consolidated reconciliation pass — 2026-12-13

The Phase 7 review confirmed that TD-13 contains 228 distinct named rows: 227 active inventory entries plus the separately excluded `payments.RefundAttempts` proposal. The 227 active entries comprise 226 in-scope physical tables and the deferred non-physical `operations.PayrollTrackingRecords` placeholder. The 226 physical definitions remain distributed across the module detailed schemas and TD-32A..TD-32M; neither the placeholder nor the proposal is a missing physical table.

The consolidated review recorded and corrected these source-level inconsistencies:

1. **SQL Server delete action:** TD-14 previously described `online.StorePolicies.ApprovedByUserId` with `ON DELETE RESTRICT`, while TD-32I specified `NO ACTION`. TD-14 now uses SQL Server `ON DELETE NO ACTION` and EF Core `DeleteBehavior.NoAction`, consistent with the physical schema standard.
2. **Maintenance work-log projection:** TD-32J now defines the exact Branch confirmation-only column subset, its Branch-local MaintenanceRequests FK, Central Employee GUID correlation, idempotency key, and Central synchronization boundary. Central technician work/report/cost authority is unchanged.
3. **Central inventory section references:** TD-32L's appended FK/provenance/CHECK sections had duplicate section numbers 13–15 after sections 17–18. They are now numbered 19–21, and TD-32M points to the corrected FK matrix at TD-32L §19.

### Phase 7 disposition of non-DDL/security gates

- TD-32D's offline credential-verifier cryptography, key custody, threat model, rotation and restore/compromise behavior remain a mandatory **pre-implementation security gate**. TD-32D explicitly keeps the verifier artifact outside the relational schema unless a separately reviewed design requires an opaque reference/version. This gate is not silently closed and does not justify inventing credential columns in Branch SQL.
- F-41-02 now has SQL Server 2025 transaction-contract evidence in PR #331 (111/111 Physical Schema tests), covering post-activation exactly-one, fail-closed bootstrap handling, rollback, concurrency and session continuity. The test fixture is not production Application code; production-service integration remains open.
- F-43-03 named CHECK evidence is complete at source/test coverage level (77/77 TD-32C identifiers); the 2026-12-15 PR strengthens NULL and 255 numeric boundaries. Aggregate transaction/concurrency rules are separate runtime gates and are not claimed as CHECK evidence.
- F-46-04, F-47-04, F-48-03 and F-51-04 remain Application/Worker persistence, transaction, concurrency, provider or retention runtime gates as recorded in their owning audit documents. They are not reported as completed SQL DDL tests.
- **Owner decision recorded (2026-12-13):** the project owner approved treating F-46-04, F-47-04, F-48-03 and F-51-04 as Application/Worker implementation-and-runtime-test gates for their owning implementation phases, not as blockers to the physical-schema review solely because they require runtime evidence. This is a classification decision only: none of the four findings is closed, their required persistence/transaction/concurrency/provider/retention tests remain mandatory, and their evidence must be recorded before the corresponding implementation gate is considered complete.
- The 97/97 SQL Server 2025 suite and successful CI prove only the isolated contracts included in that suite; they do not prove production DDL deployment, migration parity or whole-schema runtime behavior.

**Approval state:** This reconciliation pass does not sign on behalf of the project owner. Central and Branch final physical-schema approvals remain separately pending until the complete 226-table column/key/FK/index/CHECK/precision/rowversion/delete/projection review is accepted and the owner records both approvals. EF Core, DbContexts, DDL and migrations remain blocked.


## 7. Offline credential-verifier threat model proposal — 2026-12-13

A deployment-aware threat model and security decision proposal is recorded at `docs/technical-design/reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md` and linked from TD-32D §5. It defines the assets/trust boundaries, independent password-verifier derivation, signed and Branch/device-bound encrypted artifact, protected key custody, rotation/restore/compromise handling, clock/expiry rules and required negative/runtime tests. The proposal recommends Argon2id subject to current OWASP guidance and deployment benchmarking; it does not select an unreviewed package or claim a completed security test.

**Historical disposition at proposal submission (2026-12-13):** owner approval was pending at that time. This was superseded by the owner decision in §8 on 2026-12-15. The design-decision ambiguity is resolved; deployment-specific cryptographic/platform review, protected key custody/recovery evidence and required security/runtime tests remain open before implementation or Offline enablement. No credential schema, code, EF Core mapping, DDL or migration is authorized.


## 8. Owner decision — Offline credential-verifier security baseline approved — 2026-12-15

The project owner approved `docs/technical-design/reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md` as the security design baseline. Approved direction: independent Argon2id verifier (with any FIPS-driven alternative requiring a documented, separately reviewed exception), signed and Branch/device-bound encrypted artifact, unique credential salts/versions, protected per-Branch/device private-key custody, rotation/restore/compromise controls, strict 24-hour maximum and fail-closed clock rollback handling. No Central PasswordHash/SecurityStamp/tokens are replicated to Branch; no verifier schema columns/tables are approved. Exact parameters, cryptographic algorithms/library, OS keystore/TPM capability and recovery ceremony remain deployment-specific security review items. Required security/runtime tests remain outstanding. **Disposition:** owner design decision recorded; TD-32D Offline implementation/enablement gate remains OPEN. This does not change the finding count or authorize EF Core, DbContexts, DDL or migrations.


## 9. Phase 7 checkpoint — Procurement CHECK evidence reconciliation — 2026-12-15

The focused F-43-03 gap audit originally compared only five test files and therefore reported 24/77 names. The expanded recursive test-project reconciliation now finds all 77 unique TD-32C CHECK identifiers referenced across `ProcurementRowLocalCheckContractTests` (11), `ProcurementPayloadContractTests` (6), `ProcurementNumericCodeCheckContractTests` (22), `ProcurementReceiptRowCheckContractTests` (19, PR #327), `ProcurementRemainingRowCheckContractTests` (21, PR #328), and `SupplierReturnRowLocalChecksContractTests` (8). The union is 77/77; overlaps are not double-counted.

PR #330 corrected the two nullable `SupplierReturnTerms` numeric CHECK contracts so NULL is accepted, and added 255 as an invalid byte value for every numeric allowlist. The test sources assert exact names and enabled/trusted catalog metadata. The new Architecture guard asserts exact 77-name source/test-set equality; existing Architecture tests enforce TD-32C source-name coverage in TD-36/TD-37 and numeric predicate parity against TD-34 and the physical source. SQL Server 2025 CI passed 107/107 Physical Schema tests and Architecture passed 42/42.

F-43-03 is therefore evidence-complete for its named row-local CHECK scope, but no Finding is formally closed before the complete Central/Branch package and owner sign-off. F-41-02 has SQL transaction-contract evidence in PR #331; production Application-service integration remains open. The Offline verifier design baseline is owner-approved as recorded in §8; deployment-specific platform/cryptographic/key-custody review and required tests remain open.

## 10. F-41-02 transaction-contract evidence update — 2026-12-15

PR #331 adds four Branch access snapshot activation contract tests and passed SQL Server 2025 CI. Evidence details are recorded in `docs/evidence/phase-7-branch-access-snapshot-activation-evidence-2026-12-15.md`. The test-only transaction fixture verifies bootstrap-only zero-active state, exactly-one activation, monotonic/idempotent publication, serialized concurrency, rollback of the active pointer and session changes, session rebinding/revocation and deadline preservation, and default-deny behavior after permission removal.

CI results: Physical Schema 111/111; Architecture 42/42; Central SQL 2/2; Central Domain 68/68; Branch Domain 178/178; NuGet audit and .NET 10 build/test passed. This is isolated transaction-contract evidence, not production DDL deployment or Application-service integration. F-41-02 remains partial until the production service is implemented and tested against this contract.
## 11. Phase 7 source-reference audit and Pricing Snapshot physical mapping — 2026-12-15

A repository-wide automated consistency pass was run against all 228 named rows in the TD-13 table-to-source crosswalk and the cited TD-32A..TD-32M documents. The pass checked exact table-name presence in at least one cited physical-source document and resolved every cited TD-32 section number against the actual section headings.

- Found one physical mapping gap: `pricing.BranchPricingSnapshots` was cited to TD-32F §§1/8/13 but had no complete physical column definition in TD-32F. TD-19 §3.3 defined the seven-column contract, while the SQL Server lifecycle test fixture had drifted to `int` version numbers and `char(64)` hash storage and omitted `AppliedAtUtc` and `RowVersion`. TD-32F §15 now records the exact Branch-local mapping: Guid PK, bigint price/promotion versions, datetime2(3) AppliedAtUtc, binary(32) SHA-256 PayloadHash, IsActive and rowversion; no BranchId or Central FK is introduced because each Branch has its own database.
- The Branch pricing snapshot lifecycle test fixture has been aligned to bigint/binary(32)/datetime2(3)/rowversion. Its BranchId is explicitly a test-harness partition key only and is not part of the production table contract.
- Found one invalid crosswalk section pointer: `payments.PaymentMethods` cited TD-32H §2.3, which does not exist; its source is TD-32H §2.1. The crosswalk now points to the existing section.
- The crosswalk now cites TD-32F §15 for the complete BranchPricingSnapshots physical mapping.

**Evidence boundary:** this pass validates source navigation and resolves the identified mapping omission/reference defect. It does not constitute the required field-by-field review of every PK/FK/index/CHECK/type/precision/nullability/default/rowversion/delete/projection rule across all 226 physical tables, does not prove production DDL deployment, and does not issue owner approval. Central and Branch approvals remain pending; EF Core/DbContexts/DDL/Migrations remain blocked.

## 12. Phase 7 checkpoint after PR #333 merge — 2026-12-15

PR #333 was merged to master as commit `17fa00235f42cb0998c33cb38ffe15f8e3861fad` after all four required CI checks passed on head `3ee2a1d38fb84316c98405297021a4cb213db4ba`: .NET 10 build/tests, Architecture tests, SQL Server 2025 physical-schema integration tests, and NuGet license audit.

The merged change closes the previously identified BranchPricingSnapshots source-mapping omission and aligns its SQL Server contract fixture with TD-19 §3.3. It also adds the named positive-version CHECK to TD-36 and TD-37, resolving the Architecture source-registry failure. The crosswalk source-reference scan remains limited to table-name presence and cited-section navigation; it is not the 226-table field-level review.

**Current Phase 7 disposition:**
- Closed in this pass: the PR #333 CI failure; BranchPricingSnapshots TD-32F mapping/test drift; TD-36/TD-37 source-registry omission.
- Still required: field-by-field verification for all 226 physical tables (placement, columns/nullability, PK/alternate keys, ordered composite FKs, indexes, CHECK predicates, types/precision/defaults/rowversion, delete actions, source/projection identity and transaction/concurrency invariants); final cross-schema reconciliation of TD-32I/TD-32J/TD-32K and detailed review of TD-32L/TD-32M; deployment-specific cryptographic/platform/key-custody review and security/runtime tests before Offline verifier implementation or enablement; separate explicit Central and Branch physical-schema approvals.
- The four runtime findings F-46-04, F-47-04, F-48-03 and F-51-04 remain implementation-phase evidence gates under the recorded owner classification; they are not represented as closed by this schema review.

No final Central/Branch approval is inferred. EF Core configurations, DbContexts, production DDL and migrations remain blocked. The next Phase 7 work remains the complete table-by-table reconciliation and preparation of separate approval records; those records must not be signed or fabricated by automation.


## 13. TD-13 logical-source pointer reconciliation — 2026-12-15

A follow-up exact-name audit compared the logical-source column of the 228-row crosswalk with the cited TD-15..TD-23 documents. It found 39 rows whose table names were valid in TD-13 and had audit/physical sources, but were not literally present in the older detailed logical document section cited in the crosswalk. These were later inventory entries; the crosswalk's logical-source cell did not explicitly identify TD-13 as the table-name source.

The 39 affected rows now cite their exact TD-13 inventory section first, followed by the original detailed logical section as the related business-area source. This preserves the original thematic source while making the table-name provenance explicit. No table was added, removed, renamed or reclassified. The separately excluded `payments.RefundAttempts` and deferred non-physical `operations.PayrollTrackingRecords` dispositions remain unchanged.

**Validation:** all 228 unique crosswalk table names are present in TD-13 and TD-14; all 39 corrected table names are explicitly traceable to their TD-13 inventory section; the cited TD-32A..TD-32M physical source table names and section references remain valid. This is source-provenance/navigation reconciliation only, not the 226-table field-level approval review.


## 14. Reverse physical-name scan and intentional Identity exclusions — 2026-12-15

A reverse-name scan across TD-32A..TD-32M extracted 229 distinct schema-qualified candidate names. Five are explicitly documented as non-physical Identity tables in TD-32A §5: `auth.UserClaims`, `auth.UserLogins`, `auth.UserTokens`, `auth.RoleClaims`, and `auth.Roles`. The first four are intentionally omitted; `auth.Roles` is explicitly not created because `org.Roles` is the single approved role catalogue and is mapped to `IdentityRole<Guid>`. These are not missing TD-13 tables and must not be added to the physical inventory.

The remaining qualified names map to the existing TD-13 crosswalk entries or appear as source/relationship references. This reverse-name scan is a navigation/scope check only; it does not verify the field-level completeness of each table definition. No new table or entity is approved by this scan.


The same reverse scan found four crosswalk entries not defined in TD-32A..TD-32M because their authoritative physical design is intentionally maintained in TD-12 §3: `sync.OutboxMessages`, `sync.InboxMessages`, `sync.ProcessedOperations`, and `sync.SyncCheckpoints`. All four names are present in TD-12; this is an intentional source split, not a missing TD-32 definition. The 228-row crosswalk continues to identify their TD-12 source and Central/Branch placement.


## 15. Frozen remaining Phase 7 scope — 2026-12-15

The remaining Phase 7 scope is frozen to the four work items below. This section is authoritative together with `docs/roadmaps/ROADMAP-TO-API.md`; no additional tasks, entities, findings, or PRs are to be opened unless concrete evidence demonstrates a material schema contradiction that blocks Central or Branch approval.

1. **226-table field-level review:** reconcile each in-scope physical table against TD-13, TD-14, TD-32A..TD-32M and TD-12 where applicable. Record placement/schema, columns and SQL types, lengths, nullability/defaults/precision/rowversion, PK/alternate keys, ordered composite FKs, indexes/filters, CHECK predicates and TD-36/TD-37 parity, delete actions, ownership/source identity and Central/Branch projection boundaries. Record results in the existing crosswalk/reconciliation artifacts; do not create new tables or entities as a side effect.
2. **Final cross-schema reconciliation limited to TD-32I/J/K/L/M — complete (2026-12-17):** reconciled the reviewed authority, projection, relationship and named-CHECK contracts against TD-13/TD-14 and the logical sources. The comparison is recorded in §17 and TD-24 §§14.6–14.8; the TD-23/TD-32J maintenance CHECK summary was aligned to its SQL Server 2025 contract. No material cross-schema contradiction remains in this bounded reconciliation. This does not replace the independent 226-table field-level audit in item 1.
3. **Offline Credential Verifier deployment gate:** validate the already owner-approved design against the actual deployment platform, cryptographic library/parameters, OS keystore or TPM, key custody/rotation/recovery/compromise procedures, and required security/runtime tests. This is a deployment-readiness gate, not permission to redesign the approved baseline without evidence.
4. **Separate Central and Branch approval packages:** prepare one evidence-backed report per database, listing reviewed tables, resolved exceptions and remaining risks. The owner must explicitly approve each package; automation must not manufacture or imply approval.

**Explicitly out of Phase 7 scope:** F-46-04, F-47-04, F-48-03 and F-51-04 remain Application/Worker implementation evidence gates under the owner's recorded classification. The completed 228/228 name/source navigation audit, 39 TD-13 pointer corrections, five intentional Identity exclusions and four TD-12 sync-source mappings are not to be repeated absent contradictory evidence. No scope expansion, new entities, unrelated enhancements, EF Core configurations, DbContexts, production DDL or migrations are authorized in this phase. EF Core/DbContexts/DDL/Migrations remain blocked until the Central and Branch approvals and the subsequent Phase 8 Entity Coverage gate.

**Separate gate rule:** Phase 7 items 1, 2 and 4 form the **Central/Branch Schema Approval Gate**. It closes only after the 226-table field review is recorded, TD-32I..M reconciliation is resolved, the two evidence-backed packages are prepared, and the owner explicitly approves both databases. Closing this gate permits Phase 9 and Phase 10 work for local development and isolated SQL Server 2025 testing. Phase 7 item 3 is the separate **Production Security Readiness Gate**; it requires target-host, TPM/key-custody and Offline verifier evidence before production readiness or Offline enablement. The overall Phase 7 status remains Owner-skipped / Technically incomplete until that production gate is evidenced. Keep the work consolidated in one PR; fix CI findings within that PR rather than opening serial micro-PRs.

## 16. Owner-selected deployment platform — Windows Server 2025 — 2026-12-15

The owner selected **Windows Server 2025** as the target operating system for Central and Branch servers. TD-08 §15 and TD-32D §5.1 now record this decision. This resolves the OS-selection question within Phase 7 item 3; it does **not** close the Offline Credential Verifier deployment/security gate.

Still unverified and required before implementation or Offline enablement: actual hosting provider and host model; TPM 2.0 presence and availability (including virtual TPM/firmware support where applicable); protected Windows key-storage configuration; approved cryptographic library and exact parameters; per-Branch/device key custody, rotation, backup/recovery and compromise response; and required security/runtime test results. Do not assume TPM 2.0 exists merely because Windows Server 2025 is selected. If protected key storage cannot be evidenced, keep Offline verification disabled pending an explicitly reviewed and tested alternative.

No credential columns/tables, EF Core mappings, production DDL or migrations are authorized by this platform decision. The remaining Phase 7 scope remains the four frozen work items in §15.

## 17. Focused TD-32I..TD-32M authority and projection consistency pass — 2026-12-15

A bounded document-level pass was performed against the current branch versions of TD-13, TD-14, TD-16, TD-18, TD-22, TD-23, TD-32I, TD-32J, TD-32K, TD-32L and TD-32M. The pass focused on authority/placement, cross-database identity boundaries, and the specific later supplements that could supersede earlier logical mappings.

Verified in the reviewed sections:
- TD-32I preserves Central ownership of customer/order/loyalty/fulfillment decisions and confines Branch to assigned-order projections and local execution; cross-database GUIDs are correlations, not FKs. Its task-type, task-count, reservation expiry and transaction requirements remain Application/runtime gates where the database cannot express the invariant.
- TD-32J preserves Central approval/policy/reporting authority and Branch-originated operational execution facts; the exact confirmation-only MaintenanceWorkLogs projection remains explicitly bounded in §§14.1–14.2.
- TD-32K paired Arabic/English columns, lengths, nullability and logical typed-value grouping are consistent with the approved LocalizedString contract and TD-16 catalogue authority/projection model. Pair/typed-value CHECK declarations remain sourced from TD-32B; this pass did not substitute an EF Core materialization test or claim one.
- TD-32L/TD-32M retain Central stocktake/transfer governance and Branch physical stock authority. Receipt installments, batch/location snapshots, variance allocations, inventory movement provenance, conversion precision and projection identity are described as distinct source facts; cross-database references remain correlations and same-database composite FKs are used for local integrity.

**TD-32I..TD-32M cross-schema reconciliation completed on 2026-12-17:** the document-level comparison is recorded above and aligns with the owner-approved logical reconciliations in TD-24 §§14.6–14.8. It covers authority/projection, relationships and named CHECK declarations; it is not the separate 226-table field audit.

**Targeted source discrepancies corrected on 2026-12-17:** TD-23 §6.4, TD-32J §§12.1/14.1, TD-36 and TD-37 had retained an incomplete or one-way summary for `CK_MaintenanceWorkLogs_BranchConfirmation_Complete`. The SQL Server 2025 contract test and TD-32J §14.1 enforce both valid states: when the outcome is NULL, the three required evidence fields (employee, time and operation ID) are NULL; when an outcome is recorded, all three are non-NULL. `ConfirmationNotes` remains optional. TD-23, TD-32J §12.1, the index and source-manifest predicate now match that tested contract. In addition to the 17 previously corrected TD-32L/TD-32M citations, 58 stale line citations in the TD-36 TD-32C/G/H source extracts now point to current source lines. A full check of its 263 named-constraint source-line references found no remaining name or numeric-IN-list mismatches. The TD-37 manifest's `CK_InventoryBatches_BatchStatus_Code` reference pointed to the stocktake snapshot field instead of `InventoryBatches.BatchStatus`; that field reference is corrected. Five TD-32H manifest rows also cited a line containing the named constraint but the wrong Central/Branch numeric subset; the Central predicates and Branch refund subset now point to their matching source lines. A check of all 462 TD-37 rows found no remaining named-constraint or numeric-IN-list source mismatches. No schema shape or business behavior changed.
The focused verification `dotnet test tests/PhysicalSchema.SqlServer2025.IntegrationTests/PhysicalSchema.SqlServer2025.IntegrationTests.csproj -c Release --no-restore --filter FullyQualifiedName~BranchMaintenanceWorkLogProjectionContractTests --logger 'console;verbosity=minimal' --disable-build-servers -m:1` was rerun after aligning TD-23 with the tested TD-32J predicate and passed **1/1** against the isolated SQL Server 2025 test container.

No other material contradiction was established by this bounded authority/projection review. This is **not** the required exhaustive 226-table field-level verification: it does not certify every column/type/nullability/default, ordered FK, index/filter, CHECK predicate, precision/rowversion, delete action or SQL Server catalog contract. The exhaustive review and separate Central/Branch approval packages remain open. The Windows Server 2025 selection is recorded in §16; actual TPM/key-custody/security evidence remains open.

## 18. Phase 7 execution status and evidence acceptance protocol — 2026-12-15

This section makes the frozen four-item scope executable without treating inventory coverage or narrative consistency as physical-schema approval.

### Verified completion versus remaining work
- **Inventory/source navigation:** complete at 228/228 names in TD-13 and TD-14, with 39 source-pointer corrections and the documented Identity/sync exceptions. This is not a physical-field audit.
- **TD-32I..TD-32M reconciliation:** complete at the document-level authority/projection/relationship scope, based on §17 and TD-24 §§14.6–14.8. No material contradiction remains. It is separate from the still-open exhaustive per-table field audit.
- **Windows deployment baseline:** Windows Server 2025 selected and recorded in §16 and TD-08/TD-32D. This resolves OS selection only; it does not evidence an actual host, TPM 2.0, key store, cryptographic implementation, custody ceremony or runtime tests.
- **Physical table review:** 0 of 226 tables are certified as fully field-audited by the evidence recorded in this ledger. The crosswalk's `row-level final approval pending` label remains correct for every active physical table until the full checklist below is evidenced. This count is deliberately conservative; do not infer completion from nearby prose or grouped module documents.
- **Approval-package inventory prepared:** draft per-database registers are at `docs/technical-design/approval-packages/central-schema-approval-package.md` and `branch-schema-approval-package.md`. They contain 210 Central and 125 Branch table placements (109 shared between packages), with logical/physical sources and audit-batch links for every row. Eleven former `Same as parent` placement entries are now resolved explicitly from the corresponding parent placement in approved TD-13: ProductRequestLines, PurchaseRequestLines, PurchaseReceiptLines, SupplierReturnLines, InventoryMovementLines, InventoryDisposalRequestLines, InventoryDisposalLines, SalesReturnLines, RefundLines, RefundTenderAllocations and FailedDeliveryReturnLines. This closes their placement ambiguity only. Both packages remain Draft, owner decision Not yet approved, and all 226 field-level reviews remain open.

### Evidence gathered on 2026-12-17
- A source-structure scan confirmed 228 unique crosswalk rows (226 in-scope physical tables plus the two documented excluded/deferred rows). Each in-scope table has a table heading and at least one explicit column matrix in the TD-12/TD-15–TD-23/TD-32A–TD-32M source set. Across those sources, 268 column matrices and 2,710 column rows were found; every parsed row declares a SQL Server type, nullability and rule text. This confirms source-spec coverage only; it does not establish semantic agreement with TD-13/TD-14, validate defaults/precision/keys/indexes/FKs/CHECKs per table, or count as a Pass in the mandatory field audit.
- The final bounded reconciliation of TD-32I–TD-32M found 124 unique qualified table references, all present in TD-13 and TD-14. Its 160 unique named CHECK references appear in TD-36 and TD-37; all 159 TD-37 manifest rows for these supplements matched their cited source lines. It corrected 17 stale TD-36 citations, 58 additional stale TD-32C/G/H citations and one TD-37 field pointer, and aligned the TD-23 maintenance CHECK summary. The document-level reconciliation is complete; it does not count as a Pass in the 226-table field audit.
- The final bounded reconciliation of TD-32I–TD-32M found 124 unique qualified table references, all present in TD-13 and TD-14. Its 160 unique named CHECK references appear in TD-36 and TD-37; all 159 TD-37 manifest rows for these supplements matched their cited source lines. It corrected 17 stale TD-36 citations, 58 additional stale TD-32C/G/H citations and one TD-37 field pointer, and aligned the TD-23 maintenance CHECK summary. A broader source-pointer validation then checked all 263 TD-36 source-block references and all 462 TD-37 manifest rows, including numeric IN-list parity; it found and corrected five TD-32H subset pointers. The document-level reconciliation is complete; these checks do not count as a Pass in the 226-table field audit.
- `dotnet test tests/PhysicalSchema.SqlServer2025.IntegrationTests/PhysicalSchema.SqlServer2025.IntegrationTests.csproj -c Release --logger 'console;verbosity=minimal'` passed **111/111** against the existing SQL Server 2025 Docker test instance. The test fixture created and removed uniquely named isolated databases. The local SQL Server returned version `16.0.1000.6` and was rejected by the suite's SQL Server 2025 (`17.x`) guard, so it was not used for contract evidence.
- `dotnet build SupermarketSystem.sln -c Release --no-restore --disable-build-servers -m:1` succeeded with 0 errors and 10 existing xUnit analyzer warnings.
- The available local development OS is Windows 10 Pro. The owner confirmed the Windows Server 2025 target host is unavailable; no target-host TPM, key-store or Offline verifier runtime evidence was produced.
- These checks do not change the **0/226 fully field-audited** status or close the Offline deployment/security gate.
- The Central and Branch draft packages were generated from the corrected 226-row crosswalk; a placement-count check confirmed 210 Central rows, 125 Branch rows, 109 in both and no remaining row whose placement is inherited/unstated. This validates package partitioning only, not columns, keys, FKs, indexes, CHECKs or approval.
- The TD-51 batch retained stale text saying TD-10 owner approval was pending, despite the same document recording the owner's full approval in its disposition. The stale statement is now reconciled against TD-10, TD-11, TD-12 and TD-51 §4/§6. This closes that documentation inconsistency only; it does not close F-51-04's retention/purge runtime gate or the 226-table field audit.

### Mandatory per-table evidence record
For each of the 226 active physical tables, the reviewer must record a source-backed result for: (1) Central/Branch database and schema placement; (2) ownership versus projection and authoritative source; (3) every column in order, including SQL type, length, precision/scale, nullability, default, identity/computed and rowversion; (4) PK and alternate/unique keys; (5) each FK's ordered source/target column tuple and delete/update behavior; (6) each index's ordered keys, included columns, uniqueness and filter; (7) exact CHECK predicate and TD-36/TD-37 parity where applicable; (8) transaction/concurrency/lifecycle constraints and whether they are database-enforceable or explicitly Application/Worker gates; and (9) exact source document/section for each contract. Missing evidence is not Pass.

### Separate approval package requirements
- **Central package:** Central-owned and Central-projection tables only, with a row per physical table, detailed evidence references, unresolved exceptions, SQL Server 2025 validation references, and an explicit owner decision field.
- **Branch package:** Branch-owned and Branch-projection tables only, same schema-evidence depth and a separate explicit owner decision field. Production deployment/security assumptions belong to the separate Production Security Readiness Gate.
- Shared sync tables must be represented in each database package only where physically deployed; a cross-database correlation must never be reported as a physical FK.
- The owner approval fields remain **Not yet approved** until the owner explicitly approves each database package. No automated or agent-generated approval is valid.

### Current blockers and stop conditions
1. The 226-table field audit has not been completed; grouped design sections and exact-name matches do not prove all column/key/index/constraint contracts.
2. The actual Windows Server 2025 hosting environment is not specified or available for testing. TPM 2.0 and protected key storage are therefore unverified. This blocks the Production Security Readiness Gate; Offline verifier stays disabled until the real target or a formally equivalent test host proves the complete approved security baseline.
3. Central and Branch schema approval packages cannot be issued as final while any included physical table is Evidence Missing/Contradiction. They do not require production-host/TPM evidence.

Phase 9 and Phase 10 remain blocked until the Central/Branch Schema Approval Gate closes; after it closes, local EF Core/DbContext and isolated SQL Server 2025 migration work may proceed. Production DDL/deployment and Offline verifier implementation/enablement remain deferred until the owner requests production preparation and the Production Security Readiness Gate is evidenced. Continue within the frozen Phase 7 items; consolidate eventual changes into one PR and run the repository's required CI before requesting owner approval/merge.


## 19. Owner configuration decision — Offline verifier key references — 2026-12-15

The owner requested `appsettings.json` for Offline verifier key settings. The accepted safe interpretation is to place non-secret settings and opaque references there (key identifier/version, certificate thumbprint, certificate-store name/location, algorithm/profile identifiers and non-secret policy values), while the private/symmetric key material remains protected by the Windows Certificate Store and the dedicated least-privilege service identity. Prefer non-exportable TPM-backed key protection only after the target host proves support.

Raw private keys, symmetric master keys, passwords and raw secret bytes must never be stored in JSON configuration, source control, logs or ordinary backups. Missing/inaccessible keys fail closed; no plaintext-file or embedded-key fallback is allowed. Key rotation, revocation, backup/recovery custody and compromise procedures plus actual host/TPM, cryptographic-library/parameter and security/runtime evidence remain mandatory.

**Phase 7 impact:** this decision resolves only where non-secret key configuration and key references belong. It does not close the Offline deployment/security gate, authorize verifier implementation or enable Offline mode. The four frozen Phase 7 work items and all remaining blockers in §18 remain unchanged.


## 20. Owner-directed Phase 7 bypass and Phase 8 authorization — 2026-12-15

The owner explicitly directed the project to bypass Phase 7 as the current execution gate and proceed to Phase 8 (Domain Entity Coverage).

**Disposition:** Phase 7 is **Owner-skipped / Technically incomplete**, not completed or physically approved. The evidence status in §18 remains unchanged: the exhaustive field-level review is not evidenced for the 226 physical tables; the Windows Server 2025 target host, TPM/protected key storage and Offline verifier security/runtime evidence remain unverified; separate Central and Branch approval packages and explicit owner approvals have not been issued. Offline verification remains disabled.

**Authorized next work:** Phase 8 may begin against the existing Domain Model and approved logical/design sources. Its coverage matrix must classify each relevant physical table as Domain Entity, Child Entity, Association, Value Object representation, Projection/Read Model, or Persistence/Technical/Audit table, with a source reference and confidence/evidence status. Any classification or property mapping that depends on unverified Phase 7 physical details must be marked **Pending verification**; do not infer missing entities from table names alone or change approved business decisions.

**Disposition at that time:** Phase 9 EF Core Configurations/DbContexts, Phase 10 migrations, production DDL, and Offline verifier implementation/enablement were not authorized by the Phase 8 sequencing bypass. The owner-directed gate split in §25 supersedes this sequencing restriction only for local Phase 9/10 work after the Central/Branch Schema Approval Gate closes; it does not close Phase 7 overall or authorize production deployment or Offline enablement.

This entry records an execution-order exception only. It does not close, waive, or erase the Phase 7 evidence gaps and does not create new scope, tables, entities or findings.


## 21. Phase 8 Domain Entity Coverage baseline — 2026-12-16

Repository-backed baseline: `docs/evidence/phase-8-domain-entity-coverage-2026-12-16.md` records the complete TD-13 crosswalk (228 inventory entries; 226 active physical rows and two excluded/deferred entries) against the current Central/Branch Domain source tree. 33 active rows have a name-based match to a concrete Domain type; 137 active business aggregate candidates have no matching type. These counts are conservative navigation indicators, not semantic coverage certification. Technical/persistence, projection, association, child-entity and value-object/snapshot rows are classified separately; provisional decisions remain explicitly provisional.

Phase 8 is **assessment recorded / implementation incomplete**. Missing business concepts must be modeled by justified aggregates and owned child entities with invariant-focused tests; do not generate one class per table. Existing matches require semantic review. Any mapping depending on Phase 7 physical details remains Pending verification. This section does not alter Phase 7's Owner-skipped / Technically incomplete disposition and does not authorize EF Core, DbContexts, Configurations, production DDL or Migrations.

## 22. Phase 8 Domain boundary clarifications — 2026-12-16

The owner clarified two Domain ownership choices during Phase 8 completion:

- Central `Product` owns `ProductBarcodes`, `ProductUnitConversions` and `CompositeProductComponents` as child entities. Composite graph cycle validation remains an Application boundary check as specified by TD-16 §3.8.
- Central `Supplier` owns supplier/product terms, supplier product prices and supplier product identifiers as child records. Supplier quotations remain distinct from actual Branch inventory batch cost.
- Branch `InventoryBalance` remains an operational `AggregateRoot` to enforce batch/location quantity bucket invariants. It remains a derived current-state projection, not the historical ledger; Branch `InventoryMovements` remains the source of historical truth, and their writes are atomic as specified in TD-18 §4.2.

These clarifications record aggregate boundaries and do not approve the unaudited physical schema or authorize EF Core, DbContexts, production DDL or migrations.


## 23. Owner confirmation of Phase 7 disposition — 2026-12-17

The owner accepted the recommendation to keep Phase 7 **Owner-skipped / Technically incomplete** until its frozen evidence requirements can be completed. No exception has been approved to represent the phase as closed while the 226-table field audit, Windows Server 2025/TPM and Offline verifier security evidence, and separate Central/Branch approval packages remain incomplete.

The 0/226 audit status and all evidence gaps recorded in §18 remain unchanged. Offline verification remains disabled. This confirmation does not authorize Phase 9 EF Core/DbContexts, production DDL or migrations, and does not authorize new Phase 7 scope.


## 24. Owner direction: local development before production preparation — 2026-12-17

The owner set the current project goal to local development and testing. Production deployment preparation, including target-host, TPM/key-custody and production-readiness work, is deferred until the owner explicitly requests it. Windows Server 2025 is not a prerequisite for ordinary local development or the existing isolated SQL Server 2025 Docker contract tests.

This scope direction does not close Phase 7, certify the physical schema, or change the recorded Central/Branch approval requirements. It does not authorize EF Core/DbContexts or migrations while the roadmap's schema-approval gate remains open. Continue local work within already-authorized phases and their existing gates; revisit production preparation only on the owner's request.


## 25. Owner-directed split: schema approval and production readiness — 2026-12-17

The owner directed that the roadmap support local development and testing now, with production preparation deferred until requested. The Phase 7 gates are therefore separated:

- **Central/Branch Schema Approval Gate:** complete the 226-table audit, prepare separate schema packages, and obtain the owner's explicit approval of Central and Branch. TD-32I..TD-32M reconciliation was completed on 2026-12-17 (§17). This gate remains open today. Once closed, Phase 9 and Phase 10 may proceed locally using isolated SQL Server 2025 databases.
- **Production Security Readiness Gate:** validate the actual Windows Server 2025 host, TPM/protected key storage, key custody and Offline verifier security/runtime behavior. This gate is deferred until production preparation is requested. Offline verification remains disabled until it passes.

Phase 7 remains **Owner-skipped / Technically incomplete** until its production-security evidence is complete. This split does not waive the 226-table review, either database approval, the SQL schema-approval prerequisite for migrations, or any architecture rule. It does not authorize production DDL, production deployment or Offline verifier implementation/enablement.


## 26. Owner direction to finish the field audit — 2026-12-18

The owner explicitly directed completion of the 226-table field audit and preparation of the Central and Branch approval packages. The resulting audit and package approvals are recorded in §27; that later record supersedes the interim pending state here.


## 27. Field audit closure and owner approval for local Phase 9 — 2026-12-18

**Field audit result: 226/226 active physical tables reviewed at approved-definition level.** The audit used the TD-13 crosswalk, TD-14 relationship matrix, TD-12/TD-15–TD-23 logical column definitions, TD-32A–TD-32M physical specifications, TD-36/TD-37 CHECK registries and the TD-41–TD-51 batch dispositions. Detailed per-field source rows and table dispositions are recorded in `docs/technical-design/approval-packages/`.

- The field extractor recorded **2,806 unique source field rows** for all 226 tables, each with field name, SQL type, nullability, contract and exact source file/line. Central and Branch registers duplicate shared placements intentionally.
- All 226 tables have a documented `uniqueidentifier NOT NULL` primary-key field. No missing type/nullability/contract, duplicate field within a source matrix, invalid rowversion nullability or unexplained SQL type/nullability variance was found.
- The sole field declaration refinement is `procurement.Suppliers.SupplierCode`: TD-17 §3.1 gives `nvarchar(40)` and TD-32C §17.1 specifies `nvarchar(40) COLLATE Latin1_General_100_BIN2`. TD-32C §2 explicitly establishes exact case-sensitive uniqueness. Length, type family and nullability agree; this is a physical collation refinement, not a schema conflict.
- Central/Branch placement is explicit for all inventory rows (210 Central placements, 125 Branch placements, 109 in both). The eleven inherited child placements are resolved from their parent rows in TD-13 and recorded in the crosswalk.
- Key/FK/index/CHECK design dispositions are consolidated in §§2–5. All non-guardrail findings have a recorded disposition; owner-classified F-46-04, F-47-04, F-48-03 and F-51-04 remain runtime/operations gates, not missing physical field definitions. F-50-05 remains the PayrollTrackingRecords release exclusion.
- The previously validated 263 TD-36 source references and 462 TD-37 manifest rows have no remaining source-name, line or numeric-allowlist mismatch. SQL Server 2025 contract test evidence remains limited to the isolated contracts actually run; the schema approval does not claim deployed-catalog or runtime evidence for the separate gates.

**Owner approval:** Following the owner's explicit instruction “اعتمد وكمل تدقيق الحقول” and direction to proceed to Phase 9, both completed schema packages are approved on 2026-12-18 for local EF Core configuration and Central/Branch DbContext work:

- Central package: `docs/technical-design/approval-packages/central-schema-approval-package.md` — approved.
- Branch package: `docs/technical-design/approval-packages/branch-schema-approval-package.md` — approved.

**Gate disposition:** the Central/Branch Schema Approval Gate is **closed**. Phase 9 may proceed locally. Phase 10 migrations remain gated on Phase 9 verification and the separate migration authorization. Production DDL/deployment and Offline verifier implementation/enablement remain outside this approval; the Production Security Readiness Gate stays open and Offline verification stays disabled.

## 28. Local Phase 9 implementation start and verification — 2026-12-18

The owner directed resolving the Phase 9 start blocker and proceeding locally. The blocker was the still-open Central/Branch Schema Approval Gate; §27 records its closure and the owner approval that permits this work.

**Implemented in the current working tree:**

- Corrected the existing Central Product Catalog EF mappings to use the approved CHECK constraint names and `NO ACTION` FK behavior from TD-32B.
- Added `BranchDbContext` and Branch Infrastructure mappings for the Warehouse aggregate and its WarehouseLocation child, following TD-18 §§3.1–3.2 and TD-32E. The context sets `CreatedAtUtc` using the approved UTC clock abstraction.
- Updated `docs/roadmaps/ROADMAP-TO-API.md` with the local Phase 9 status and verification record.

**Verification observed:** `dotnet msbuild SupermarketSystem.sln -t:Build -p:Configuration=Release -nodeReuse:false -maxCpuCount:1 -v:minimal` succeeded for the full solution. `git diff --check` reported no whitespace errors. Tests were not run for this update.

**Status and limits:** Phase 9 is in progress, not complete. Remaining aggregate configurations and model-to-approved-schema verification are still required before closure. No migrations, production DDL, or production deployment were created or authorized. Phase 10 remains gated on Phase 9 verification and separate migration authorization; the Production Security Readiness Gate remains open.

## 29. Phase 9 initial persistence slice merged — 2026-12-18

PR [#339](https://github.com/hayajnehali/SupermarketSystem/pull/339) was merged to `master` at `fce437bb22fc99d953f8169f4eec0c559c7c8270` after the owner requested the merge.

**Final-head GitHub checks:** Build and test (.NET 10), Physical Schema SQL Server 2025 integration tests, Architecture tests, and NuGet direct/transitive license audit all completed successfully on head `a2976f03ad71bbc0599d1be99d8f5c75297d5657`. The local full Release suite passed 502/502 tests: Central Domain 142, Branch Domain 204, Architecture 43, Central SQL integration 2, and Physical Schema SQL Server 2025 integration 111. The local full Release solution build and `git diff --check` also succeeded.

This merge records **Phase 9 started**, not completed. It adds Branch `BranchDbContext` and Warehouse/WarehouseLocation mappings and aligns the existing Central Product Catalog mappings with TD-32B. Remaining EF configurations and approved-schema model verification are still required. The next Phase 9 work continues from the merged `master`; Phase 10 migrations and production DDL remain outside scope and require separate approval.

## 30. Phase 9 Branch persistence continuation — 2026-12-18

The local Phase 9 continuation adds Branch catalog projection mappings, InventoryBalance/InventoryBatch/InventoryMovement mappings, and PurchaseReceipt/PurchaseReceiptLine mappings. Receipt line persistence preserves the approved `(PurchaseReceiptLineId, ProductId, ProductUnitId)` alternate key and the local composite FK from InventoryBatch, including NO ACTION delete behavior. The Branch context exposes the operational aggregates and commits through the Branch Unit of Work contract; no repository commit boundary or aggregate ownership changed. No Domain classes or packages were added.

The Branch SQL Server 2025 physical-model test now asserts the receipt checks and verifies the three-column Batch-to-receipt-line FK in addition to the existing warehouse/inventory checks. The approved Brand description columns were missing from the Central Domain aggregate despite being present in the approved field register, so the aggregate now carries an optional localized description with its approved 500-character limit and active-state update rule; the EF mapping stores both columns. The new Domain behavior is covered by tests; no new Domain type was added.

Observed verification: full solution Release build succeeded; the targeted Branch persistence test passed 1/1; all 112 Physical Schema SQL Server 2025 tests passed on a subsequent isolated-suite run; the full solution test invocation observed Central Domain 145/145, Branch Domain 204/204, Architecture 43/43, and Central SQL integration 2/2 passing. That invocation had one SQL fixture cleanup timeout in Physical Schema; the affected 9-test class then passed 9/9 alone and the full physical suite passed 112/112. Existing xUnit2031/xUnit2029 analyzer warnings remain in tests. The first build attempt exposed and fixed an invalid EF `ToTable` check-constraint callback in the newly added catalog projection mapping.

Phase 9 remains in progress. This continuation covers only the persistence slices implemented so far; configurations for the remaining approved Central and Branch entities and full model-to-schema comparison are still pending. No migrations or production DDL were generated or applied.

## 31. Phase 9 mapped-field comparison — 2026-12-20

`PersistenceModelFieldParityTests` compares the columns, SQL types and nullability of the currently mapped Central and Branch tables against their approved field registers. It distinguishes the Branch authoritative inventory tables in TD-18 from their Central projections in TD-32L. The comparison identified nullable EF rowversion properties; the mappings now explicitly require them. The test passed locally. It checks mapped tables only: it does not establish coverage of all approved tables, keys, indexes or CHECK constraints. Phase 9 remains open pending the remaining mappings and full comparison.

## 32. Phase 9 catalog continuation — 2026-12-20

Central now maps product barcodes, unit conversions, composite components and attribute definitions. Branch maps the corresponding read-only catalog projections. The mappings preserve local foreign keys, approved checks, precision and filtered uniqueness. A SQL Server roundtrip test covers barcode and unit-conversion persistence.

Product media remains unmapped. The Domain `ProductMedia` records `DeactivatedAtUtc`, while TD-16 §3.10 and the approved field registers do not define that column. Persisting it would require a schema decision, and ignoring it would lose the recorded timestamp on reload. The owner must resolve this discrepancy before completing that mapping. Other approved entities and full model comparison also remain outstanding. Phase 9 stays open.

## 33. Product media timestamp decision — 2026-12-20

The owner approved retaining the physical schema and using the business audit history for media deactivation time where supported. TD-23 §§8.1–8.2 and TD-32J define an append-only AuditEntries record with EntityType, EntityId, ActionCode, OccurredAtUtc, actor and correlation, and optional AuditChangeDetails for changed fields. This supports recording the media identity and UTC deactivation time without a ProductMedia column.

Central and Branch media mappings now use the approved columns. `ProductMedia.DeactivatedAtUtc` is excluded from the media table. The application workflow that deactivates media must append the corresponding audit entry in the same unit of work using the domain timestamp and actor context. That workflow and audit persistence are not implemented in this Phase 9 change. The timestamp is not restored by loading the media row alone. The Phase 9 scope and other outstanding mappings remain open.

## 34. Phase 9 execution plan and typed attributes — 2026-12-20

The [execution plan](../roadmaps/PHASE-9-EXECUTION.md) records the approved placement baseline and ordered business mapping and verification work. The catalog now maps ProductAttributes in Central and its Branch projection. The Central value object remains immutable to callers and is materialized by EF; the attribute type is derived from the value. SQL Server roundtrip coverage includes text, number, boolean and date values. The remaining placements and complete key, index and constraint comparison remain open.

## 35. Phase 9 supplier and catalog mappings — 2026-12-20

Central now maps Supplier and its contacts, product terms, prices, identifiers and return terms. The supplier aggregate remains responsible for its children. The existing Central unit of work commits the staged changes. Product availability is mapped in Central and as a Branch projection. Central product requests, lines and decisions are also mapped.

The explicit table configurations cover 21 of 210 Central placements and 20 of 125 Branch placements. The remaining 294 placements are unconfigured. These counts do not establish full relational parity. The mapped-field test handles the documented SupplierCode collation refinement separately from the SQL store type.

The full Release build and full local suite passed with 510 tests: Branch Domain 204, Central Domain 145, Architecture 43, Central SQL 5 and Physical Schema SQL 113. Supplier roundtrip coverage includes all five child collections. No migration was created. Full key, index, constraint and relationship comparison remains pending.

The Branch request Domain records a draft creation timestamp, while the approved physical columns describe submitted requests without that timestamp. Persisting drafts without losing this value requires an approved disposition. The Central and Branch request correlation workflow also remains to be verified against the shared request and line identity requirement.

## 36. Phase 9 expense, cash and stock request mappings — 2026-12-20

Central now maps ExpenseCategory and CashDeposit with its lines. Branch maps ExpenseRequest and its documents, ExpenseExecution and StockIncreaseRequest. The existing unit of work remains the commit boundary. Currency is set to the approved JOD value for new Branch expense records. Cash deposit lines use the composite deposit/source-branch key.

The full Release build succeeded and `dotnet test SupermarketSystem.sln -c Release --no-restore` passed 512 tests. The SQL Server roundtrips cover Central expense categories and cash deposits, and Branch expense requests, documents and executions. The mapped-field comparison passed. Stock increase request relational references are covered by model construction and field comparison, with a dedicated SQL roundtrip still pending.

Explicit mappings cover 24 of 210 Central placements and 24 of 125 Branch placements. The remaining 287 placements and full relational comparison remain open. Central expense and stock projections, referenced cash-source projections, and reviewer metadata workflows remain pending. No migration or package was added.

## 37. Phase 9 Branch inventory quarantine and reservation mappings — 2026-12-21

Branch now maps `inventory.InventoryQuarantines`, `InventoryDisposalRequests`, `InventoryDisposalRequestLines`, `StockReservations` and `StockReservationAllocations` under `Inventory/Quarantines/Persistence` and `Inventory/Reservations/Persistence`. The configurations follow TD-18 §6.1/§6.2/§9.1/§9.2, TD-32E §7/§12/Appendix A/Appendix C and TD-32L §18: UUID v4 keys mapped without database generation, `tinyint` code columns with the approved `HasConversion`, `decimal(18,3)`/`decimal(18,6)` precision, `datetime2(3)` UTC timestamps, `rowversion` concurrency tokens, the approved `AK_StockReservations_Reservation_Product_Unit` alternate key, the two approved unique order-line/idempotency indexes, the exact allocation helper-tuple composite foreign keys, and explicit `DeleteBehavior.NoAction` on every enumerated relationship. The unit of work and the Domain aggregates are unchanged; no Domain type was added or modified in this batch.

Verification executed locally on the SQL Server 2025 container documented in `docs/evidence/phase-6-sqlserver-2025-evidence.md`:

- `dotnet build SupermarketSystem.sln -c Release` — succeeded, 0 errors.
- `dotnet test -c Release SupermarketSystem.sln --no-build` — 514/514 passed: Central Domain 145, Branch Domain 204, Architecture 43, Central SQL integration 6, Physical Schema SQL Server 2025 116 (114 pre-existing + 2 new).
- `BranchInventoryQuarantineAndReservationSqlServerTests` creates the five tables, finds exactly the twelve approved CHECK names, confirms `AK_StockReservations_Reservation_Product_Unit` and exactly thirteen local foreign keys all on `ON DELETE NO ACTION`, and proves SQL error 547 for an out-of-range quarantine status, a zero quarantine quantity, a zero disposal-request quantity, an inconsistent base-unit conversion and deleting a batch referenced by a quarantine. It roundtrips a quarantine with its disposal-request line and an accepted reservation with one exact batch allocation, asserting the stored helper `ProductId`/`ProductUnitId` allocation tuple, and proves SQL error 2601 for a duplicate `(OnlineOrderReservationId, OnlineOrderLineId)` reservation.
- `PersistenceModelFieldParityTests` passed with the five tables included, so their mapped columns, SQL store types and nullability match the approved Branch register.

Explicit mappings now cover 24 of 210 Central placements and 29 of 125 Branch placements; 282 placements remain unconfigured. Within Branch inventory, `InventoryDisposals`, `InventoryDisposalLines`, `StocktakeLocks`, `StocktakeFreezeAcknowledgements`, `StockTransferReceiptLines`, `StockTransferBranchEvents`, `ReorderPolicies` and `ExpiryAlertPolicies` are still unmapped; the disposal execution pair needs an approved disposition because the Branch Domain `InventoryDisposalLine` does not yet carry the required `InventoryDisposalRequestLineId` and `InventoryDisposalDecisionLineId` references. Full key, index, CHECK and relationship comparison against both registers, and all remaining modules, stay open. No migration, production DDL, package or architecture change was introduced.

## 38. Phase 9 Branch stocktake lock mapping — 2026-12-21

Branch now maps `inventory.StocktakeLocks` under `Inventory/Stocktakes/Persistence/StocktakeLockConfiguration`. The configuration follows TD-18 §7.5, TD-32E §5 and the approved Branch register: the UUID v4 primary key `StocktakeLockId` is mapped without database generation, `LockedAtUtc` and `ReleasedAtUtc` use `datetime2(3)`, `RowVersion` is an EF `rowversion` concurrency token, and `ProductId` is the single required local `NO ACTION` foreign key to the `catalog.Products` projection. `StocktakeId` and `StocktakeScopeLineId` stay Central correlation GUIDs and `WarehouseLocationId` stays a nullable correlation without a foreign key, exactly as the register and the TD-32E foreign-key matrix state. No CHECK constraint and no non-primary unique index is approved for this table, so none is configured. The `IsActive` Domain projection is not persisted. No Domain type was added or modified in this batch.

Verification executed locally on the SQL Server 2025 container documented in `docs/evidence/phase-6-sqlserver-2025-evidence.md`:

- `dotnet build SupermarketSystem.sln -c Release` — succeeded, 0 errors.
- `dotnet test -c Release SupermarketSystem.sln --no-build` — 516/516 passed: Central Domain 145, Branch Domain 204, Architecture 43, Central SQL integration 6, Physical Schema SQL Server 2025 118 (116 pre-existing + 2 new).
- `BranchStocktakeLockSqlServerTests` creates the table, asserts exactly the eight approved columns with their SQL Server types and nullability, `PK_StocktakeLocks`, exactly one foreign key `FK_StocktakeLocks_Products_ProductId` on `ON DELETE NO ACTION` to `catalog.Products`, zero CHECK constraints and no unique index besides the primary key. It roundtrips a lock created through the Domain factory and released later, proves the `rowversion` value changes on release, and proves SQL error 547 for inserting a lock that references an unknown product and for deleting a product referenced by a lock.
- `PersistenceModelFieldParityTests` passed with the table included, so its mapped columns, SQL store types and nullability match the approved Branch register.

Explicit mappings now cover 24 of 210 Central placements and 30 of 125 Branch placements; 281 placements remain unconfigured. The seven remaining Branch inventory placements all need an approved disposition before mapping: `InventoryDisposals`/`InventoryDisposalLines` lack the Domain `InventoryDisposalRequestLineId`/`InventoryDisposalDecisionLineId` references; `StockTransferReceiptLines` lacks Domain `ProductId`/`ProductUnitId` columns and its approved register rows are split between the §5.1 Branch source table and the §5.2 Central synchronized projection under one table name, which the mapped-field gate cannot currently separate; `StockTransferBranchEvents` has a Domain `StockTransferBranchEventType` enum with five values while the approved TD-34 family and both `CK_StockTransferBranchEvents_*_EventType_Code` constraints allow `IN (1,2,3)`; `ReorderPolicies` and `ExpiryAlertPolicies` have no Domain type in either host; and `StocktakeFreezeAcknowledgements` is a Central table whose `org.Branches` principal is not mapped yet. Full key, index, CHECK and relationship comparison against both registers, and all remaining modules, stay open. No migration, production DDL, package or architecture change was introduced.
