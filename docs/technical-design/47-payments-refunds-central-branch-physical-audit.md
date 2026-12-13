# TD-47 — Payments and Refunds Central/Branch Physical Audit (Batch 7)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #265 merge (`bf2ed776e809c9b9bcf36468ce2f3f2f19f21cdf`)  
**Scope:** TD-13 §3.7 Payments/Refunds; TD-14 §7–§8 relationships; TD-21 logical specifications; TD-32H physical rules, FK/delete inventory and code constraints; related POS tender and cash-drawer relationships in TD-32G.  
**Status:** Source crosswalk and targeted physical-integrity review completed; all seven findings (F-47-01..07) carry recorded physical decisions, six with SQL Server 2025 contract evidence recorded (2026-12-08) and F-47-04 by reference; remaining items are runtime gates. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the Payments/Refunds candidate inventory against logical and physical sources, distinguishes Central online-payment authority from Branch POS cash/tender execution, and reviews provider account/configuration scopes, webhook idempotency, refund source identity, method references, cash execution, reconciliation links and release exclusions.

A documented physical rule is not proof of deployed SQL behavior. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 16 Payments/Refunds candidate entries have an identifiable logical source. Fifteen are part of the first-release physical scope; `payments.RefundAttempts` remains an explicitly excluded proposal and must not become an initial-release table or migration. The newly approved `payments.RefundTenderAllocations` logical model is included in the release scope; its physical FK/projection details remain gated by F-47-02.

| # | Table | Logical source | Physical source / scope |
|---:|---|---|---|
| 1 | `payments.PaymentProviders` | TD-21 §3.1 | TD-32H §§2.1, 11, 13 |
| 2 | `payments.PaymentProviderAccounts` | TD-21 §3.1.1 | TD-32H §§2.1, 11, 13 |
| 3 | `payments.PaymentProviderConfigurations` | TD-21 §3.2 | TD-32H §§2.2, 11, 13 |
| 4 | `payments.PaymentMethods` | TD-21 §3.3 | TD-32H §§2.3, 11, 13, 16 |
| 5 | `payments.PaymentTransactions` | TD-21 §4.1 | TD-32H §§2.2, 4, 12, 13, 16 |
| 6 | `payments.PaymentAttempts` | TD-21 §4.2 | TD-32H §§2.2, 3, 11, 13 |
| 7 | `payments.PaymentProviderEvents` | TD-21 §4.3 | TD-32H §§2.1, 3, 11, 13, 16 |
| 8 | `payments.Refunds` | TD-21 §5.1 | TD-32H §§5, 6, 13, 16 |
| 9 | `payments.RefundLines` | TD-21 §5.2 | TD-32H §§8, 15.1, 16 |
| 10 | `payments.RefundTenderAllocations` | TD-21 §5.2A | TD-32H §17.3; Central composite and Branch local FK mappings specified |
| 11 | `payments.RefundAttempts` | TD-21 §5.3 proposal | TD-32H §15.2 — explicitly excluded from first-release physical schema |
| 12 | `payments.RefundMethodExceptionRequests` | TD-21 §5.4 | TD-32H §§9, 13, 16; physical method-column adjustment pending |
| 13 | `payments.RefundMethodExceptionDecisions` | TD-21 §5.4 | TD-32H §§9, 13, 16 |
| 14 | `payments.RefundExecutions` | TD-21 §5.5 | TD-32H §§10, 13, 16; TD-32G §18 |
| 15 | `payments.PaymentReconciliations` | TD-21 §6.1 | TD-32H §§7, 11, 16 |
| 16 | `payments.PaymentReconciliationLines` | TD-21 §6.2 | TD-32H §§7, 16 |

**Crosswalk result:** 16/16 candidate entries have identifiable logical sources. Fifteen tables are in the first-release physical scope and now have physical specifications; `RefundAttempts` remains proposal-only and excluded. `RefundTenderAllocations` physical columns and source/projection keys are specified in TD-32H §17.3.

## 3. Reconciliations confirmed

