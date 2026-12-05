# TD-47 — Payments and Refunds Central/Branch Physical Audit (Batch 7)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #265 merge (`bf2ed776e809c9b9bcf36468ce2f3f2f19f21cdf`)  
**Scope:** TD-13 §3.7 Payments/Refunds; TD-14 §7–§8 relationships; TD-21 logical specifications; TD-32H physical rules, FK/delete inventory and code constraints; related POS tender and cash-drawer relationships in TD-32G.  
**Status:** Source crosswalk and targeted physical-integrity review completed; findings remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the Payments/Refunds candidate inventory against logical and physical sources, distinguishes Central online-payment authority from Branch POS cash/tender execution, and reviews provider account/configuration scopes, webhook idempotency, refund source identity, method references, cash execution, reconciliation links and release exclusions.

A documented physical rule is not proof of deployed SQL behavior. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 15 Payments/Refunds candidate entries have an identifiable logical source. Fourteen are part of the first-release physical scope; `payments.RefundAttempts` remains an explicitly excluded proposal and must not become an initial-release table or migration.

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
| 10 | `payments.RefundAttempts` | TD-21 §5.3 proposal | TD-32H §15.2 — explicitly excluded from first-release physical schema |
| 11 | `payments.RefundMethodExceptionRequests` | TD-21 §5.4 | TD-32H §§9, 13, 16 |
| 12 | `payments.RefundMethodExceptionDecisions` | TD-21 §5.4 | TD-32H §§9, 13, 16 |
| 13 | `payments.RefundExecutions` | TD-21 §5.5 | TD-32H §§10, 13, 16; TD-32G §18 |
| 14 | `payments.PaymentReconciliations` | TD-21 §6.1 | TD-32H §§7, 11, 16 |
| 15 | `payments.PaymentReconciliationLines` | TD-21 §6.2 | TD-32H §§7, 16 |

**Crosswalk result:** 15/15 candidate entries have logical/physical source locations. The initial-release schema scope is 14 tables because RefundAttempts is proposal-only; the candidate inventory count and deployed DDL count must remain distinct.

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

**Disposition — design reconciled (2026-12-05):** TD-32H §16.1–§16.2 and TD-32G §18.1–§18.2 now enumerate the exact same-database method relationships. Central `PaymentTransactions.PaymentMethodId` (online authority and synchronized POS history), Central `Refunds.OriginalPaymentMethodId` / `RefundPaymentMethodId` (online authority and synchronized POS refund history), the Central review copy's two `RefundMethodExceptionRequests` method roles and nullable `RefundMethodExceptionDecisions.ApprovedRefundMethodId` reference Central `payments.PaymentMethods(PaymentMethodId)` with NO ACTION. Branch POS `PaymentTransactions.PaymentMethodId`, POS-owned `Refunds` method roles, Branch-origin `RefundMethodExceptionRequests` method roles and `SalePaymentAllocations.PaymentMethodId` reference the approved Branch `payments.PaymentMethods(PaymentMethodId)` projection with NO ACTION. The Central synchronized `SalePaymentAllocations` history copy uses the corresponding Central-local FK to Central `PaymentMethods`. All use the existing stable `PaymentMethodId`; no column/table or cross-database FK is added. Branch `PaymentMethods.PaymentProviderAccountId` remains a Central GUID correlation only. SQL Server 2025 positive/negative FK, nullability and NO ACTION delete tests remain pending.

### F-47-02 — Payment and refund source IDs need a complete typed relationship contract

**Severity:** High — financial source lineage and audit ambiguity.

TD-21/TD-32H use typed but polymorphic references:
- PaymentTransactions.SourceType + SourceTransactionId identifies a POS invoice or online order.
- Refunds.SourceType + SourceTransactionId identifies a POS return, online order return or paid-invoice cancellation.
- RefundLines.SourceLineId identifies a source invoice/order/return line through the parent refund source type.
- Refunds.OriginalPaymentTransactionId may be local only when the original transaction is persisted in the same database.
- RefundMethodExceptionRequests.RefundId and RefundExecutions.RefundId may be local Branch IDs or Central approval/history correlations depending on channel.

