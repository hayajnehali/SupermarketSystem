# TD-32H — Central Payments, POS Tender Evidence and Cash Refund Physical Schema Decisions

**Version:** 0.1  
**Status:** Delegated design approval — approved for physical mapping.  
**Date:** 2026-11-28  
**Depends on:** TD-21, TD-26, TD-30, TD-31 and TD-32.

## 1. Payment authority by channel

- Central owns provider configuration, online payment initiation, provider callbacks/events, reconciliation and online payment status.
- Branch owns POS payment transaction records and cashier-entered independent terminal outcomes.
- The POS bank terminal is independent: no app SDK/API, webhook or automatic verification. The cashier records the result and optional bank receipt/reference.
- Branch does not store provider secrets, receive provider callbacks or claim an independent terminal result was provider-verified.
- Supplier payments are not part of this module; they remain Central-only under Procurement with SupplierPaymentAllocations.

## 2. Payment data model

### 2.1 Central-owned configuration and provider events
- `payments.PaymentProviders`: centrally approved provider identity/status and supported capabilities.
- `payments.PaymentProviderConfigurations`: non-secret configuration plus protected secret references/key-vault identifiers. Never store plaintext credentials.
- `payments.PaymentMethods`: centrally enabled cash/electronic methods and approved configuration; Branch receives a read-only approved projection. PaymentProviderAccountId is a Central-local FK only; the Branch projection stores the GUID as a correlation value without a cross-database FK.
- `payments.PaymentProviderEvents`: durable callback receipt, provider/account-scoped unique event ID, verified signature result, sanitized payload/hash, received/processed times and processing outcome. Never store PAN, CVV, track data or sensitive authentication data.

### 2.2 PaymentTransactions and PaymentAttempts
- `PaymentTransactions` authority follows the channel: Branch for POS, Central for online.
- A transaction records stable OperationId, channel, method, amount, currency, state, source invoice/order GUID, timestamps and final result.
- `PaymentAttempts` records only Central online provider attempts and their provider references/status. POS electronic terminal outcomes are recorded directly on the Branch `PaymentTransactions` row with cashier identity, confirmation time and optional bank receipt/reference; Branch does not create `PaymentAttempts` for the independent terminal.
- One sale may have multiple successful tender allocations (split tender). The sale completes only when confirmed successful allocations cover the final invoice amount.
- Amounts use decimal(18,3); JOD is the enabled first-release currency; final invoice payable uses TD-31 rounding.

## 3. Online payment workflow

1. Central creates the payment transaction/attempt and reserves the order/payment window for 15 minutes.
2. The provider initiation uses a stable application OperationId and provider/account-scoped idempotency key.
3. Provider callback signature/authenticity is verified before processing.
4. Provider event IDs are unique within provider/account scope. Duplicate callbacks return the prior outcome.
5. Callback arrival order is not trusted. Only valid forward state transitions are accepted; stale/conflicting events are retained for audit/reconciliation and cannot regress a terminal state.
6. An ambiguous timeout is resolved using the original provider reference/idempotency key. Do not create a new attempt until the original outcome is resolved or explicitly classified as a separate attempt.
7. A payment confirmed after the 15-minute reservation has expired remains linked to the original cancelled order; it does not reserve stock or start fulfillment and follows the approved late-payment refund/notification handling.
8. Provider event receipt, processing result and business payment state are independently traceable.

## 4. POS tender workflow

- Cash and independent electronic terminal tender are recorded at the Branch as Branch-local `payments.PaymentTransactions` rows; every `sales.SalePaymentAllocations` row references its corresponding transaction, including cash.
- Cash tender and the related CashDrawerTransaction commit in the same transaction as invoice completion.
- Electronic terminal tender requires an authorized cashier confirmation, amount/method, attempt time and optional bank receipt/reference. It does not call the Central provider adapter.
- Payment transaction, tender allocation and invoice state are committed atomically. A failed/declined cashier-recorded terminal result leaves the sale incomplete and issues no stock; it is retained on the Branch PaymentTransactions record, not in PaymentAttempts.
- OperationId and source-purpose uniqueness prevent duplicate tender posting.

## 5. Customer refunds — cash payout only

1. Every refund references the original invoice/order and original successful PaymentTransaction(s).
2. All customer refunds are physically paid in cash from the responsible Branch cash drawer, regardless of original tender.
3. If any original successful tender was electronic, Central approval and a recorded reason are mandatory before Branch cash payout.
4. Split-tender refund allocation is proportional to the original successful tender amounts. Currency precision is preserved; any final rounding remainder is assigned deterministically to the last eligible allocation in stable order without exceeding its tender cap.
5. Refund amount cannot exceed the original invoice paid amount or the remaining refundable amount of each original tender.
6. Refund creation, refund-line/allocation rows, cash drawer posting, stock disposition (where applicable), ProcessedOperations and Outbox are committed in the appropriate local transaction. For online refunds, Central decision/command and Branch payout are separate local transactions with durable acknowledgement.
7. No provider refund API/SDK is invoked. Electronic-source refund is still paid in cash after Central approval.
8. `RefundAttempts` is not used for provider refund execution in the first release. Keep the table outside the initial physical schema unless a later approved workflow requires a real external refund attempt.

## 6. Refund concurrency

- Each original invoice/payment has a concurrency-controlled refund-control state.
- Within one transaction, re-read/conditionally update the refund-control row, verify remaining invoice and per-tender refundable caps, insert refund and allocations, and record the CashDrawerTransaction.
- A stale rowversion or failed cap predicate rejects/reloads/re-evaluates the request. Do not retry blindly.
- Concurrent successful refunds cannot exceed the original paid amount or any original tender's remaining cap.
- Duplicate OperationId returns the original result; a different payload under the same key is an integrity conflict.
- Reversal/correction is a compensating record; do not delete a successful refund or drawer event.

## 7. Provider reconciliation

- Central owns reconciliation headers/lines and provider settlement evidence.
- Every `PaymentReconciliations` row is scoped by required `PaymentProviderAccountId` FK to `PaymentProviderAccounts`; settlement identity is unique on `(PaymentProviderAccountId, SettlementReference)`. A source spanning multiple accounts is split into one reconciliation per account.
- `PaymentReconciliations` physically retains required `SourceReference nvarchar(500)`, `SourcePayloadHash binary(32)`, `SettlementTimeZoneId nvarchar(100)` and nullable `SanitizedImportMetadata nvarchar(max)` validated as JSON. The source hash is SHA-256 over exact imported bytes; metadata is sanitized and contains no secrets/cardholder data.
- Provider settlement imports are idempotent and retain source file/API reference, hash, time zone and sanitized processing metadata.
- A reconciliation mismatch is reviewed and resolved by an authorized Central user; it does not silently rewrite payment transactions.
- Provider callback signatures, event mapping and retry policy are provider-specific adapter contracts and must be validated against the selected provider's official documentation before production.