1. **POS vs online authority:** Branch owns independent POS tender results and cash refund execution. Central owns online provider attempts, provider events, online refund approval and provider settlement reconciliation.
2. **Payment method configuration:** PaymentMethods is Central-managed and has an approved Branch configuration projection. Branch POS records the observed terminal result; it does not call the online provider adapter or create PaymentAttempts.
3. **Provider account isolation:** PaymentProviderAccounts scopes configuration versions, webhook event IDs, idempotency keys and external references. Provider secrets are represented only by protected secret references, never plaintext.
4. **Webhook safety:** PaymentProviderEvents is durable and account-scoped. Provider signature/authenticity and account/amount/currency/reference checks precede transaction-state mutation. Event replay is idempotent.
5. **Payment state:** PaymentTransactions is channel-specific; PaymentAttempts are Central online-only. A provider callback cannot independently mark an order paid until the corresponding attempt/transaction is verified and committed.
6. **Refund policy:** Refund payout is cash-only. No provider refund API, card reversal or customer credit balance is introduced. Refunds and RefundLines preserve source payment/sale identity and immutable refund amounts.
7. **Method exception:** A refund through a method different from the original requires a Branch-origin request and Central decision. Approval/rejection is a separate decision record; approval alone does not execute the cash handover.
8. **Cash execution:** RefundExecutions is a Branch immutable cash-handover record tied to a local CashDrawerTransaction. Online Central RefundId/command references remain correlation identities when the authoritative Refund row is Central-only.
9. **Reconciliation:** PaymentReconciliations is Central-only and scoped to one provider account/settlement. PaymentReconciliationLines preserve matched, mismatched and unresolved provider references; unmatched provider events remain durable.
10. **Delete behavior:** TD-32H §16 defines local NO ACTION relationships and correlation-only identities. No cross-database FK is introduced.
11. **Release exclusion:** RefundAttempts is a candidate/proposal only; TD-32H §15.2 excludes it from the first-release physical schema. It remains outside initial EF entities, DbContext mappings, DDL and migrations.

## 4. Findings requiring resolution

### F-47-01 — PaymentMethod local FK parity — SQL Server 2025-verified (2026-12-08)

**Severity:** High — tender/refund configuration referential-integrity ambiguity.

TD-13 §3.7 defines PaymentMethods as Central-managed with an approved Branch configuration projection. The original audit identified missing local FK tuples for payment and refund method columns in TD-32H §16.3 and TD-32G §18.2; the disposition below supersedes that initial finding and records the exact Central/Branch targets.

**Disposition — design reconciled with F-47-04 logical supersession (2026-12-05):** TD-32H §16.1–§16.2 and TD-32G §18.1–§18.2 enumerate the local PaymentMethod relationships. Central `PaymentTransactions.PaymentMethodId`, Central `Refunds.RefundPaymentMethodId` (online authority and synchronized POS refund history), the Central review copy's `RefundMethodExceptionRequests.RequestedRefundMethodId` and nullable `RefundMethodExceptionDecisions.ApprovedRefundMethodId` reference Central `payments.PaymentMethods(PaymentMethodId)` with NO ACTION. Branch POS `PaymentTransactions.PaymentMethodId`, POS-owned `Refunds.RefundPaymentMethodId`, Branch-origin `RefundMethodExceptionRequests.RequestedRefundMethodId` and `SalePaymentAllocations.PaymentMethodId` reference the approved Branch `payments.PaymentMethods(PaymentMethodId)` projection with NO ACTION. Original tender methods are derived from each original PaymentTransactions row through `RefundTenderAllocations`; the former singular `Refunds.OriginalPaymentMethodId` and `RefundMethodExceptionRequests.OriginalPaymentMethodId` are removed from the logical model by F-47-04 and their obsolete physical FK entries have now been removed from TD-32H/TD-32G. The Central synchronized `SalePaymentAllocations` history copy uses the corresponding Central-local FK to Central `PaymentMethods`. All retained method FKs use the existing stable `PaymentMethodId`; no cross-database FK is added. Branch `PaymentMethods.PaymentProviderAccountId` remains a Central GUID correlation only.

