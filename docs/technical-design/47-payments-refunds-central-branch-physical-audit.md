# TD-47 — Payments and Refunds Central/Branch Physical Audit (Batch 7)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #265 merge (`bf2ed776e809c9b9bcf36468ce2f3f2f19f21cdf`)  
**Scope:** TD-13 §3.7 Payments/Refunds; TD-14 §7–§8 relationships; TD-21 logical specifications; TD-32H physical rules, FK/delete inventory and code constraints; related POS tender and cash-drawer relationships in TD-32G.  
**Status:** Source crosswalk and targeted physical-integrity review completed; findings remain open. Not final schema approval.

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
| 10 | `payments.RefundTenderAllocations` | TD-21 §5.2A | TD-32H physical mapping pending F-47-02 source-identity key reconciliation |
| 11 | `payments.RefundAttempts` | TD-21 §5.3 proposal | TD-32H §15.2 — explicitly excluded from first-release physical schema |
| 12 | `payments.RefundMethodExceptionRequests` | TD-21 §5.4 | TD-32H §§9, 13, 16; physical method-column adjustment pending |
| 13 | `payments.RefundMethodExceptionDecisions` | TD-21 §5.4 | TD-32H §§9, 13, 16 |
| 14 | `payments.RefundExecutions` | TD-21 §5.5 | TD-32H §§10, 13, 16; TD-32G §18 |
| 15 | `payments.PaymentReconciliations` | TD-21 §6.1 | TD-32H §§7, 11, 16 |
| 16 | `payments.PaymentReconciliationLines` | TD-21 §6.2 | TD-32H §§7, 16 |

**Crosswalk result:** 16/16 candidate entries have identifiable logical sources. Fourteen existing first-release tables have physical specifications; the approved RefundTenderAllocations logical table raises the intended first-release scope to 15, but its physical FK/projection mapping remains pending F-47-02. RefundAttempts remains proposal-only and excluded.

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

### F-47-01 — PaymentMethod local FK parity — design reconciled (2026-12-05)

**Severity:** High — tender/refund configuration referential-integrity ambiguity.

TD-13 §3.7 defines PaymentMethods as Central-managed with an approved Branch configuration projection. The original audit identified missing local FK tuples for payment and refund method columns in TD-32H §16.3 and TD-32G §18.2; the disposition below supersedes that initial finding and records the exact Central/Branch targets.

**Disposition — design reconciled with F-47-04 logical supersession (2026-12-05):** TD-32H §16.1–§16.2 and TD-32G §18.1–§18.2 enumerate the local PaymentMethod relationships. Central `PaymentTransactions.PaymentMethodId`, Central `Refunds.RefundPaymentMethodId` (online authority and synchronized POS refund history), the Central review copy's `RefundMethodExceptionRequests.RequestedRefundMethodId` and nullable `RefundMethodExceptionDecisions.ApprovedRefundMethodId` reference Central `payments.PaymentMethods(PaymentMethodId)` with NO ACTION. Branch POS `PaymentTransactions.PaymentMethodId`, POS-owned `Refunds.RefundPaymentMethodId`, Branch-origin `RefundMethodExceptionRequests.RequestedRefundMethodId` and `SalePaymentAllocations.PaymentMethodId` reference the approved Branch `payments.PaymentMethods(PaymentMethodId)` projection with NO ACTION. Original tender methods are derived from each original PaymentTransactions row through `RefundTenderAllocations`; the former singular `Refunds.OriginalPaymentMethodId` and `RefundMethodExceptionRequests.OriginalPaymentMethodId` are removed from the logical model by F-47-04 and their physical TD-32H/TD-32G FK entries must be removed during the next physical reconciliation. The Central synchronized `SalePaymentAllocations` history copy uses the corresponding Central-local FK to Central `PaymentMethods`. All retained method FKs use the existing stable `PaymentMethodId`; no cross-database FK is added. Branch `PaymentMethods.PaymentProviderAccountId` remains a Central GUID correlation only. SQL Server 2025 positive/negative FK, nullability and NO ACTION delete tests remain pending.

### F-47-02 — Payment and refund source IDs need a complete typed relationship contract

**Severity:** High — financial source lineage and audit ambiguity.

The source review confirms that this is not one generic FK problem. The same physical columns carry different source authorities by database and `SourceType`; Central also stores immutable Branch-origin POS projections whose source GUIDs must never be confused with Central-generated projection PKs.

**Source targets identified; physical enforcement still requires reconciliation:**