## 8. Required constraints and indexes

- Unique provider/account/external event ID for PaymentProviderEvents.
- Unique provider-scoped idempotency key and external payment reference where guaranteed by the provider.
- Unique OperationId at the correct channel/business-effect scope.
- Valid status/type CHECK constraints and non-negative/positive amount constraints as appropriate.
- Refund cap control row uses rowversion and atomic conditional update.
- CashDrawerTransaction references are unique by source operation/purpose to prevent duplicate drawer postings.
- All FKs are local. Branch/online cross-database IDs are correlation GUIDs only.

## 9. Required tests

- Duplicate and out-of-order provider callbacks; invalid signature; same event ID with different payload hash.
- Ambiguous provider timeout and reconciliation before retry.
- Late successful callback after the 15-minute order/payment reservation expires.
- POS independent terminal success/failure and duplicate cashier confirmation.
- Split tender sale completion and proportional refund allocation with deterministic rounding remainder.
- Concurrent refund requests against invoice and tender caps.
- Cash drawer and refund atomicity; duplicate refund/command replay.
- Central-approved online refund command and Branch cash payout acknowledgement.
- No provider refund API call in any customer refund path.

## 10. Approval record

The owner delegated detailed design decisions on 2026-11-28. This Central/Branch payment and cash-refund physical design is approved for mapping. Provider-specific cryptographic and API details remain an adapter implementation gate.


## 11. Provider-account physical mapping based on approved identity direction (2026-11-29)

Provider event identity and idempotency must be scoped to a stable merchant/provider account, not merely to PaymentProviderId. Add Central table `payments.PaymentProviderAccounts`:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderAccountId | uniqueidentifier | No | PK; UUID v4 |
| PaymentProviderId | uniqueidentifier | No | FK → PaymentProviders |
| AccountCode | nvarchar(80) | No | Stable internal account key |
| Environment | tinyint | No | Sandbox=1 / Production=2 |
| MerchantAccountReference | nvarchar(150) | Yes | Optional non-secret provider merchant/account identifier; AccountCode is the required internal stable identity |
| IsActive | bit | No | Controls new payment initiation |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique (PaymentProviderId, AccountCode); filtered unique (PaymentProviderId, Environment, MerchantAccountReference) WHERE MerchantAccountReference IS NOT NULL.
- PaymentProviderAccounts has alternate key (PaymentProviderAccountId, Environment). PaymentProviderConfigurations references PaymentProviderAccountId and Environment through a composite FK to the account; remove its standalone PaymentProviderId field because ProviderId is derived through the account. Its secret references remain external to SQL.
- PaymentProviderEvents stores PaymentProviderAccountId NOT NULL and enforces unique (PaymentProviderAccountId, ProviderEventId). Do not duplicate PaymentProviderId on the event; derive it through PaymentProviderAccounts.
- Central PaymentMethods, online PaymentTransactions and PaymentAttempts store nullable PaymentProviderAccountId where provider-integrated; POS cashier-recorded tender rows leave it NULL. Branch PaymentMethods projections carry the account GUID as correlation only, with no cross-database FK. Do not duplicate PaymentProviderId on these rows; derive it through PaymentProviderAccounts.
- Provider idempotency keys and external provider transaction references are unique within PaymentProviderAccountId, not globally across unrelated merchant accounts. The provider-account scoped unique indexes are filtered to provider-integrated rows where PaymentProviderAccountId IS NOT NULL.
- The provider-account ID is an internal immutable GUID; MerchantAccountReference remains non-secret metadata and is not used as a credential.
- A provider account cannot be deleted while referenced by payment attempts, events, transactions or reconciliation history; deactivate instead. `PaymentReconciliations.PaymentProviderAccountId` is a required Central-local FK and is included in this restriction.


**Provider-account uniqueness refinements:**
- PaymentProviderConfigurations has unique (PaymentProviderAccountId, EffectiveFromUtc); effective periods for one account cannot overlap. Environment must equal the owning PaymentProviderAccounts.Environment.
- PaymentProviderEvents uses FK PaymentProviderAccountId and unique (PaymentProviderAccountId, ProviderEventId); ProviderId is derived through the account.
- PaymentTransactions/PaymentAttempts retain the stable application OperationId and IdempotencyKey. For provider-integrated Central rows, enforce separate filtered unique indexes on (PaymentProviderAccountId, IdempotencyKey), (PaymentProviderAccountId, ExternalReference) and (PaymentProviderAccountId, ProviderTransactionReference), each only where its corresponding reference is non-null. POS cashier-recorded transactions use their Branch-local uniqueness boundary and have no PaymentProviderAccountId.
- In PaymentProviderConfigurations, MerchantAccountReference is removed as an independent account identity field; the canonical non-secret merchant reference is owned by PaymentProviderAccounts. If a provider-specific configuration needs a different reference, it must be explicitly named as a configuration override and cannot replace the account identity.


**Account and configuration integrity checks:**
- CHECK Environment IN (1,2) on PaymentProviderAccounts; CHECK EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc on PaymentProviderConfigurations.
- Provider-account configuration effective periods are checked for overlap inside a Central transaction using a serializable/range-locking strategy on the account's configuration rows. The unique (PaymentProviderAccountId, EffectiveFromUtc) index is the final duplicate-start guard, not a substitute for overlap validation.
- PaymentProviderAccounts are deactivated rather than deleted after any configuration, payment, event, attempt or reconciliation record references them.


## 12. Payment transaction code constraints and ownership-specific allowlists

`payments.PaymentTransactions` is used by both Branch POS and Central online-payment flows, but the persisted source/confirmation contracts are intentionally different by database authority:

- Both databases enforce `CK_PaymentTransactions_TransactionStatus_Code` with `TransactionStatus IN (1,2,3,4,5)`.
- Branch POS enforces `CK_PaymentTransactions_SourceType_Code` with `SourceType IN (1)` and `CK_PaymentTransactions_ConfirmationSource_Code` with `ConfirmationSource IN (1)`. These are the exact Branch.Domain subsets `PosInvoice=1` and `CashierRecorded=1`.
- Central online-payment storage enforces the Central catalogues: `CK_PaymentTransactions_SourceType_Code` with `SourceType IN (1,2)` and `CK_PaymentTransactions_ConfirmationSource_Code` with `ConfirmationSource IN (1,2)`. Central values are POSInvoice=1 / OnlineOrder=2 and CashierRecorded=1 / CentralProviderVerified=2.

The same constraint names may be used in the independent Central and Branch databases, but their predicates intentionally differ for the two ownership-specific fields. Never widen the Branch enums to represent Central-only values. Projection/mapping code must preserve the source contract and reject unsupported cross-boundary values rather than casting them into a narrower enum.