**SQL Server 2025 evidence (2026-12-08):** `PaymentMethodFkMatrixTests` proves the full matrix against real SQL Server 2025 (17.x). `Central_Payment_Method_Fk_Matrix_Accepts_Real_Methods_And_Rejects_Unknown_Or_Deleted_Ones` inserts every Central consumer (`PaymentTransactions`, `Refunds`, `RefundMethodExceptionRequests`, nullable `RefundMethodExceptionDecisions.ApprovedRefundMethodId`, and the composite `sales.SalePaymentAllocations(SourceBranchId, PaymentTransactionId)`) with a real method, rejects each unknown method with error 547, rejects an allocation whose `SourceBranchId` does not match the transaction's alternate key, and blocks NO ACTION deletion of a referenced method. `Central_Refund_Exception_Decision_Is_Unique_Per_Request_And_References_Its_Request` proves exactly-one-decision-per-request (2627), unknown-request rejection (547) and delete protection. `Branch_Payment_Method_Fk_Matrix_Is_Branch_Local_Without_Provider_Account_Or_Decision_Table` proves the Branch-local matrix (transactions, refunds, requests and `SalePaymentAllocations`), then asserts from `sys.foreign_keys` that Branch `PaymentMethods` carries no FK at all, that no `payments.PaymentProviderAccounts` table exists in Branch, and that `payments.RefundMethodExceptionDecisions` is absent because the decision is Central-authoritative. Contract DDL tests only; no production migration claimed.

### F-47-02 — Payment and refund source IDs need a complete typed relationship contract

**Severity:** High — financial source lineage and audit ambiguity.

The source review confirms that this is not one generic FK problem. The same physical columns carry different source authorities by database and `SourceType`; Central also stores immutable Branch-origin POS projections whose source GUIDs must never be confused with Central-generated projection PKs.

**Source targets identified; physical enforcement still requires reconciliation:**

| Record / database | SourceType | Authoritative source target | Required integrity boundary |
|---|---|---|---|
| Branch `PaymentTransactions` | POSInvoice=1 | Branch `sales.SalesInvoices.SalesInvoiceId` | Required local NO ACTION FK from `SourceTransactionId`; source target is the original invoice GUID. |
| Central online `PaymentTransactions` | OnlineOrder=2 | Central `online.Orders.OrderId` | Typed source validation in the Central payment transaction; require exact OrderId and BranchId match. No generic FK is added to the polymorphic SourceTransactionId column. |
| Central synchronized POS `PaymentTransactions` | POSInvoice=1 | Central `sales.SalesInvoices` projection | Typed synchronization validation requires `(SourceBranchId, SourceTransactionId)` to resolve to the same-Branch invoice projection. The transaction row's own identity is `(SourceBranchId, SourceRecordId)` per TD-32H §17.1. |
| Branch POS `SalePaymentAllocations` | — | Branch `PaymentTransactions` | Existing required local `PaymentTransactionId` FK, including cash tenders. |
| Central synchronized POS `SalePaymentAllocations` | — | Central synchronized POS `PaymentTransactions` | Required composite Central-local NO ACTION FK `(SourceBranchId, PaymentTransactionId)` → `(SourceBranchId, SourceRecordId)` using `AK_PaymentTransactions_SourceBranch_SourceRecord`; never target a Central-generated PK or another Branch's transaction. |
| Branch POS `Refunds` | POSReturn=1 | Branch `sales.SalesReturns.SalesReturnId` | Typed source validation inside the refund transaction; verify the return header, line ownership and eligible amount. The source GUID remains typed because Refunds.SourceType also supports invoice cancellation. |
| Central synchronized POS `Refunds` | POSReturn=1 | Central `sales.SalesReturns` projection | Typed synchronization validation requires the exact `(SourceBranchId, SourceTransactionId)` POS return projection; do not create one polymorphic FK for all Refunds.SourceType values. |
| Branch / Central `Refunds` | PaidInvoiceCancellation=3 | POS invoice source | Typed validation resolves the Branch invoice / same-Branch Central invoice projection and requires the approved InvoiceCancellationRequest/Decision workflow. RefundLines resolve only to lines of that exact invoice. |
| Central `Refunds` | OnlineOrderReturn=2 | **No approved OrderReturns / OrderReturnLines source aggregate exists in TD-13/TD-22.** | Reserved and rejected in the first-release `CK_Refunds_SourceType_Code`; future activation requires a separate owner-approved source model. Do not map it to `online.Orders`, `OrderCancellationRequests` or POS `SalesReturns`. |
| Central `Refunds` | OnlineOrderCancellation=4 | Central `online.Orders.OrderId` plus approved `OrderCancellationRequests` / `OrderCancellationDecisions` | Supported; typed validation requires exact OrderId, BranchId, approved cancellation decision and approved `OrderCancellationDecisionLines`; RefundLines resolve only to the corresponding `online.OrderLines`. Central owns Refund and tender allocations; Branch performs approved cash handover/execution. |