TD-32H §16.3 deliberately prohibits inferring one generic FK for these polymorphic identities, but the complete type-to-target validation matrix is not enumerated.

**Required reconciliation:** for every SourceType, define the exact source table and key in Central and Branch, whether a local FK exists, and the transactional validation contract where a FK is intentionally absent. Define RefundLines.SourceLineId's target from the parent Refund.SourceType and ensure it cannot reference a line from another source transaction. Preserve POS/online channel boundaries and do not create cross-database FKs.

### F-47-03 — PaymentReconciliationLines.PaymentTransactionId — design reconciled (2026-12-05)

**Severity:** Medium — reconciliation integrity.

**Disposition — design reconciled (2026-12-05):** PaymentReconciliationLines belongs to the Central provider-settlement workflow. A non-NULL PaymentTransactionId therefore identifies only a Central-owned online PaymentTransactions row matched to that provider settlement line. TD-32H §16.1 now defines a nullable Central-local NO ACTION FK to PaymentTransactions(PaymentTransactionId); unmatched, missing-in-system or otherwise unresolved provider rows retain NULL and preserve ProviderTransactionReference as the external reconciliation evidence. No Branch POS payment projection or cross-database source GUID is a valid target for this field. TD-14 §8 records the optional transaction-to-reconciliation-line relationship. No column, table, index or code value is added or changed.

SQL Server 2025 positive/negative FK, NULL unmatched-row, matched-row, and NO ACTION delete-behavior tests remain pending. This is design-level closure only; it does not establish runtime evidence or final Central/Branch physical-schema approval.

### F-47-04 — Split-tender refund allocation is not represented by an explicit persisted row model

**Severity:** High — refund cap, allocation and cash-payout correctness.

TD-21 §1 and TD-32H §5 require a refund of a split-tender invoice to be allocated proportionally across the original successful tender amounts, preserve currency precision, assign any final rounding remainder deterministically and enforce a separate remaining-refund cap per original PaymentTransaction. However, `payments.Refunds` contains one `OriginalPaymentTransactionId`; `RefundLines` allocates refund value to a source invoice/order/return line, not to an original payment tender. No RefundTenderAllocations/RefundPaymentAllocations table or explicit one-Refund-row-per-original-tender rule is defined.

**Required reconciliation:** choose and document one representation before persistence implementation:
- either one Refund aggregate per original successful PaymentTransaction, with a shared source-return identity and explicit deterministic per-tender RefundAmount allocation/idempotency rules; or
- an approved child allocation table linking one Refund to one or more original PaymentTransactions with allocated amount, currency, tender cap and deterministic residual allocation.

The selected model must prove that aggregate cash payout equals the requested refund, each tender allocation stays within its original successful paid amount, and cumulative successful refunds never exceed any tender cap. Do not silently treat RefundLines as tender allocations and do not add a table without approval.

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

- TD-13 Payments/Refunds source crosswalk: **15/15 located**.
- First-release physical scope: **14 tables; RefundAttempts remains excluded proposal-only**.
- F-47-01: **design reconciled; SQL Server 2025 evidence pending**.
- F-47-02 and F-47-04 through F-47-07: **open; no schema shape changed by this audit**.
- F-47-03: **design reconciled; SQL Server 2025 nullable-FK and NO ACTION evidence pending**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next Payments/Refunds audit item is F-47-02: close the typed PaymentTransactions/Refunds/RefundLines source mapping and exact channel-specific local-FK versus transactional-validation contract. F-47-03 is design-reconciled; retain its SQL Server 2025 evidence gate. Keep F-47-04's split-tender row-model decision blocked until explicit owner approval of any schema-shape change. After F-47-02 through F-47-07 are reconciled, proceed to the Online Orders, Cart and Fulfillment batch using TD-13 §3.8–§3.9, TD-14 §9–§10, TD-22/TD-23 and the applicable TD-32 physical supplements.