## 13. TD-21 payment and refund numeric code CHECK constraints

The following named CHECKs enforce Central-owned payment/refund code families and their Branch projection contracts. Branch POS source/confirmation values intentionally remain a strict subset of the Central online contract. All constraints are local to their own database; no cross-database FK is introduced.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Central | `payments.PaymentProviders.ProviderStatus` | PaymentProviderStatus | `CK_PaymentProviders_ProviderStatus_Code` | `ProviderStatus IN (1,2,3)` |
| Central and Branch projection | `payments.PaymentMethods.MethodType` | PaymentMethodType | `CK_PaymentMethods_MethodType_Code` | `MethodType IN (1,2)` |
| Central and Branch projection | `payments.PaymentMethods.IntegrationMode` | PaymentIntegrationMode | `CK_PaymentMethods_IntegrationMode_Code` | `IntegrationMode IN (1,2)` |
| Central | `payments.PaymentProviderConfigurations.Environment` | ProviderEnvironment | `CK_PaymentProviderConfigurations_Environment_Code` | `Environment IN (1,2)` |
| Central | `payments.PaymentProviderAccounts.Environment` | ProviderEnvironment | `CK_PaymentProviderAccounts_Environment_Code` | `Environment IN (1,2)` |
| Central online | `payments.PaymentTransactions.SourceType` | PaymentTransactionSourceType | `CK_PaymentTransactions_SourceType_Code` | `SourceType IN (1,2)` |
| Branch POS | `payments.PaymentTransactions.SourceType` | Branch PaymentSourceType subset | `CK_PaymentTransactions_SourceType_Code` | `SourceType IN (1)` |
| Central online | `payments.PaymentTransactions.ConfirmationSource` | PaymentConfirmationSource | `CK_PaymentTransactions_ConfirmationSource_Code` | `ConfirmationSource IN (1,2)` |
| Branch POS | `payments.PaymentTransactions.ConfirmationSource` | Branch PaymentConfirmationSource subset | `CK_PaymentTransactions_ConfirmationSource_Code` | `ConfirmationSource IN (1)` |
| Branch POS and Central online | `payments.PaymentTransactions.TransactionStatus` | PaymentTransactionStatus | `CK_PaymentTransactions_TransactionStatus_Code` | `TransactionStatus IN (1,2,3,4,5)` |
| Central | `payments.PaymentAttempts.AttemptStatus` | PaymentAttemptStatus | `CK_PaymentAttempts_AttemptStatus_Code` | `AttemptStatus IN (1,2,3,4,5)` |
| Central | `payments.PaymentProviderEvents.ProcessingStatus` | PaymentProviderEventProcessingStatus | `CK_PaymentProviderEvents_ProcessingStatus_Code` | `ProcessingStatus IN (1,2,3,4,5)` |
| Central | `payments.Refunds.SourceType` | PaymentRefundSourceType | `CK_Refunds_SourceType_Code` | `SourceType IN (1,3,4)`; OnlineOrderReturn=2 is reserved and rejected |
| Branch | `payments.Refunds.SourceType` | PaymentRefundSourceType POS subset | `CK_Refunds_SourceType_Code` | `SourceType IN (1,3)`; online order sources are Central-owned |
| Central and Branch | `payments.Refunds.RefundStatus` | PaymentRefundStatus | `CK_Refunds_RefundStatus_Code` | `RefundStatus IN (1,2,3,4,5,6,7)` |
| Branch request origin and Central copy | `payments.RefundMethodExceptionRequests.RequestStatus` | RefundMethodExceptionRequestStatus | `CK_RefundMethodExceptionRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3)` |
| Central | `payments.RefundMethodExceptionDecisions.Decision` | RefundMethodExceptionDecision | `CK_RefundMethodExceptionDecisions_Decision_Code` | `Decision IN (1,2)` |
| Central | `payments.PaymentReconciliations.ReconciliationStatus` | PaymentReconciliationStatus | `CK_PaymentReconciliations_ReconciliationStatus_Code` | `ReconciliationStatus IN (1,2,3,4,5,6)` |
| Central | `payments.PaymentReconciliationLines.MatchStatus` | PaymentReconciliationMatchStatus | `CK_PaymentReconciliationLines_MatchStatus_Code` | `MatchStatus IN (1,2,3,4,5)` |
| Central | `payments.PaymentReconciliationLines.ResolutionStatus` | PaymentReconciliationResolutionStatus | `CK_PaymentReconciliationLines_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3)` |

### 13.1 Payment code ownership safeguards

1. `PaymentProviderConfigurations.Environment` must equal its referenced `PaymentProviderAccounts.Environment`; the allowlist is a row-local CHECK, while equality is enforced by the composite FK/application contract.
2. Central `PaymentTransactions.SourceType` supports POSInvoice=1 and OnlineOrder=2. Branch Domain `PaymentSourceType` remains POS-only with PosInvoice=1. Do not widen or reuse the Branch enum.
3. Central `PaymentTransactions.ConfirmationSource` supports CashierRecorded=1 and CentralProviderVerified=2. Branch Domain `PaymentConfirmationSource` remains CashierRecorded=1 only.
4. PaymentRefundSourceType is distinct from TD-32G RefundExecutions.SourceType (POSRefund/OnlineOrderRefund). `OnlineOrderReturn=2` remains reserved and rejected until an approved OrderReturns source model exists; `OnlineOrderCancellation=4` is supported through the existing Central OrderCancellationRequests/Decisions workflow.
5. RefundStatus is distinct from PaymentTransactionStatus. Reconciliation MatchStatus is distinct from ResolutionStatus.
6. `PaymentProviderEvents.EventType` is nvarchar, not a tinyint code. `RefundAttempts.AttemptStatus` remains out of scope because RefundAttempts is explicitly unused for customer cash refunds.
7. A valid code CHECK does not authorize a provider event, confirm a payment or execute a refund; signature verification, state transitions and ownership rules remain separate.


## 14. Reconciliation account scope and physical source evidence — 2026-12-03

The Central `payments.PaymentReconciliations` header is account-scoped, consistent with the provider-account identity model in §11:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderAccountId | uniqueidentifier | No | FK → PaymentProviderAccounts; exact merchant/provider account |
| SourceReference | nvarchar(500) | No | Immutable file/API source reference; no credentials or signed secrets |
| SourcePayloadHash | binary(32) | No | SHA-256 of exact imported source bytes |
| SettlementTimeZoneId | nvarchar(100) | No | Source/provider time-zone identifier used to interpret SettlementDate |
| SanitizedImportMetadata | nvarchar(max) | Yes | Validated JSON; sanitized processing metadata only |