The following boundaries are also confirmed:

1. `RefundLines.RefundId` is specified as a required same-database FK to its owning Refunds aggregate; retain NO ACTION.
2. `RefundLines.SourceLineId` is polymorphic under the parent Refund.SourceType, not a universal FK. POSReturn lines resolve against Branch `sales.SalesReturnLines` and their same-Branch Central projections; PaidInvoiceCancellation lines resolve against `sales.SalesInvoiceLines` belonging to the exact invoice and approved cancellation workflow; OnlineOrderCancellation lines resolve against `online.OrderLines` and must be included in the approved `OrderCancellationDecisionLines`. OnlineOrderReturn lines remain unavailable because no approved OrderReturnLines source model exists.
3. Original tender identity is owned by `RefundTenderAllocations.OriginalPaymentTransactionId`. Branch uses a required local FK. Central uses the Branch-scoped alternate key `(SourceBranchId, SourceRecordId)` for both Central authority and synchronized POS history; see TD-32H §17.3. Do not target a Central-generated PK or another Branch's transaction for a POS source GUID.
4. `RefundMethodExceptionRequests.RefundId`, Central decision IDs and `RefundExecutions.RefundId` retain the channel-specific local-FK versus correlation behavior already defined in TD-32H §16.2. No cross-database FK is permitted.
5. Payment transaction source typing and refund source typing are separate catalogues. TD-32H §14's Central/Branch PaymentTransaction enum subsets remain unchanged; RefundExecutions.SourceType remains distinct from Refunds.SourceType.

**Resolved first-release design decisions:**

1. Central POS transaction and SalePaymentAllocation source identity/FK shapes are specified in TD-32H §17.1–§17.2 and TD-32G §19.
2. Branch RefundTenderAllocations uses required local RefundId and PaymentTransactionId FKs; Central uses Branch-scoped composite FKs to Refunds and PaymentTransactions as defined in TD-32H §17.3.
3. POSReturn, PaidInvoiceCancellation and OnlineOrderCancellation use explicit typed source validation, including source Branch and same-source-line checks. OnlineOrderCancellation uses the existing Central OrderCancellationRequests/Decisions workflow. The single polymorphic SourceTransactionId / SourceLineId columns are not assigned invalid universal FKs.
4. `OnlineOrderReturn=2` is reserved and rejected in the first release because no approved OrderReturns / OrderReturnLines source model exists. Future activation requires a separate owner-approved source aggregate.
5. The obsolete singular OriginalPaymentTransactionId / OriginalPaymentMethodId physical FK assumptions are removed; tender identity is represented only by RefundTenderAllocations.

**F-47-04 dependency:** the approved `RefundTenderAllocations` logical model owns per-tender source identity, and its Branch/Central physical mapping is now specified in TD-32H §17.3. Do not treat `RefundLines` as tender allocations.

**Disposition:** Payment/refund source identity design is reconciled for the supported first-release POS, paid-invoice-cancellation and online-order-cancellation paths. Central source identity and tender-allocation FKs are specified in TD-32H §17 and TD-32G §19; typed polymorphic source IDs remain transactionally validated. **OnlineOrderReturn is explicitly deferred** and rejected by the first-release CHECK because no approved OrderReturns source model exists.

