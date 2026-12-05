# TD-47 — Payments and Refunds Central/Branch Physical Audit (Batch 7)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #245 merge (`8d16d5daeed42c8799c5863cba27b9908db2dc11`)  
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

## 4. Findings requiring resolution

### F-47-01 — PaymentMethod local FK matrix is incomplete despite the Branch projection

**Severity:** High — tender/refund configuration referential-integrity ambiguity.

TD-13 §3.7 defines PaymentMethods as Central-managed with an approved Branch configuration projection. TD-32H §16.3 lists PaymentTransactions.PaymentMethodId, Refunds.OriginalPaymentMethodId, Refunds.RefundPaymentMethodId and RefundMethodExceptionDecisions.ApprovedRefundMethodId as references for which exact local FK tuples are not defined. TD-32G §18.2 also leaves SalePaymentAllocations.PaymentMethodId as a logical reference unless a same-database table is explicitly mapped. The same ambiguity applies to RefundMethodExceptionRequests.OriginalPaymentMethodId/RequestedRefundMethodId.

**Required reconciliation:** define the exact local NO ACTION FKs wherever PaymentMethods is physically persisted:
- Branch PaymentTransactions.PaymentMethodId and SalePaymentAllocations.PaymentMethodId → Branch PaymentMethods.
- Central PaymentTransactions.PaymentMethodId and Central Refunds original/refund method IDs → Central PaymentMethods.
- Branch Refunds original/refund method IDs and Branch refund-method exception request method IDs → Branch PaymentMethods.
- Central RefundMethodExceptionDecisions.ApprovedRefundMethodId and Central exception request copy method IDs → Central PaymentMethods.

Keep PaymentMethods.ProviderAccountId on Branch as a Central provider-account correlation unless a local provider-account projection is explicitly approved. Do not create a Branch FK to Central PaymentProviderAccounts.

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

### F-47-03 — PaymentReconciliationLines.PaymentTransactionId is an unresolved Central transaction reference

**Severity:** Medium — reconciliation integrity gap.

TD-21 §6.2 and TD-32H §7 define PaymentReconciliationLines.PaymentTransactionId as a Central transaction/projection GUID. TD-32H §16.3 explicitly leaves it without an FK. When the line is matched to an existing Central online PaymentTransactions row, the same-database target appears to exist; unmatched settlement rows may legitimately keep PaymentTransactionId NULL.

**Required decision:** specify whether a non-NULL PaymentTransactionId must have a Central-local NO ACTION FK to PaymentTransactions, with NULL retained for unmatched rows. If the field can point to a non-local POS projection, define a source-channel discriminator and explicit correlation policy instead. Reconcile the relationship in TD-14 §8 and TD-32H §16.

### F-47-04 — Several row-local Payments/Refunds predicates lack stable CHECK names

**Severity:** Medium — physical constraint and source-manifest traceability gap.

TD-26 §2 defines stable CHECK naming. TD-32H names the code allowlists but leaves several row-local predicates without deterministic names in the source:

- PaymentTransactions.Amount > 0.
- PaymentAttempts.AttemptNumber > 0.
- Refunds.RefundAmount > 0.
- RefundExecutions.RefundAmount > 0.
- PaymentProviderConfigurations effective-period validity.
- PaymentReconciliationLines provider amount non-negativity and reconciliation total predicates.
- SanitizedImportMetadata JSON validity where the reconciliation import payload is persisted.

**Required reconciliation:** assign deterministic names following TD-26 §2, record exact predicates and owning databases, and add the resulting checks to TD-36/TD-37. Keep cross-row refund caps, provider account/environment consistency and reconciliation aggregate matching in their explicit transactional contracts.

### F-47-05 — RefundAttempts must remain excluded from first-release EF/DDL

**Severity:** Release-scope guardrail.

TD-13 marks `payments.RefundAttempts` as “Excluded from first release; reserved proposal only”; TD-32H §15.2 explicitly excludes it from the initial physical schema. TD-21 retains a proposal shape for future provider reversal use cases, but the approved first-release workflow is cash-only and does not invoke provider refund attempts.

**Required implementation guardrail:** do not create a RefundAttempts DbSet, entity mapping, repository, table DDL or migration in the initial release. Keep the proposal in the candidate inventory with an explicit excluded status. Revisit only after a separately approved provider reversal use case and updated payment state machine.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for provider account/environment composite FKs, PaymentMethod local FK parity, payment/refund amount checks, attempt numbering, reconciliation references and NO ACTION delete behavior.
- Provider webhook signature/authenticity tests, duplicate event replay, out-of-order callbacks, wrong-account/amount/currency rejection and idempotent state transition tests.
- Concurrent payment-attempt creation and callback handling must not create duplicate transactions or mark an order paid twice.
- Concurrent cash refund execution must not exceed the original refundable amount and must atomically commit RefundExecution with CashDrawerTransaction.
- Payment reconciliation tests for matched, unmatched, duplicate, reversed and partially resolved provider settlement rows.
- Secret reference access, rotation, provider environment isolation, sanitized payload retention and audit-log redaction must be verified before production provider integration.
- Confirm RefundAttempts remains absent from initial-release DbContext/DDL/migrations.
- Whole-package Central/Branch sign-off and runtime/security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Payments/Refunds source crosswalk: **15/15 located**.
- First-release physical scope: **14 tables; RefundAttempts remains excluded proposal-only**.
- F-47-01 through F-47-05: **open; no schema shape changed by this audit**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Online Orders, Cart and Fulfillment using TD-13 §3.8–§3.9, TD-14 §9–§10, TD-22/TD-23 and the applicable TD-32 physical supplements. Findings must be recorded before any physical mapping is changed.