Required constraints:
- Remove `PaymentProviderId` from `PaymentReconciliations`; derive provider identity through `PaymentProviderAccounts`.
- Required FK `PaymentProviderAccountId` → `PaymentProviderAccounts`, with restrictive delete behavior.
- Unique `(PaymentProviderAccountId, SettlementReference)`; no global/provider-only settlement-reference uniqueness.
- One reconciliation represents one provider account. A settlement source spanning multiple accounts is split into separate account-scoped reconciliation records.
- Source metadata is immutable after import except for separately audited processing annotations. Never persist secrets, PAN/CVV or reusable credentials.
- `RefundMethodExceptionDecisions.RefundMethodExceptionRequestId` requires a UNIQUE constraint/index, enforcing the already-approved one-final-decision-per-request rule. Reconsideration after rejection requires a new request.

This is a physical documentation reconciliation only. It does not authorize EF mappings, DbContexts, DDL or migrations. Provider-specific settlement formats, signature/reference guarantees, retention/legal policy and SQL Server integration evidence remain separate gates.

## 15. Refund line physical mapping and reserved provider-attempt boundary — 2026-12-03

### 15.1 `payments.RefundLines` — Same database authority as its Refunds parent

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundLineId | uniqueidentifier | No | PK; Guid |
| RefundId | uniqueidentifier | No | Local FK → payments.Refunds |
| SourceLineId | uniqueidentifier | Yes | Correlation GUID for the original invoice/order/return line; no cross-database FK |
| RefundedQuantity | decimal(18,3) | Yes | Optional line-based refunded quantity |
| LineRefundAmount | decimal(18,3) | No | Positive allocated refund amount |
| RowVersion | rowversion | No | Local concurrency token |

Enforce `CK_RefundLines_RefundedQuantity_Positive_WhenPresent` (`RefundedQuantity IS NULL OR RefundedQuantity > 0`) and `CK_RefundLines_LineRefundAmount_Positive` (`LineRefundAmount > 0`). Refund → RefundLines is 1:N when line allocation applies. Add an index on (RefundId). The sum of line refund amounts must equal the parent RefundAmount within the same refund transaction; when a refund is not tied to a source line, use one explicit adjustment line with its reason retained by the owning refund workflow. SourceLineId remains a correlation GUID unless a source line is in the same database and a specific local FK is explicitly approved.

The table exists only in the database that owns the corresponding Refunds row: Branch for POS refund authority and Central for Central-owned online refund approval records where the refund header/lines are persisted. Central approval does not create a second editable Branch payout record; Branch cash-drawer payout remains a separate local transaction and durable acknowledgement.

### 15.2 `payments.RefundAttempts` — explicitly excluded from the initial physical schema

TD-21 §5.3 reserves RefundAttempts only as a proposal for a future provider-initiated financial reversal use case. The approved customer refund workflow is cash-only and does not call a provider refund API/SDK. Therefore RefundAttempts is not created in either database's initial physical schema, has no EF entity/configuration, and is not included in the initial migrations. Reconsider it only after a separately approved external refund-attempt use case, provider contract and idempotency/reconciliation design exist.



## 16. Payments & Refunds FK delete-behavior audit — 2026-12-03

The following matrix enumerates only same-database foreign keys explicitly supported by TD-21, TD-32H and the payment relationship rows in TD-14. Every enumerated FK uses SQL Server `ON DELETE NO ACTION`; any future EF Core relationship configuration must explicitly use `DeleteBehavior.NoAction`. No enumerated Payments & Refunds FK uses cascade, set-null or set-default. Optional FKs remain nullable; NO ACTION prevents deletion of a referenced principal while dependent history exists.

### 16.1 Central provider and reconciliation relationships

| Dependent table / FK | Referenced Central table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `payments.PaymentProviderAccounts.PaymentProviderId` | `payments.PaymentProviders.PaymentProviderId` | Required, single-column | NO ACTION |
| `payments.PaymentProviderConfigurations(PaymentProviderAccountId, Environment)` | `payments.PaymentProviderAccounts(PaymentProviderAccountId, Environment)` | Required composite FK to the approved alternate key | NO ACTION |
| `payments.PaymentProviderEvents.PaymentProviderAccountId` | `payments.PaymentProviderAccounts.PaymentProviderAccountId` | Required, single-column | NO ACTION |
| `payments.PaymentMethods.PaymentProviderAccountId` | `payments.PaymentProviderAccounts.PaymentProviderAccountId` | Optional; populated only for Central provider-integrated methods | NO ACTION |
| `payments.PaymentTransactions.PaymentMethodId` | `payments.PaymentMethods.PaymentMethodId` | Required, Central online transaction and synchronized POS history copy | NO ACTION |
| `payments.PaymentProviders.CreatedByUserId` | `auth.Users.UserId` | Required Central human actor | NO ACTION |
| `payments.PaymentReconciliations.ReviewedByUserId` | `auth.Users.UserId` | Nullable Central reviewer | NO ACTION |
| `payments.RefundMethodExceptionDecisions.DecidedByUserId` | `auth.Users.UserId` | Required Central decision actor | NO ACTION |
| `payments.PaymentTransactions.ConfirmedByEmployeeId` | `org.Employees.EmployeeId` | Nullable Central synchronized POS history only; NULL for Central online transactions | NO ACTION |
| `payments.Refunds.RequestedByEmployeeId` | `org.Employees.EmployeeId` | Nullable Central synchronized POS refund history only | NO ACTION |
| `payments.Refunds.RequestedByUserId` | `auth.Users.UserId` | Nullable Central-owned OnlineOrderCancellation refund only | NO ACTION |
| `payments.RefundMethodExceptionRequests.RequestedByEmployeeId` | `org.Employees.EmployeeId` | Required Central review copy of Branch-origin employee actor | NO ACTION |
| `payments.Refunds.RefundPaymentMethodId` | `payments.PaymentMethods.PaymentMethodId` | Required, Central-owned Online refund aggregate and synchronized POS refund history copy; approved Cash method | NO ACTION |
| `payments.RefundMethodExceptionRequests.RequestedRefundMethodId` | `payments.PaymentMethods.PaymentMethodId` | Required, Central review copy; requested cash payout method only | NO ACTION |
| `payments.RefundMethodExceptionDecisions.ApprovedRefundMethodId` | `payments.PaymentMethods.PaymentMethodId` | Nullable; populated for an approved decision | NO ACTION |
| `payments.PaymentTransactions.PaymentProviderAccountId` | `payments.PaymentProviderAccounts.PaymentProviderAccountId` | Optional; Central provider-integrated online transactions only | NO ACTION |
| `payments.PaymentAttempts.PaymentTransactionId` | `payments.PaymentTransactions.PaymentTransactionId` | Required, single-column; Central online | NO ACTION |
| `payments.PaymentAttempts.PaymentProviderAccountId` | `payments.PaymentProviderAccounts.PaymentProviderAccountId` | Optional; provider-integrated attempts only | NO ACTION |
| `payments.PaymentReconciliations.PaymentProviderAccountId` | `payments.PaymentProviderAccounts.PaymentProviderAccountId` | Required, single-column | NO ACTION |
| `payments.PaymentReconciliationLines.PaymentReconciliationId` | `payments.PaymentReconciliations.PaymentReconciliationId` | Required, single-column | NO ACTION |
| `payments.PaymentReconciliationLines.PaymentTransactionId` | Central `payments.PaymentTransactions.PaymentTransactionId` | Nullable; populated only when a provider settlement line is matched to its Central online payment transaction; NULL for unmatched/unresolved rows | NO ACTION |