| Record / database | SourceType | Authoritative source target | Required integrity boundary |
|---|---|---|---|
| Branch `PaymentTransactions` | POSInvoice=1 | Branch `sales.SalesInvoices.SalesInvoiceId` | Source target is identified; confirm and document the local FK or transactional validation contract. `SourceTransactionId` is the original invoice GUID. |
| Central online `PaymentTransactions` | OnlineOrder=2 | Central `online.Orders.OrderId` | Source target is identified; confirm and document the Central-local FK or transactional validation contract. Retain the original OrderId. |
| Central synchronized POS `PaymentTransactions` | POSInvoice=1 | Central `sales.SalesInvoices` projection | Candidate composite Central-local relationship `(SourceBranchId, SourceTransactionId)` → `(SourceBranchId, SourceRecordId)`; source-identity key exists for POS projections, but the dependent tuple is not yet specified in TD-32H. |
| Branch POS `SalePaymentAllocations` | — | Branch `PaymentTransactions` | Existing required local `PaymentTransactionId` FK, including cash tenders. |
| Central synchronized POS `SalePaymentAllocations` | — | Central synchronized POS `PaymentTransactions` | Candidate composite Central-local relationship `(SourceBranchId, PaymentTransactionId)` → `(SourceBranchId, SourceRecordId)`; exact key columns and uniqueness must be reconciled. Do not point at a Central online transaction or a generated projection PK. |
| Branch POS `Refunds` | POSReturn=1 | Branch `sales.SalesReturns.SalesReturnId` | Source target is identified; confirm and document the local FK or transactional validation contract. |
| Central synchronized POS `Refunds` | POSReturn=1 | Central `sales.SalesReturns` projection | Candidate composite Central-local relationship `(SourceBranchId, SourceTransactionId)` → `(SourceBranchId, SourceRecordId)`; exact dependent columns and key must be reconciled. |
| Branch / Central `Refunds` | PaidInvoiceCancellation=3 | POS invoice source | Candidate target is the Branch invoice / Central synchronized invoice projection, respectively; confirm whether the refund is invoice-wide or line-specific and whether the request/decision identity also needs a separate correlation. |
| Central `Refunds` | OnlineOrderReturn=2 | **No matching OrderReturn header appears in the approved TD-13 inventory or TD-22 table specification.** | Unresolved: identify an already-approved authoritative source record, or obtain a separate owner-approved source-model change. Do not silently point this value at `online.Orders` or `OrderCancellationRequests`. |

The following boundaries are also confirmed:

1. `RefundLines.RefundId` is specified as a required same-database FK to its owning Refunds aggregate; retain NO ACTION.
2. `RefundLines.SourceLineId` is polymorphic under the parent Refund.SourceType, not a universal FK. POS-return lines can be resolved against Branch `sales.SalesReturnLines` and their Central synchronized projections; the exact line target for paid-invoice cancellation must be tied to the approved cancellation/return workflow. The OnlineOrderReturn line target is unresolved with the missing OrderReturn source model.
3. Original tender identity is now owned by `RefundTenderAllocations.OriginalPaymentTransactionId`, not by a singular Refunds column. Branch POS and Central online allocations may use a same-database FK; Central synchronized POS allocations require the Branch-scoped source/projection identity resolved under this finding. Do not target a Central online transaction or a generated projection PK for a Branch tender.
4. `RefundMethodExceptionRequests.RefundId`, Central decision IDs and `RefundExecutions.RefundId` retain the channel-specific local-FK versus correlation behavior already defined in TD-32H §16.2. No cross-database FK is permitted.
5. Payment transaction source typing and refund source typing are separate catalogues. TD-32H §14's Central/Branch PaymentTransaction enum subsets remain unchanged; RefundExecutions.SourceType remains distinct from Refunds.SourceType.

**Unresolved decisions before design closure:**

- Confirm the exact FK/alternate-key shapes for Branch PaymentTransactions → SalesInvoices and Central online PaymentTransactions → Orders, including whether all required parent columns/unique keys are already specified in the physical documents.
- Add the Central POS PaymentTransactions source-identity and invoice-projection relationship, plus the Central SalePaymentAllocations-to-PaymentTransactions composite FK, to TD-32H/TD-32G and TD-14 only after exact column names and projection ownership are reconciled.
- Resolve the missing OnlineOrderReturn header and line authority. This may be an existing workflow record not yet represented in TD-13/TD-22, or a schema-shape change; do not add a table or repurpose cancellation records without explicit owner approval.
- Confirm the PaidInvoiceCancellation target and its line-level lineage against TD-20 cancellation request/decision semantics.
- Enumerate Central/Branch Refunds original-payment relationships by channel and preserve SourceBranchId for synchronized POS history.
- Define transactional validation where a polymorphic target intentionally has no physical FK, including same-source-parent validation for each RefundLine.