**SQL Server 2025 evidence (2026-12-08):** PR #286 `CentralPaymentTenderAndReconciliationFkTests.Refund_Tender_Allocation_Must_Reference_Exact_Branch_Scoped_Refund_And_Tender` proves the Branch-scoped composite refund-tender FKs `(SourceBranchId, RefundId)` and `(SourceBranchId, OriginalPaymentTransactionId)` with same-Branch acceptance, wrong-Branch and missing-parent rejection, and NO ACTION delete protection. `PaymentMethodFkMatrixTests` proves the Central `sales.SalePaymentAllocations(SourceBranchId, PaymentTransactionId)` → `payments.PaymentTransactions(SourceBranchId, SourceRecordId)` composite FK including wrong-Branch rejection. `BranchAndCentralRefundRelationshipFkTests.Branch_Refund_Relationship_Fks_Accept_Real_Parents_And_Reject_Unknown_Or_Deleted_Ones` proves the required Branch `PaymentTransactions.SourceTransactionId` → `sales.SalesInvoices.SalesInvoiceId` local NO ACTION FK, the `RefundLines.RefundId` FK, both Branch tender-allocation FKs with unknown-parent rejection, the `(RefundId, OriginalPaymentTransactionId)` uniqueness (2627), and blocked deletes of the invoice, refund and cash-drawer event. `BranchAndCentralRefundRelationshipFkTests.Central_Refund_Source_Identity_Ak_And_RefundLines_Composite_Fk_Are_Enforced` proves `AK_Refunds_SourceBranch_SourceRecord` (2627) and the Central `RefundLines(SourceBranchId, RefundId)` composite FK with wrong-Branch and missing-parent rejection. The typed polymorphic `SourceTransactionId` / `SourceLineId` source checks remain Application-transaction validation by approved design — no universal FK is permitted — and are therefore not physical-schema gaps. This is contract-DDL evidence only and does not by itself grant final whole-schema physical approval.

### F-47-03 — PaymentReconciliationLines.PaymentTransactionId — design reconciled (2026-12-05)

**Severity:** Medium — reconciliation integrity.

**Disposition — design reconciled (2026-12-05):** PaymentReconciliationLines belongs to the Central provider-settlement workflow. A non-NULL PaymentTransactionId therefore identifies only a Central-owned online PaymentTransactions row matched to that provider settlement line. TD-32H §16.1 now defines a nullable Central-local NO ACTION FK to PaymentTransactions(PaymentTransactionId); unmatched, missing-in-system or otherwise unresolved provider rows retain NULL and preserve ProviderTransactionReference as the external reconciliation evidence. No Branch POS payment projection or cross-database source GUID is a valid target for this field. TD-14 §8 records the optional transaction-to-reconciliation-line relationship. No column, table, index or code value is added or changed.

**SQL Server 2025 evidence (2026-12-08):** PR #286 `CentralPaymentTenderAndReconciliationFkTests.Reconciliation_Line_May_Be_Unmatched_Or_Reference_Only_A_Central_Payment` proves that an unmatched settlement line keeps `PaymentTransactionId` NULL, that a real Central payment transaction is accepted, that an unknown transaction is rejected with error 547, and that NO ACTION blocks deletion of the referenced transaction. Contract DDL tests only; final Central/Branch physical-schema approval remains a separate gate.

### F-47-04 — Split-tender refund allocation model approved and physically mapped (owner decision `203e5bb`, 2026-12-05)

**Severity:** High — refund cap, allocation and cash-payout correctness.

**Owner disposition — approved (2026-12-05, commit `203e5bb`):** adopt one Refund aggregate with a required child `payments.RefundTenderAllocations` row for every original successful tender participating in the refund. Do not create one Refund aggregate per tender. This preserves one customer-facing refund operation, one cash-drawer payout, one idempotency identity and one Central approval workflow while enforcing a separate cumulative cap for each original tender.

TD-21 §5.1/§5.2A now removes the singular `Refunds.OriginalPaymentTransactionId` and `Refunds.OriginalPaymentMethodId`; original tender identity is represented by allocation rows and original method is derived from each referenced PaymentTransaction. The same single-method assumption is removed from RefundMethodExceptionRequests: one request covers the Refund aggregate and Central approval is required when any allocation is an electronic tender. `RefundLines` remain source-line allocations and are never used as tender allocations.

The approved allocation contract requires:
1. One allocation per original successful PaymentTransaction per Refund; uniqueness is based on the stable source-tender identity tuple, with physical Central Branch-scoped key columns resolved under F-47-02.
2. The sum of allocations equals RefundAmount exactly; the aggregate currency must match every source tender currency.
3. Proportional allocation by original successful tender amounts, using currency precision and deterministic residual distribution in stable order by (SourceBranchId where applicable, OriginalPaymentTransactionId); never exceed a tender's remaining refundable cap.
4. Transaction-safe aggregate and per-tender cap checks across concurrent partial refunds; refund, allocation rows, approval state and cash payout must preserve their existing atomic/idempotent boundaries.
5. Local FK where the original tender is in the same database; Central synchronized POS tender identity must use the exact Branch-scoped projection key resolved under F-47-02. No cross-database FK.