Central `payments.PaymentTransactions` contains Central-owned online transactions and synchronized POS history. Every Central row is scoped to its responsible `BranchId` and exposes `SourceBranchId` plus `SourceRecordId`; `AK_PaymentTransactions_SourceBranch_SourceRecord` is unique on `(SourceBranchId, SourceRecordId)`. For an online authority row, `SourceRecordId = PaymentTransactionId`; for a POS projection, `SourceRecordId` is the original Branch PaymentTransactionId. `SourceBranchId` equals the assigned/owning BranchId in both cases. Central synchronized `SalePaymentAllocations` and `RefundTenderAllocations` reference this alternate key with Branch-scoped composite FKs. A source GUID is never resolved by PaymentTransactionId alone, and no cross-database FK is created.

Provider accounts are deactivated rather than deleted after dependent configuration, method, transaction, attempt, event or reconciliation history exists. The composite configuration FK also enforces that the configuration Environment matches its owning account's Environment.

### 16.2 Refund aggregate and approval relationships

| Dependent table / FK | Referenced table / key | Nullability / shape | Delete behavior |
|---|---|---|---|
| `payments.RefundLines.RefundId` | Same-authority `payments.Refunds.RefundId` | Branch: required single-column; all Central rows: `(SourceBranchId, RefundId)` → `(SourceBranchId, SourceRecordId)` | NO ACTION |
| `payments.RefundTenderAllocations.RefundId` | Same-authority `payments.Refunds` | Branch: required local single-column FK; Central: required `(SourceBranchId, RefundId)` → `(SourceBranchId, SourceRecordId)` | NO ACTION |
| Central `payments.RefundTenderAllocations(SourceBranchId, OriginalPaymentTransactionId)` | Central `payments.PaymentTransactions(SourceBranchId, SourceRecordId)` | Required composite FK for Central online authority and synchronized POS history | NO ACTION |
| Branch `payments.RefundTenderAllocations.OriginalPaymentTransactionId` | Branch `payments.PaymentTransactions.PaymentTransactionId` | Required local single-column FK | NO ACTION |
| `payments.RefundMethodExceptionDecisions.RefundMethodExceptionRequestId` | Central review copy of `payments.RefundMethodExceptionRequests.RefundMethodExceptionRequestId` | Required, single-column and UNIQUE; exactly one final decision | NO ACTION |

Branch-local payment-method relationships use the same stable `PaymentMethodId` as the approved read-only Branch projection and are enforced only inside Branch: `PaymentTransactions.PaymentMethodId`, `Refunds.RefundPaymentMethodId`, and `RefundMethodExceptionRequests.RequestedRefundMethodId` reference Branch `payments.PaymentMethods(PaymentMethodId)` with NO ACTION. Original tender methods are derived from each RefundTenderAllocations row's PaymentTransactions principal; no OriginalPaymentMethodId is stored. The Central review copy uses its own local PaymentMethods FK. No cross-database FK is created.

Only Branch-local `RefundExecutions.CashDrawerTransactionId` is a local FK and uses NO ACTION. `RefundExecutions.RefundId` is a correlation GUID with no local FK: Branch executes Central-approved Online refunds using the same RefundId while the Refunds aggregate remains in Central, so a row-conditional local FK to a local Refunds row is not expressible in SQL Server and would reject every Online execution. `ExecutedByEmployeeId` is a Central Employee GUID correlation validated against the authenticated BranchEmployeeSession and active `org.BranchAccessSnapshotEmployees` snapshot entry; it is not a FK because Branch has no `org.Employees` master/projection table. No cross-database FK is introduced for Central approval commands, synchronized POS refund copies, online order/source IDs, or Branch-origin GUIDs.

### 16.3 Explicit non-FK boundaries

The following identifiers remain correlations or logical references and are not promoted to physical FKs by column name alone:

- `PaymentProviderEvents` transaction references resolved through provider references; no direct PaymentTransaction FK is specified.
- `RefundMethodExceptionRequests.RefundId`, source invoice/order/return identifiers, `Refunds.SourceTransactionId`, and `RefundLines.SourceLineId` where their target is in another database or is polymorphic.
- Branch `PaymentMethods.PaymentProviderAccountId` remains a Central GUID correlation and is not a Branch FK. POS `SalePaymentAllocations.PaymentMethodId` is handled by the Branch and Central POS-history local FK matrix in TD-32G §18; it is not a cross-database relationship.

`RefundAttempts` remains excluded from the initial physical schema and has no FK or delete action. It must not be added to either database until a separate provider-initiated reversal use case is approved.

### 16.4 Retention and implementation boundary

Payment transactions, provider events, attempts, reconciliation evidence, refund headers/lines, exception requests/decisions and cash execution evidence are retained as financial/audit history. Corrections use approved state transitions, compensating records or reconciliation outcomes; they do not physically delete parent financial records. NO ACTION is the database safeguard and does not replace authorization, immutable-history rules, idempotency, refund caps, concurrency control or transaction boundaries.

This closes the documentation-level delete-action mapping for the enumerated Payments & Refunds relationships only. It does not prove generated SQL, deployed constraints, EF Core mappings, provider integration or SQL Server concurrency behavior. Final Central/Branch projection parity and whole-package reconciliation remain open. No EF Core mapping, DbContext, DDL or migration is authorized by this section.

## 17. Central payment/refund source identity and tender-allocation physical mapping — 2026-12-05

Central stores both Central-owned online payment/refund records and immutable Branch-origin POS history. The common Branch-scoped identity prevents collisions between identical Branch GUIDs and prevents a POS source GUID from being mistaken for a Central-generated primary key.

### 17.1 Central `payments.PaymentTransactions` source identity

Add the following Central-only projection columns:

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SourceBranchId | uniqueidentifier | No | Responsible/owning Branch; equals BranchId for online orders and authenticated source Branch for POS projections |
| SourceRecordId | uniqueidentifier | No | Online authority row: equals Central PaymentTransactionId; POS projection: original Branch PaymentTransactionId |