**F-47-04 dependency:** the approved `RefundTenderAllocations` logical model now owns per-tender source identity. F-47-02 remains responsible for resolving its exact Central synchronized POS source-identity/alternate-key tuple and local-versus-correlation FK contract. Do not treat `RefundLines` as tender allocations.

**Disposition:** Partially reconciled by source inspection; **F-47-02 remains open**. No columns, tables, indexes, code values, Domain enums or physical mappings are changed by this audit clarification. TD-14 and TD-32H are intentionally not edited until the unresolved source ownership and key shapes are decided.

### F-47-03 — PaymentReconciliationLines.PaymentTransactionId — design reconciled (2026-12-05)

**Severity:** Medium — reconciliation integrity.

**Disposition — design reconciled (2026-12-05):** PaymentReconciliationLines belongs to the Central provider-settlement workflow. A non-NULL PaymentTransactionId therefore identifies only a Central-owned online PaymentTransactions row matched to that provider settlement line. TD-32H §16.1 now defines a nullable Central-local NO ACTION FK to PaymentTransactions(PaymentTransactionId); unmatched, missing-in-system or otherwise unresolved provider rows retain NULL and preserve ProviderTransactionReference as the external reconciliation evidence. No Branch POS payment projection or cross-database source GUID is a valid target for this field. TD-14 §8 records the optional transaction-to-reconciliation-line relationship. No column, table, index or code value is added or changed.

SQL Server 2025 positive/negative FK, NULL unmatched-row, matched-row, and NO ACTION delete-behavior tests remain pending. This is design-level closure only; it does not establish runtime evidence or final Central/Branch physical-schema approval.

### F-47-04 — Split-tender refund allocation model approved; physical mapping remains gated

**Severity:** High — refund cap, allocation and cash-payout correctness.

**Owner disposition — approved (2026-12-05):** adopt one Refund aggregate with a required child `payments.RefundTenderAllocations` row for every original successful tender participating in the refund. Do not create one Refund aggregate per tender. This preserves one customer-facing refund operation, one cash-drawer payout, one idempotency identity and one Central approval workflow while enforcing a separate cumulative cap for each original tender.

TD-21 §5.1/§5.2A now removes the singular `Refunds.OriginalPaymentTransactionId` and `Refunds.OriginalPaymentMethodId`; original tender identity is represented by allocation rows and original method is derived from each referenced PaymentTransaction. The same single-method assumption is removed from RefundMethodExceptionRequests: one request covers the Refund aggregate and Central approval is required when any allocation is an electronic tender. `RefundLines` remain source-line allocations and are never used as tender allocations.

The approved allocation contract requires:
1. One allocation per original successful PaymentTransaction per Refund; uniqueness is based on the stable source-tender identity tuple, with physical Central Branch-scoped key columns resolved under F-47-02.
2. The sum of allocations equals RefundAmount exactly; the aggregate currency must match every source tender currency.
3. Proportional allocation by original successful tender amounts, using currency precision and deterministic residual distribution in stable order by (SourceBranchId where applicable, OriginalPaymentTransactionId); never exceed a tender's remaining refundable cap.
4. Transaction-safe aggregate and per-tender cap checks across concurrent partial refunds; refund, allocation rows, approval state and cash payout must preserve their existing atomic/idempotent boundaries.
5. Local FK where the original tender is in the same database; Central synchronized POS tender identity must use the exact Branch-scoped projection key resolved under F-47-02. No cross-database FK.

TD-13, TD-14 and TD-21 now record the approved logical model. **TD-32H/TD-32G physical columns, unique keys and FK shapes are not yet updated** because F-47-02 must first settle the exact Central POS source identity and projection keys. This is a logical owner decision, not SQL Server 2025 runtime evidence or final physical-schema approval.


### F-47-05 — Central and Branch payment actor identities lack a complete actor-FK/correlation matrix

**Severity:** Medium — actor attribution and authorization audit integrity.

TD-21 defines Central actor fields including PaymentProviders.CreatedByUserId, PaymentReconciliations.ReviewedByUserId and RefundMethodExceptionDecisions.DecidedByUserId. TD-32A §14.4 defines Central-local `auth.Users` FKs for its enumerated Identity/Organization actor columns, but the Payments actor fields are not added to that matrix or TD-32H §16.