TD-13, TD-14 and TD-21 record the approved logical model. The physical mapping is now specified and no longer gated by F-47-02: TD-32H §17.3 defines the Central `Refunds` / `RefundLines` / `RefundTenderAllocations` Branch-scoped identity columns, `AK_Refunds_SourceBranch_SourceRecord` and the composite tender-allocation FKs, and TD-32G §19 defines the two required Branch-local `RefundTenderAllocations` FKs (`RefundId` and `OriginalPaymentTransactionId`). SQL Server 2025 evidence for those keys is recorded under F-47-02 above. This section records an owner decision (commit `203e5bb`, 2026-12-05); it is not final whole-schema physical approval.

**Owner classification recorded (2026-12-13):** F-47-04's remaining per-tender cap arithmetic, aggregate allocation equality and atomic concurrency proof are Application/transaction implementation gates, not missing physical-schema shape. They remain mandatory and F-47-04 is not marked closed until runtime evidence is recorded.


### F-47-05 — Central and Branch payment actor identity matrix reconciled

**Severity:** Medium — actor attribution and authorization audit integrity.

TD-21 and TD-32H §17.5 now define an authority-specific actor contract without a generic ActorKind column:

- Central human-user actors `PaymentProviders.CreatedByUserId`, `PaymentReconciliations.ReviewedByUserId`, `RefundMethodExceptionDecisions.DecidedByUserId` and Central-owned `Refunds.RequestedByUserId` reference Central `auth.Users(UserId)` with NO ACTION.
- Branch EmployeeId actors `PaymentTransactions.ConfirmedByEmployeeId`, POS `Refunds.RequestedByEmployeeId`, `RefundMethodExceptionRequests.RequestedByEmployeeId` and `RefundExecutions.ExecutedByEmployeeId` are validated against the authenticated `org.BranchEmployeeSessions.EmployeeId` and active `org.BranchAccessSnapshotEmployees` snapshot; Branch has no local Employee master and therefore no local Employee FK.
- Central synchronized POS copies preserve the Branch EmployeeId and use Central-local `org.Employees(EmployeeId)` FKs, never Central `auth.Users` FKs.
- Refund actor fields are channel-specific: Branch POS and Central POS history use RequestedByEmployeeId; Central-owned OnlineOrderCancellation refunds use RequestedByUserId, bound to the Central cancellation decision actor. The Central row-local representation is enforced by `CK_Refunds_RequestedByActor_Representation`.
- All Central FKs are same-database NO ACTION; no cross-database FK is introduced. No System/Service actor is accepted for these required financial actions.

**Disposition — design reconciled (2026-12-05):** TD-21, TD-32G §18.2 and TD-32H §§16.1/17.5 now define every Payments actor field, its namespace, local FK or session/snapshot validation rule, and Central synchronized provenance. SQL Server 2025 positive/negative actor-FK and wrong-Branch/session tests passed in PR #287 (recorded in §6; line aligned 2026-12-08).

### F-47-06 — Payments and Refunds row-local CHECK contracts reconciled (2026-12-05)

**Severity:** Medium — physical constraint and source-manifest traceability gap.

TD-26 §2 requires deterministic CHECK naming. F-47-06 has now enumerated the exact row-local predicates and ownership in TD-32G §20 and TD-32H §18:

- `CK_PaymentTransactions_Amount_Positive` — Amount > 0 (Central and Branch).
- `CK_PaymentAttempts_AttemptNumber_Positive` — AttemptNumber > 0 (Central).
- `CK_Refunds_RefundAmount_Positive` — RefundAmount > 0 (Central and Branch).
- `CK_RefundExecutions_RefundAmount_Positive` — RefundAmount > 0 (Branch).
- `CK_RefundExecutions_CentralCommandId_Representation` — OnlineOrderRefund requires CentralCommandId; POSRefund may be NULL or populated according to the cross-row tender approval workflow.
- `CK_PaymentProviderConfigurations_EffectivePeriod_Valid` — EffectiveToUtc is NULL or later than EffectiveFromUtc (Central).
- `CK_PaymentReconciliationLines_Amounts_NonNegative` and `CK_PaymentReconciliationLines_DifferenceAmount_Consistent` — provider/system bounds and exact row-local difference arithmetic (Central).
- `CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation` — approved method required only for Decision=Approve.
- `CK_Refunds_RequestedByActor_Representation` — channel-specific EmployeeId/UserId exclusivity, introduced with F-47-05.

`PaymentProviderAccounts.Environment IN (1,2)` was already named as `CK_PaymentProviderAccounts_Environment_Code` in TD-32H §13; it is not duplicated as a non-code check.

**Disposition — design reconciled (2026-12-05):** TD-32G §20 and TD-32H §18 now define deterministic names, exact predicates and database ownership; TD-36/TD-37 index the source declarations. Cross-row refund caps, provider-account/environment equality, settlement matching, reconciliation aggregate totals and the POS electronic-tender CentralCommandId requirement remain explicit composite-FK or transaction/application contracts, not row-local CHECKs. SQL Server 2025 positive/negative behavior tests, bidirectional registry-parity assertions and enabled+trusted catalog assertions are recorded in the §6 batch disposition (2026-12-08; line aligned this pass).

### F-47-07 — Provider and settlement payload contracts reconciled (2026-12-05)

**Severity:** Medium — external-data validation and retention safety.

TD-21 and TD-32H §19 now define a per-field serialization, version, size, validation, rejection and redaction contract:

- `PaymentProviders.SupportedCurrencies`: JSON ARRAY of unique ISO 4217 currency codes; schema version 1; maximum 4,096 bytes; SQL Server `ISJSON(..., ARRAY)` plus application-level code/uniqueness validation.
- `PaymentProviderConfigurations.PublicConfiguration`: JSON OBJECT; provider-adapter schema version 1; maximum 16,384 bytes; `ISJSON(..., OBJECT)` plus adapter-specific allowlisted public-key validation. Secret values remain in protected secret storage, never in this JSON.
- `PaymentProviderEvents.SanitizedPayload`: provider-native JSON/XML/TEXT, with required `PayloadFormat` and `AdapterSchemaVersion`, optional `ProviderSchemaVersion`, and a 65,536-byte sanitized-storage limit. JSON must be a valid object; XML/TEXT are accepted only by an adapter that explicitly supports them. The raw webhook ingress limit is 262,144 bytes before buffering; `PayloadHash` is SHA-256 of exact received raw bytes.
- `PaymentReconciliations.SanitizedImportMetadata`: JSON OBJECT schema version 1; maximum 16,384 bytes; exact imported source bytes remain represented by `SourcePayloadHash`.
- Malformed JSON, wrong JSON root, unsupported format/version, provider-schema rejection or any size overflow is rejected before persistence/processing; no truncation or fallback version is allowed.
- Redaction removes PAN/CVV, cardholder data, bearer/API tokens, webhook signatures/secrets, credentials and unrelated personal data before persistence. Only minimum event identifiers, status, currency, amount, timestamps and provider references remain.

**Disposition — design reconciled (2026-12-05):** TD-21, TD-32H §19, TD-36 and TD-37 now specify and index the payload contracts and row-local SQL Server 2025 checks. SQL Server 2025 payload CHECK evidence is recorded in the §6 batch disposition from PR #285 (2026-12-08; line aligned this pass). Provider adapter contract tests, malformed/oversized payload rejection, raw-hash fidelity, redaction and retention remain pending before production provider integration.


## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for provider account/environment composite FKs, PaymentMethod local FK parity, payment/refund amount checks, attempt numbering, reconciliation references, actor FKs and NO ACTION delete behavior.
- Split-tender refund tests for proportional allocation, deterministic 0.001 JOD remainder assignment, multiple partial refunds and per-transaction tender caps.
- Provider/settlement payload tests for versioned schema validation, ISJSON where applicable, maximum size, sanitization and invalid-payload rejection.
- Provider webhook signature/authenticity tests, duplicate event replay, out-of-order callbacks, wrong-account/amount/currency rejection and idempotent state transition tests.
- Concurrent payment-attempt creation and callback handling must not create duplicate transactions or mark an order paid twice.
- Concurrent cash refund execution must not exceed the original refundable amount and must atomically commit RefundExecution with CashDrawerTransaction.
- Payment reconciliation tests for matched, unmatched, duplicate, reversed and partially resolved provider settlement rows.
- Secret reference access, rotation, provider environment isolation, sanitized payload retention and audit-log redaction must be verified before production provider integration.
- Confirm RefundAttempts remains absent from initial-release DbContext/DDL/migrations; this is an approved exclusion, not an open schema finding.
- Whole-package Central/Branch sign-off and runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Payments/Refunds source crosswalk: **16/16 located**.
- First-release intended scope: **15 tables** with physical specifications, including RefundTenderAllocations; RefundAttempts remains excluded proposal-only.
- F-47-01: **design reconciled and SQL Server 2025-verified (2026-12-08)** by `PaymentMethodFkMatrixTests` — full Central and Branch method-FK matrix, unknown-parent rejection (547), NO ACTION delete protection, one-decision-per-request key, and catalog proof that Branch `PaymentMethods` has no FK and no local provider-account or decision table.
- F-47-02: **first-release source design reconciled and SQL Server 2025-verified (2026-12-08)** for POSReturn, PaidInvoiceCancellation and OnlineOrderCancellation, including Central Branch-scoped transaction/tender projection keys. Evidence: PR #286 `Refund_Tender_Allocation_Must_Reference_Exact_Branch_Scoped_Refund_And_Tender`, plus `BranchAndCentralRefundRelationshipFkTests` (Branch `SourceTransactionId` invoice FK, `RefundLines` FK, tender-allocation FKs and uniqueness, Central `AK_Refunds_SourceBranch_SourceRecord` and `RefundLines` composite FK) and the Central `SalePaymentAllocations` composite FK in `PaymentMethodFkMatrixTests`. OnlineOrderReturn remains reserved/rejected pending a separately approved source model. Typed polymorphic source validation stays Application-transaction by approved design and is not a physical-schema gap.
- F-47-03: **design reconciled and SQL Server 2025-verified (2026-12-08)** by PR #286 `Reconciliation_Line_May_Be_Unmatched_Or_Reference_Only_A_Central_Payment` — NULL unmatched rows, real-parent acceptance, unknown-parent rejection (547) and NO ACTION delete protection.
- F-47-04: **owner-approved (commit `203e5bb`, 2026-12-05) and physically mapped** in TD-21 §5.2A, TD-32H §17.3 and TD-32G §19; SQL Server 2025 key evidence recorded under F-47-02. Per-tender cap arithmetic remains an Application transaction rule, not a schema gap.
- F-47-05: **design reconciled and SQL Server 2025-verified** (PR #287); Central user/employee FKs and Branch employee session/snapshot validation are specified and tested.
- F-47-06: **design reconciled and SQL Server 2025-verified**; deterministic Payments/Refunds row-local CHECK names and exact predicates are indexed in TD-36/TD-37 and parity-tested both ways, with enabled+trusted catalog assertions.
- F-47-07: **design reconciled**; per-field format, schema version, size, validation, rejection and redaction contracts are specified in TD-21/TD-32H §19 and indexed in TD-36/TD-37, with SQL Server 2025 payload CHECK evidence from PR #285. Adapter/security/retention runtime evidence remains a runtime gate, not a design gap.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next Payments/Refunds work: none inside the Payments physical-schema design scope — F-47-01 through F-47-07 now each carry a recorded physical decision and, where applicable, SQL Server 2025 contract evidence, and the three same-class documentation contradictions found during this pass (TD-32G `ExecutedByEmployeeId` local FK, TD-14 conditional execution FK, TD-32H §16.2 conditional `RefundExecutions.RefundId` FK row) were owner-approved and corrected to the dominant correlation-without-FK rule. Remaining Payments items are runtime gates (adapter/security/retention, typed Application source validation) rather than open design questions. Keep EF Core and migrations blocked until the complete Central/Branch physical-schema approval gate is closed. OnlineOrderReturn remains deferred until its source aggregate is separately approved.