- Add alternate key `AK_PaymentTransactions_SourceBranch_SourceRecord` on `(SourceBranchId, SourceRecordId)`.
- Central online rows keep their Central-generated PaymentTransactionId as the local PK and set SourceRecordId to that same GUID. Their SourceBranchId is the BranchId on the owning online Order.
- Central synchronized POS rows keep their Central-generated PaymentTransactionId as the local PK, but SourceRecordId is the original Branch PaymentTransactionId and SourceBranchId is the authenticated origin Branch. Do not overwrite the Central PK or the original source GUID.
- `SourceType` remains POSInvoice=1 / OnlineOrder=2 in Central and POS-only=1 in Branch. `SourceTransactionId` remains typed by SourceType: Branch POS resolves to its local SalesInvoices row; Central online resolves to Central online.Orders; Central POS projection resolves to the matching Central SalesInvoices projection using SourceBranchId. Validate this typed source relation in the owning transaction/synchronization handler; do not add one polymorphic FK or infer source type from GUID.
- Branch `PaymentTransactions.SourceTransactionId` has a required local NO ACTION FK to `sales.SalesInvoices.SalesInvoiceId`. Central's typed source validation must also verify that the referenced invoice/order belongs to the same BranchId and matches the SourceType.

### 17.2 Central synchronized POS tender allocations

- Central `sales.SalePaymentAllocations` retains its Branch `SourceBranchId` and original `PaymentTransactionId`. Add the required Central-local composite NO ACTION FK `(SourceBranchId, PaymentTransactionId)` → `payments.PaymentTransactions(SourceBranchId, SourceRecordId)`. This applies only to the synchronized POS-history copy; Branch retains the existing single-column FK.
- The composite FK ensures the allocation references the exact POS tender from the same Branch. It cannot accidentally resolve to a Central online transaction or a POS transaction from another Branch.

### 17.3 `payments.RefundTenderAllocations` physical mapping

The logical table in TD-21 is created in Branch for POS refund authority and in Central for Central-owned refund authority plus synchronized POS history. Central `payments.Refunds` must expose `SourceBranchId` (NOT NULL, the owning/fulfillment BranchId) and `SourceRecordId` (NOT NULL; equals the Central RefundId for Central-owned rows and the original Branch RefundId for synchronized POS history), with alternate key `AK_Refunds_SourceBranch_SourceRecord` on `(SourceBranchId, SourceRecordId)`. Central `payments.RefundLines` and `payments.RefundTenderAllocations` carry the same `SourceBranchId`; their `RefundId` columns retain the source RefundId and reference the parent through the composite key. Add `SourceRecordId` to Central RefundLines and RefundTenderAllocations for the common projection identity contract (Central-owned row: local PK; synchronized POS row: original Branch row GUID). Add the following Central-only identity columns to RefundTenderAllocations:

| Central physical table | Added column | SQL Server type | Null | Rule |
|---|---|---|---:|---|
| `payments.Refunds` | SourceBranchId | uniqueidentifier | No | Owning/fulfillment BranchId |
| `payments.Refunds` | SourceRecordId | uniqueidentifier | No | Central authority row: RefundId; POS history: original Branch RefundId |
| `payments.RefundLines` | SourceBranchId | uniqueidentifier | No | Must equal parent Refunds.SourceBranchId |
| `payments.RefundLines` | SourceRecordId | uniqueidentifier | No | Central authority row: RefundLineId; POS history: original Branch RefundLineId |
| `payments.RefundTenderAllocations` | SourceBranchId | uniqueidentifier | No | Must equal parent Refunds.SourceBranchId |
| `payments.RefundTenderAllocations` | SourceRecordId | uniqueidentifier | No | Central authority row: RefundTenderAllocationId; POS history: original Branch RefundTenderAllocationId |



- Central alternate key: `AK_RefundTenderAllocations_SourceBranch_SourceRecord` on `(SourceBranchId, SourceRecordId)`.
- Branch `RefundTenderAllocations.RefundId` → Branch `Refunds.RefundId` and `OriginalPaymentTransactionId` → Branch `PaymentTransactions.PaymentTransactionId` are required local NO ACTION FKs.
- Central `RefundTenderAllocations` uses required composite NO ACTION FKs: `(SourceBranchId, RefundId)` → Central `Refunds(SourceBranchId, SourceRecordId)` and `(SourceBranchId, OriginalPaymentTransactionId)` → Central `PaymentTransactions(SourceBranchId, SourceRecordId)`.
- For Central online authority rows, SourceBranchId is the BranchId assigned to the order, and SourceRecordId equals the Central allocation row's RefundTenderAllocationId; OriginalPaymentTransactionId is the Central PaymentTransactions PK, which is also its SourceRecordId. For synchronized POS rows, SourceBranchId is the authenticated source Branch and SourceRecordId / OriginalPaymentTransactionId preserve the original Branch GUIDs.
- Add unique key `AK_RefundTenderAllocations_Refund_Tender` on `(SourceBranchId, RefundId, OriginalPaymentTransactionId)` in Central and unique `(RefundId, OriginalPaymentTransactionId)` in Branch. This enforces one allocation per refund/tender while retaining the Branch scope in Central.
- `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` remains required. Index the tender lookup tuple `(SourceBranchId, OriginalPaymentTransactionId)` in Central and `OriginalPaymentTransactionId` in Branch for cap checks.
- Every refund allocation and its parent Refund must share the same SourceBranchId. Transactional validation additionally proves that the original tender belongs to the same invoice/order payment set, is successful, has matching currency, and has remaining refundable capacity.

### 17.4 Refund source typing and unsupported OnlineOrderReturn boundary

`Refunds.SourceTransactionId` and `RefundLines.SourceLineId` remain typed correlation GUIDs because the source target depends on Refunds.SourceType; one generic FK would be incorrect. The source resolver must enforce:

| Refunds.SourceType | Source header | RefundLines.SourceLineId target | First-release status |
|---|---|---|---|
| POSReturn=1 | Branch SalesReturns / matching Central POS SalesReturns projection | SalesReturnLines / matching Central projection | Supported |
| OnlineOrderReturn=2 | No approved OrderReturns header/line model exists | No approved OrderReturnLines target exists | Reserved; rejected in first release |
| PaidInvoiceCancellation=3 | Original POS SalesInvoices row / matching Central projection, plus approved InvoiceCancellationRequest/Decision workflow | Original SalesInvoiceLines row / matching Central projection | Supported |
| OnlineOrderCancellation=4 | Central `online.Orders` row plus its approved `OrderCancellationRequests` / `OrderCancellationDecisions` workflow | `online.OrderLines` restricted to approved `OrderCancellationDecisionLines` | Supported; Central-owned refund, Branch cash handover/execution |