Branch execution uses a different identity domain: PaymentTransactions.ConfirmedByEmployeeId, RefundMethodExceptionRequests.RequestedByUserId and RefundExecutions.ExecutedByEmployeeId identify the authenticated Branch employee/session and are validated through the active BranchAccessSnapshot; Branch has no `org.Employees` master table. Central synchronized copies retain these Branch actor GUIDs as provenance, not as Central user FKs. Refunds.RequestedByUserId is especially ambiguous because Refunds ownership is channel-specific (Branch for POS, Central for Online).

**Required reconciliation:** add Central-local NO ACTION FKs to `auth.Users(UserId)` for Central actor fields that are guaranteed to identify real Central users. Explicitly define the Branch actor validation/correlation policy for cashier/employee IDs and preserve it in Central copies without cross-database FKs. Resolve Refunds.RequestedByUserId by channel—use an explicit actor-kind/reference representation or an equally precise authority-specific contract; do not assume every value is a Central auth user.

### F-47-06 — Several row-local Payments/Refunds predicates lack stable CHECK names

**Severity:** Medium — physical constraint and source-manifest traceability gap.

TD-26 §2 requires deterministic CHECK naming. TD-32H names code allowlists and two RefundLines predicates, but several non-code row-local predicates remain unnamed in the source, including:

- PaymentTransactions.Amount > 0.
- PaymentAttempts.AttemptNumber > 0.
- Refunds.RefundAmount > 0.
- RefundExecutions.RefundAmount > 0 and its row-local SourceType/CentralCommandId representation rules.
- PaymentProviderAccounts.Environment IN (1,2).
- PaymentProviderConfigurations.EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc.
- PaymentReconciliationLines provider/system amount bounds and any row-local DifferenceAmount arithmetic predicate.
- RefundMethodExceptionDecisions.ApprovedRefundMethodId required when Decision=Approve, if retained as a row-local rule.

**Required reconciliation:** enumerate the exact row-local predicates, assign deterministic names following TD-26 §2, record Central/Branch ownership and add them to TD-36/TD-37. Keep cross-row refund caps, provider-account/environment matching, settlement matching and reconciliation aggregate totals in their explicit composite-FK or transaction contracts rather than pretending they are row-local CHECKs.

### F-47-07 — Structured provider and settlement payloads need explicit format/version/size contracts

**Severity:** Medium — external-data validation and retention safety.

TD-21/TD-32H define `PaymentProviders.SupportedCurrencies`, `PaymentProviderConfigurations.PublicConfiguration`, `PaymentProviderEvents.SanitizedPayload` and `PaymentReconciliations.SanitizedImportMetadata` as structured or sanitized variable-length data. TD-26 §2 requires JSON-designated payloads to use SQL ISJSON where supported and a versioned application schema. The current payment documents do not fully specify each field's serialization format, schema/version identifier, maximum accepted size, invalid-payload rejection behavior and redaction boundary.

**Required reconciliation:** for each structured field, specify whether it is JSON or another provider-defined format, its schema/version contract, maximum size, validation layer and rejection behavior. Apply ISJSON plus versioned application-schema validation to JSON-designated fields; preserve exact received-payload hashes where required; sanitize secrets/cardholder data before persistence; and define bounded retention/redaction behavior. Do not force provider XML or opaque payloads into a JSON contract without an explicit adapter decision.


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
- First-release intended scope: **15 tables** (14 with existing physical specifications plus the approved RefundTenderAllocations logical table whose physical mapping remains pending); RefundAttempts remains excluded proposal-only.
- F-47-01: **design reconciled; SQL Server 2025 evidence pending**.
- F-47-02: **partially reconciled by source inspection; remains open** because OnlineOrderReturn has no approved source header/line in TD-13/TD-22 and the exact Central POS composite-FK matrix still needs reconciliation; no schema shape changed.
- F-47-04: **logical model approved as RefundTenderAllocations; physical TD-32H/TD-32G mapping pending F-47-02**.
- F-47-05 through F-47-07: **open**.
- F-47-03: **design reconciled; SQL Server 2025 nullable-FK and NO ACTION evidence pending**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next Payments/Refunds work: resolve the F-47-02 owner decisions listed above, then reconcile the exact Central/Branch FK and projection keys in TD-14, TD-32G and TD-32H. F-47-03 is design-reconciled; retain its SQL Server 2025 evidence gate. Keep the approved F-47-04 logical model out of EF/DDL until its physical keys are reconciled with F-47-02. After F-47-02 and F-47-05 through F-47-07 are reconciled, proceed to the Online Orders, Cart and Fulfillment batch using TD-13 §3.8–§3.9, TD-14 §9–§10, TD-22/TD-23 and the applicable TD-32 physical supplements.