The source resolver must validate SourceType, SourceBranchId, source GUID, line ownership and cancellation/return eligibility inside the same transaction that creates the Refund and its child rows. `OnlineOrderReturn=2` remains a stable reserved registry assignment but is excluded by the first-release `CK_Refunds_SourceType_Code` predicate. Do not point it to online.Orders, OrderCancellationRequests or POS SalesReturns. A future online-return feature requires a separately approved source header/line model and a new physical mapping.

This mapping is a physical design contract only. It does not claim deployed constraints or SQL Server runtime evidence; dedicated SQL Server 2025 positive/negative tests are still required before physical-schema approval.

### 17.5 Payment/refund actor identity and channel-specific FK/correlation rules

Central and Branch actor fields are not interchangeable. The identity namespace is determined by the authoritative workflow and the actor field's type; never point a Branch EmployeeId at auth.Users.

**Central-local actor FKs (all ON DELETE NO ACTION):**
- PaymentProviders.CreatedByUserId → auth.Users.UserId (required).
- PaymentReconciliations.ReviewedByUserId → auth.Users.UserId (nullable).
- RefundMethodExceptionDecisions.DecidedByUserId → auth.Users.UserId (required).
- PaymentTransactions.ConfirmedByEmployeeId → org.Employees.EmployeeId (nullable; populated only on synchronized POS history, NULL on Central online-provider rows).
- Refunds.RequestedByEmployeeId → org.Employees.EmployeeId (nullable; populated only on synchronized POS refund history).
- Refunds.RequestedByUserId → auth.Users.UserId (nullable; populated only on Central-owned OnlineOrderCancellation refunds, using the Central cancellation decision actor).
- RefundMethodExceptionRequests.RequestedByEmployeeId → org.Employees.EmployeeId (required on the Central review copy; original Branch employee identity is preserved).

**Branch actor validation (no local Employee FK):**
- PaymentTransactions.ConfirmedByEmployeeId is required for a confirmed cashier-recorded POS transaction.
- Refunds.RequestedByEmployeeId is required for Branch POS refund authority.
- RefundMethodExceptionRequests.RequestedByEmployeeId is required for the Branch-origin cash-exception request.
- RefundExecutions.ExecutedByEmployeeId is required for cash handover.
- Each value must equal the authenticated org.BranchEmployeeSessions.EmployeeId and be active in the same current org.BranchAccessSnapshotEmployees snapshot. Validate employee status, Branch scope, session validity and permission in the same command transaction. Branch has no org.Employees master table; these are Central Employee GUID correlations, not Branch FKs.
- Central synchronized POS rows preserve the Branch EmployeeId and use the Central-local org.Employees.EmployeeId FK listed above. They never use a Central auth.Users FK for a Branch EmployeeId.

**Refund actor representation:**
- Branch payments.Refunds stores RequestedByEmployeeId for POSReturn/PaidInvoiceCancellation and does not store RequestedByUserId.
- Central synchronized POS Refunds rows store RequestedByEmployeeId and leave RequestedByUserId NULL.
- Central-owned OnlineOrderCancellation=4 Refunds rows store RequestedByUserId (the Central OrderCancellationDecisions.DecidedByUserId) and leave RequestedByEmployeeId NULL.
- Branch physical `Refunds.RequestedByEmployeeId` is NOT NULL and `RequestedByUserId` is not mapped. Branch `RefundMethodExceptionRequests.RequestedByEmployeeId` and `RefundExecutions.ExecutedByEmployeeId` are NOT NULL. Central `Refunds.RequestedByEmployeeId` and `RequestedByUserId` are both nullable alternatives; Central `RefundMethodExceptionRequests.RequestedByEmployeeId` is NOT NULL.
- Add `CK_Refunds_RequestedByActor_Representation` in Central with the exact predicate `((SourceType IN (1,3) AND RequestedByEmployeeId IS NOT NULL AND RequestedByUserId IS NULL) OR (SourceType = 4 AND RequestedByEmployeeId IS NULL AND RequestedByUserId IS NOT NULL))`. POSReturn/PaidInvoiceCancellation use the employee actor; OnlineOrderCancellation uses the Central user actor. OnlineOrderReturn=2 remains rejected by the separate SourceType CHECK.
- No System/Service actor is accepted in these required financial actor fields. Online cancellation refunds use the human Central decision actor; provider/reconciliation configuration actions use an authenticated Central user.

No cross-database FK is created. Branch employee identity remains authenticated provenance, and Central user/employee FKs are only to Central-owned principals.

## 18. Payments and Refunds row-local CHECK constraints — 2026-12-05

The following deterministic row-local checks complete the F-47-06 design mapping. Code allowlists remain in §13; RefundLines positive checks remain in §15.1; RefundTenderAllocations positive allocation remains in §17.3. `PaymentProviderAccounts.Environment` already has `CK_PaymentProviderAccounts_Environment_Code` in §13 and must not receive a duplicate non-code check.

| Owning database | Physical field | Required named CHECK | Exact predicate |
|---|---|---|---|
| Central and Branch | `payments.PaymentTransactions.Amount` | `CK_PaymentTransactions_Amount_Positive` | `Amount > 0` |
| Central | `payments.PaymentAttempts.AttemptNumber` | `CK_PaymentAttempts_AttemptNumber_Positive` | `AttemptNumber > 0` |
| Central and Branch | `payments.Refunds.RefundAmount` | `CK_Refunds_RefundAmount_Positive` | `RefundAmount > 0` |
| Central | `payments.PaymentProviderConfigurations.EffectiveToUtc` | `CK_PaymentProviderConfigurations_EffectivePeriod_Valid` | `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc` |
| Central | `payments.PaymentReconciliationLines.ProviderAmount/SystemAmount` | `CK_PaymentReconciliationLines_Amounts_NonNegative` | `ProviderAmount >= 0 AND (SystemAmount IS NULL OR SystemAmount >= 0)` |
| Central | `payments.PaymentReconciliationLines.DifferenceAmount` | `CK_PaymentReconciliationLines_DifferenceAmount_Consistent` | `DifferenceAmount = ProviderAmount - COALESCE(SystemAmount, 0)` |
| Central | `payments.RefundMethodExceptionDecisions.ApprovedRefundMethodId` | `CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation` | `((Decision = 1 AND ApprovedRefundMethodId IS NOT NULL) OR (Decision = 2 AND ApprovedRefundMethodId IS NULL))` |
| Central | `payments.Refunds.RequestedByEmployeeId/RequestedByUserId` | `CK_Refunds_RequestedByActor_Representation` | `((SourceType IN (1,3) AND RequestedByEmployeeId IS NOT NULL AND RequestedByUserId IS NULL) OR (SourceType = 4 AND RequestedByEmployeeId IS NULL AND RequestedByUserId IS NOT NULL))` |

**Predicate boundaries:**
- `PaymentProviderAccounts.Environment IN (1,2)` is already enforced by `CK_PaymentProviderAccounts_Environment_Code`; it is a code allowlist, not an unnamed predicate.
- Effective-period overlap for one provider account is cross-row and remains a Central serializable/range-locking transaction rule. The CHECK only rejects an invalid single-row end before its start.
- Reconciliation line amounts permit zero because MissingInProvider may have ProviderAmount=0 and MissingInSystem may have SystemAmount=NULL. DifferenceAmount is always ProviderAmount minus COALESCE(SystemAmount,0); reconciliation header totals and line-sum equality remain transaction/application invariants.
- RefundMethodExceptionDecisions uses Approve=1 and Reject=2. A rejected decision must not carry an ApprovedRefundMethodId; an approved decision must carry the approved Cash method FK.
- The Refunds actor CHECK enforces the channel-specific representation from §17.5. It does not replace the Central auth.Users/org.Employees FKs or Branch session/snapshot validation.

These are row-local constraints only. Per-tender refund caps, refund/line aggregate totals, payment-provider environment matching, reconciliation totals and CentralCommandId requirement for POS refunds with electronic tenders remain explicit composite-FK or transaction/application contracts.

## 19. Provider and settlement payload format/version/size contract — 2026-12-05

| Table | Physical additions | Null | Contract |
|---|---|---:|---|
| `payments.PaymentProviders` | `SupportedCurrenciesSchemaVersion smallint` | Yes | NULL iff SupportedCurrencies is NULL; otherwise 1 |
| `payments.PaymentProviderConfigurations` | `PublicConfigurationSchemaVersion smallint` | Yes | NULL iff PublicConfiguration is NULL; otherwise 1 |
| `payments.PaymentProviderEvents` | `PayloadFormat nvarchar(10)`, `AdapterSchemaVersion nvarchar(40)`, `ProviderSchemaVersion nvarchar(40)` | Format/Adapter version No; provider version Yes | Format JSON/XML/TEXT; adapter schema version required; provider version retained when present |
| `payments.PaymentReconciliations` | `ImportMetadataSchemaVersion smallint` | Yes | NULL iff SanitizedImportMetadata is NULL; otherwise 1 |

### 19.1 Exact SQL Server 2025 CHECK predicates

| Table | Named CHECK | Exact predicate |
|---|---|---|
| `payments.PaymentProviders` | `CK_PaymentProviders_SupportedCurrencies_Representation` | `(SupportedCurrencies IS NULL AND SupportedCurrenciesSchemaVersion IS NULL) OR (SupportedCurrencies IS NOT NULL AND SupportedCurrenciesSchemaVersion = 1 AND ISJSON(SupportedCurrencies, ARRAY) = 1 AND DATALENGTH(SupportedCurrencies) <= 4096)` |
| `payments.PaymentProviderConfigurations` | `CK_PaymentProviderConfigurations_PublicConfiguration_Representation` | `(PublicConfiguration IS NULL AND PublicConfigurationSchemaVersion IS NULL) OR (PublicConfiguration IS NOT NULL AND PublicConfigurationSchemaVersion = 1 AND ISJSON(PublicConfiguration, OBJECT) = 1 AND DATALENGTH(PublicConfiguration) <= 16384)` |
| `payments.PaymentProviderEvents` | `CK_PaymentProviderEvents_PayloadFormat_Code` | `PayloadFormat IN ('JSON','XML','TEXT')` |
| `payments.PaymentProviderEvents` | `CK_PaymentProviderEvents_SanitizedPayload_Representation` | `(SanitizedPayload IS NULL OR DATALENGTH(SanitizedPayload) <= 65536) AND (PayloadFormat <> 'JSON' OR SanitizedPayload IS NULL OR ISJSON(SanitizedPayload, OBJECT) = 1)` |
| `payments.PaymentProviderEvents` | `CK_PaymentProviderEvents_AdapterSchemaVersion_Valid` | `LEN(LTRIM(RTRIM(AdapterSchemaVersion))) > 0 AND (ProviderSchemaVersion IS NULL OR LEN(LTRIM(RTRIM(ProviderSchemaVersion))) > 0)` |
| `payments.PaymentReconciliations` | `CK_PaymentReconciliations_ImportMetadata_Representation` | `(SanitizedImportMetadata IS NULL AND ImportMetadataSchemaVersion IS NULL) OR (SanitizedImportMetadata IS NOT NULL AND ImportMetadataSchemaVersion = 1 AND ISJSON(SanitizedImportMetadata, OBJECT) = 1 AND DATALENGTH(SanitizedImportMetadata) <= 16384)` |

### 19.2 Validation, ingress and redaction contract

- `SupportedCurrencies` is a JSON ARRAY of unique three-letter ISO 4217 currency codes. Version 1 schema validation is application-owned; SQL Server enforces JSON array syntax, version pairing and the 4,096-byte UTF-16 storage bound.
- `PublicConfiguration` is a JSON OBJECT validated against the selected provider adapter's version-1 allowlisted public schema, maximum 16,384 bytes. It must never contain credential values, webhook secrets, PAN/CVV, authentication tokens or signed request material. Only protected secret references remain in the separate secret-reference columns.
- `PaymentProviderEvents.PayloadFormat` describes the provider-native received format. JSON must be an object and is checked by ISJSON; XML and TEXT are not forced through JSON validation and are accepted only by an adapter that explicitly supports them. `AdapterSchemaVersion` identifies the application adapter's sanitized event-envelope schema; `ProviderSchemaVersion` records the provider-declared version when supplied.
- The raw webhook body is limited to 262,144 bytes at the HTTP ingress boundary before buffering or parsing. Oversized bodies are rejected, never truncated. `PayloadHash` is SHA-256 of the exact received raw bytes; `SanitizedPayload` is a separate redacted representation limited to 65,536 bytes.
- Sanitization removes cardholder data, PAN/CVV, bearer tokens, API keys, webhook signatures/secrets, authentication headers, credentials and unrelated personal data before persistence. Store only the minimum event identifiers, status, currency, amount, timestamps and provider references needed for idempotency, audit and reconciliation.
- `SanitizedImportMetadata` is a version-1 JSON OBJECT, maximum 16,384 bytes, containing parser/adapter metadata only. `SourcePayloadHash` remains SHA-256 of exact imported source bytes. Do not persist raw settlement files or credential-bearing source rows in this metadata field.
- Any malformed JSON, wrong JSON root, unsupported adapter/schema version, unsupported format, invalid provider-specific schema or exceeded size limit is rejected before persistence/processing; no silent truncation or fallback to a different schema version.
- Retention and redaction of sanitized payloads follow the approved legal retention/privacy matrix. A payload hash is retained as integrity evidence; it is not a reason to retain raw secrets or cardholder data.

These limits use SQL Server `DATALENGTH` (bytes) for NVARCHAR storage. The HTTP ingress raw-body limit is enforced before SQL persistence and is not represented as a row-local CHECK.
