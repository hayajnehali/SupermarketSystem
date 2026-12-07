# TD-21 — Detailed Logical Schema: Payments, Refunds and Reconciliation

**Version:** 0.1  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Cash and electronic payment methods, online payment provider configuration, POS transactions using an independent bank POS terminal with cashier-recorded outcomes, online payment transactions, provider attempts/events, customer cash-only refunds and Central approval for cash refunds against electronically paid transactions.  
**Depends on:** Approved BRS Unit 07, PMT-01–PMT-16, P11–P20, approved online checkout/payment rules, TD-03, TD-04, TD-05, TD-09, TD-12, TD-13 and TD-14.

> This is a logical/physical schema proposal, not executable DDL, EF Core code or a migration. Provider selection and exact provider API are not invented. Tax/e-invoicing remain placeholders only.

## 1. Payment invariants

1. Every PK is application-generated UUID v4 (`Guid` / SQL Server `uniqueidentifier`); no integer identity PK.
2. Monetary values use `decimal(18,3)` for JOD storage and internal calculations. Final JOD invoice amounts are rounded once to two decimals using `MidpointRounding.AwayFromZero`; no intermediate monetary rounding is permitted, per TD-31.
3. An online electronic payment is successful only after trusted server-side provider verification/callback. A POS bank-terminal payment is not integrated: the cashier operates the bank terminal independently and records its successful result in POS. The system records the cashier's confirmation, not a bank-verified callback.
4. An invoice/order cannot be marked paid or completed while any required payment remains pending, failed or unconfirmed.
5. One invoice may have multiple payment allocations. Confirmed allocations must cover the entire invoice amount; no credit balance or unpaid remainder is created.
6. Full and partial refunds are allowed. Cumulative successful refunds cannot exceed the amount successfully paid on the original payment transaction.
7. All customer refunds are paid in cash from the Branch cash drawer, regardless of the original tender method. If the original payment included an electronic tender, the cash refund requires prior Central approval and a recorded reason. The original payment transactions remain linked for refund-limit enforcement and audit.
8. Payment, invoice/order, return and refund statuses are independent. A partial/pending/failed refund is not reported as completed.
9. Payment and refund operations are idempotent. Duplicate callbacks, retries or repeated user requests cannot create duplicate financial effects.
10. No PAN, CVV, full card number, provider secret or reusable credential is stored in application database rows. Use provider tokens and protected secret references.

## 2. Ownership and placement

| Table | Central DB | Each Branch DB |
|---|---|---|
| PaymentProviders, PaymentProviderAccounts, PaymentProviderConfigurations | Authoritative for online payments | No provider secrets/configuration authority |
| Independent POS bank terminal | No integration/configuration | No integration/configuration; operated manually outside the application |
| PaymentMethods | Authoritative | Approved read-only method projection |
| PaymentTransactions | Authoritative for online orders; consolidated history for POS | Authoritative POS transaction record |
| PaymentAttempts | Authoritative online provider attempt history | Not used for independent POS bank-terminal transactions |
| PaymentProviderEvents | Authoritative online webhook/callback inbox | No |
| Refunds | Central authority for Online; read-only synchronized history for POS | Branch authority for POS refunds and cash execution; Online refunds are Central-approved and Branch-executed using the same RefundId |
| RefundLines | Same authority as Refunds | Same |
| RefundExecutions | No separate execution table; Central consumes the Branch acknowledgement in the Refund workflow | Branch cash handover execution authority |
| RefundAttempts | Reserved schema proposal only; not used for customer cash refunds | No customer refund provider execution |
| RefundMethodExceptionRequests | Central review copy | Branch request origin where initiated at POS |
| RefundMethodExceptionDecisions | Authoritative | No |
| PaymentReconciliations, PaymentReconciliationLines | Authoritative | No |

POS and online transaction records preserve their source GUIDs when synchronized. Provider events and external references are correlated by GUID/string identifiers; no cross-database FK is created.

## 3. Providers and payment methods

### 3.1 `payments.PaymentProviders` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderId | uniqueidentifier | No | PK; UUID v4 |
| ProviderCode | nvarchar(50) | No | Unique stable code |
| Name | nvarchar(150) | No | Provider display name |
| ProviderStatus | tinyint | No | Pending / Active / Suspended |
| SupportedCurrencies | nvarchar(max) | Yes | JSON array of ISO 4217 currency codes; max 4,096 bytes |
| SupportedCurrenciesSchemaVersion | smallint | Yes | Required value 1 when SupportedCurrencies is present; NULL otherwise |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique ProviderCode.
- `CK_PaymentProviders_SupportedCurrencies_Representation`: SupportedCurrencies is NULL with version NULL, or a JSON ARRAY with SchemaVersion=1 and DATALENGTH <= 4,096 bytes. Application validation requires unique supported ISO 4217 currency codes; only configured currencies can be used.
- Provider status controls new payment initiation; historical transactions remain available.

### 3.1.1 `payments.PaymentProviderAccounts` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderAccountId | uniqueidentifier | No | PK; UUID v4 |
| PaymentProviderId | uniqueidentifier | No | FK → PaymentProviders |
| AccountCode | nvarchar(80) | No | Stable internal account key |
| Environment | tinyint | No | Sandbox=1 / Production=2 |
| MerchantAccountReference | nvarchar(150) | Yes | Optional non-secret provider merchant/account identifier |
| IsActive | bit | No | Controls new payment initiation |
| CreatedAtUtc | datetime2(3) | No | UTC |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and account boundary**
- Unique (PaymentProviderId, AccountCode); filtered unique (PaymentProviderId, Environment, MerchantAccountReference) WHERE MerchantAccountReference IS NOT NULL.
- Alternate key (PaymentProviderAccountId, Environment) supports the configuration composite FK and ensures the configuration environment matches its account.
- PaymentProviderEvents stores PaymentProviderAccountId NOT NULL and unique (PaymentProviderAccountId, ProviderEventId); do not duplicate PaymentProviderId on provider events.
- Provider idempotency keys and external transaction references are unique within PaymentProviderAccountId, not globally across unrelated merchant accounts; filtered indexes apply only to provider-integrated rows where PaymentProviderAccountId IS NOT NULL.
- Deactivate rather than delete an account after any configuration, payment, event, attempt or reconciliation record references it.

### 3.2 `payments.PaymentProviderConfigurations` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderConfigurationId | uniqueidentifier | No | PK; UUID v4 |
| PaymentProviderAccountId | uniqueidentifier | No | FK → PaymentProviderAccounts |
| Environment | tinyint | No | Must match the owning provider account environment |
| PublicConfiguration | nvarchar(max) | Yes | JSON object of validated non-secret settings; max 16,384 bytes |
| PublicConfigurationSchemaVersion | smallint | Yes | Required value 1 when PublicConfiguration is present; NULL otherwise |
| CredentialSecretReference | nvarchar(300) | No | Reference to protected secret store |
| WebhookSecretReference | nvarchar(300) | Yes | Reference to protected webhook secret |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current config |
| UpdatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Composite FK (PaymentProviderAccountId, Environment) → PaymentProviderAccounts(PaymentProviderAccountId, Environment); do not retain a standalone PaymentProviderId because provider identity is derived through the account.
- Enforce `CK_PaymentProviderConfigurations_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`).
- Enforce `CK_PaymentProviderConfigurations_PublicConfiguration_Representation`: PublicConfiguration is NULL with version NULL, or a JSON OBJECT with SchemaVersion=1 and DATALENGTH <= 16,384 bytes. Application validation applies the provider adapter's version-1 schema and allowlisted public keys.
- Unique (PaymentProviderAccountId, EffectiveFromUtc); effective periods for one account cannot overlap.
- Never store actual secret values in SQL. Rotate by creating a new configuration version and protected secret reference.

### 3.3 `payments.PaymentMethods` — Central; Branch projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentMethodId | uniqueidentifier | No | PK; UUID v4 |
| PaymentMethodCode | nvarchar(40) | No | Unique stable code |
| Name | nvarchar(120) | No | Display name |
| MethodType | tinyint | No | Cash / Electronic |
| PaymentProviderAccountId | uniqueidentifier | Yes | FK → PaymentProviderAccounts for online provider-integrated electronic methods; null for cash and independent POS bank-terminal methods |
| IntegrationMode | tinyint | No | CashierRecorded / CentralProvider; identifies whether the tender is manually confirmed at POS or integrated with a Central online provider |
| IsAllowedOffline | bit | No | Centrally approved Offline capability |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Unique PaymentMethodCode.
- Cash does not require a provider and uses CashierRecorded confirmation.
- POS bank-card methods use CashierRecorded integration mode and do not reference a PaymentProvider.
- Online electronic methods use CentralProvider integration mode and require an active PaymentProviderAccount.
- Branch cannot convert an independently operated POS bank terminal into a provider-integrated method by local configuration.
- Offline use is controlled centrally; no Branch can enable an otherwise disallowed method.

## 4. Payment transactions and attempts

### 4.1 `payments.PaymentTransactions` — Branch for POS; Central for online orders

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentTransactionId | uniqueidentifier | No | PK; UUID v4 |
| PaymentMethodId | uniqueidentifier | No | Approved method GUID |
| PaymentProviderAccountId | uniqueidentifier | Yes | FK → Central PaymentProviderAccounts for provider-integrated online method; null for cash and independent POS bank-terminal method |
| SourceType | tinyint | No | POSInvoice / OnlineOrder |
| SourceTransactionId | uniqueidentifier | No | Invoice or Order GUID |
| BranchId | uniqueidentifier | Yes | Branch origin for POS; central reference for online fulfillment branch |
| Amount | decimal(18,3) | No | Positive requested amount |
| CurrencyCode | char(3) | No | JOD or configured currency |
| TransactionStatus | tinyint | No | Initiated=1 / Pending=2 / Confirmed=3 / Failed=4 / Cancelled=5; CHECK TransactionStatus IN (1,2,3,4,5) |
| ExternalReference | nvarchar(150) | Yes | Online provider transaction reference or manually entered bank-terminal receipt/reference for POS card payment |
| IdempotencyKey | uniqueidentifier | No | Stable operation identity |
| InitiatedAtUtc | datetime2(3) | No | UTC |
| ConfirmedAtUtc | datetime2(3) | Yes | UTC when confirmation was recorded; for POS bank-terminal tender this is the cashier-recorded confirmation time, not a provider callback time |
| ConfirmationSource | tinyint | No | CashierRecorded / CentralProviderVerified |
| ConfirmedByEmployeeId | uniqueidentifier | Yes | Required for Branch POS cashier-recorded confirmation; null for Central provider verification |
| FailureCode | nvarchar(80) | Yes | Provider/internal failure code |
| FailureDescription | nvarchar(500) | Yes | Sanitized failure description |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique IdempotencyKey within its transaction authority.
- Unique filtered (PaymentProviderAccountId, ExternalReference) for provider-integrated online rows when ExternalReference is non-null. POS cashier-recorded references use the Branch-local uniqueness boundary.
- Enforce `CK_PaymentTransactions_Amount_Positive` (`Amount > 0`) in Central and Branch; currency must be enabled.
- Branch POS `PaymentTransactions.SourceTransactionId` identifies the local `SalesInvoices.SalesInvoiceId`. Central online rows identify `online.Orders.OrderId`; Central synchronized POS rows preserve the original Branch invoice GUID and Branch scope. Central validates this polymorphic source reference by `SourceType` in the owning transaction/synchronization workflow; it never guesses from GUID alone. Cross-database references remain correlations.
- Online provider-integrated transactions reach Confirmed only through trusted backend provider verification/callback.
- POS cash and independent bank-terminal transactions reach Confirmed only after the cashier records the observed successful outcome; ConfirmedByEmployeeId and confirmation time are mandatory for POS.
- A cashier-recorded POS bank-terminal result is an operational attestation and is not represented as automated bank verification.
- Refund status is not stored as a terminal PaymentTransaction status; refunds are separate records.

### 4.2 `payments.PaymentAttempts` — Online provider transaction authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentAttemptId | uniqueidentifier | No | PK; UUID v4 |
| PaymentTransactionId | uniqueidentifier | No | FK → local PaymentTransactions |
| AttemptNumber | int | No | Positive sequence per transaction |
| PaymentProviderAccountId | uniqueidentifier | Yes | FK → Central PaymentProviderAccounts for provider-integrated attempt; null otherwise |
| ProviderRequestReference | nvarchar(150) | Yes | Provider request reference |
| ProviderTransactionReference | nvarchar(150) | Yes | Provider transaction reference |
| AttemptStatus | tinyint | No | Created / Pending / Confirmed / Failed / TimedOut |
| StartedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| ResponseCode | nvarchar(80) | Yes | Sanitized response code |
| ResponseSummary | nvarchar(500) | Yes | Sanitized response text |
| IdempotencyKey | uniqueidentifier | No | Stable attempt key |

**Constraints**
- Enforce `CK_PaymentAttempts_AttemptNumber_Positive` (`AttemptNumber > 0`) in Central.
- Unique PaymentTransactionId + AttemptNumber.
- Unique (PaymentProviderAccountId, IdempotencyKey) for provider-integrated attempts; the online provider account scopes the key.
- Do not store sensitive cardholder data or raw authentication secrets.
- Online provider retries create new attempt rows under the same PaymentTransactionId; they do not create a second financial transaction.
- Independent POS bank-terminal operations do not create PaymentAttempts because the terminal is outside the application.

### 4.3 `payments.PaymentProviderEvents` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentProviderEventId | uniqueidentifier | No | PK; UUID v4 |
| PaymentProviderAccountId | uniqueidentifier | No | FK → PaymentProviderAccounts |
| ProviderEventId | nvarchar(180) | No | Provider's unique event ID |
| ProviderTransactionReference | nvarchar(150) | Yes | Provider transaction reference |
| EventType | nvarchar(80) | No | Provider event type |
| PayloadHash | binary(32) | No | SHA-256 of exact received raw bytes before sanitization |
| PayloadFormat | nvarchar(10) | No | JSON / XML / TEXT |
| AdapterSchemaVersion | nvarchar(40) | No | Version of the adapter's sanitized event-envelope schema |
| ProviderSchemaVersion | nvarchar(40) | Yes | Provider-declared payload version, when supplied |
| SanitizedPayload | nvarchar(max) | Yes | Sanitized representation only; max 65,536 bytes; no secrets/cardholder data |
| SignatureVerified | bit | No | Server-side signature/authenticity result |
| ReceivedAtUtc | datetime2(3) | No | UTC |
| ProcessedAtUtc | datetime2(3) | Yes | UTC |
| ProcessingStatus | tinyint | No | Received / Verified / Processed / Rejected / Failed |
| ProcessingError | nvarchar(1000) | Yes | Sanitized error |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_PaymentProviderEvents_PayloadFormat_Code` (`PayloadFormat IN ('JSON','XML','TEXT')`) and `CK_PaymentProviderEvents_SanitizedPayload_Representation` (SanitizedPayload is NULL or DATALENGTH <= 65,536 bytes; when PayloadFormat=JSON, non-NULL SanitizedPayload must satisfy `ISJSON(SanitizedPayload, OBJECT)=1`).
- Enforce `CK_PaymentProviderEvents_AdapterSchemaVersion_Valid`: AdapterSchemaVersion must be nonblank; ProviderSchemaVersion must be NULL or nonblank.
- Reject raw webhook bodies larger than 262,144 bytes at ingress before buffering/persistence; never truncate. PayloadHash is SHA-256 of the exact received bytes, not the sanitized representation.
- JSON payloads are validated against the recorded AdapterSchemaVersion; XML/TEXT are accepted only by an adapter that explicitly declares that format. Preserve ProviderSchemaVersion when the provider supplies it.
- Unique PaymentProviderAccountId + ProviderEventId; duplicate webhook events resolve to the original event result.
- Provider signature/authenticity verification occurs before the event can change a transaction.
- Event processing is idempotent and correlated to PaymentTransactionId through provider references; no client callback is trusted by itself.

## 5. Refunds and refund-method exceptions

**Actor identity contract:** Central user actors (`PaymentProviders.CreatedByUserId`, `PaymentReconciliations.ReviewedByUserId`, `RefundMethodExceptionDecisions.DecidedByUserId` and Central-owned online `Refunds.RequestedByUserId`) use Central `auth.Users.UserId`. Branch employee actors (`PaymentTransactions.ConfirmedByEmployeeId`, POS `Refunds.RequestedByEmployeeId`, `RefundMethodExceptionRequests.RequestedByEmployeeId` and `RefundExecutions.ExecutedByEmployeeId`) are validated against the authenticated `org.BranchEmployeeSessions.EmployeeId` and the active `org.BranchAccessSnapshotEmployees` entry. Central POS history copies retain employee GUIDs and use Central `org.Employees.EmployeeId`, never an `auth.Users` FK. No System/Service actor is permitted for these required financial actors.


### 5.1 `payments.Refunds` — Central approval/history; Branch cash payout

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundId | uniqueidentifier | No | PK; UUID v4 |
| SourceType | tinyint | No | POSReturn=1 / OnlineOrderReturn=2 (reserved; no approved OrderReturns/OrderReturnLines model) / PaidInvoiceCancellation=3 / OnlineOrderCancellation=4 |
| SourceTransactionId | uniqueidentifier | No | Return or order/invoice GUID |
| RefundAmount | decimal(18,3) | No | Positive amount |
| CurrencyCode | char(3) | No | Original payment currency |
| RefundPaymentMethodId | uniqueidentifier | No | Cash only; Branch cash drawer |
| RefundStatus | tinyint | No | Requested / PendingApproval / Processing / PartiallyRefunded / Completed / Failed / Cancelled |
| ExceptionDecisionId | uniqueidentifier | Yes | Central exception decision GUID when method differs |
| RequestedByEmployeeId | uniqueidentifier | Yes | Required for Branch POS refunds and Central synchronized POS history; Central Employee GUID |
| RequestedByUserId | uniqueidentifier | Yes | Required for Central-owned OnlineOrderCancellation refunds; Central auth user who authorized/initiated refund processing |
| RequestedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| Reason | nvarchar(1000) | No | Refund reason |
| IdempotencyKey | uniqueidentifier | No | Stable refund operation identity |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_Refunds_RefundAmount_Positive` (`RefundAmount > 0`) in Central and Branch.
- Unique IdempotencyKey per refund authority.
- Original tender identity and amount are represented only by `RefundTenderAllocations`; do not duplicate a single tender identity on the Refund aggregate. Branch uses a local PaymentTransactions FK; Central uses the Branch-scoped source identity contract in TD-32H §17. Central synchronized POS rows must never target a Central online transaction with a coincidentally matching GUID.
- `RequestedByEmployeeId` is required for Branch POS Refunds and their Central synchronized history copies; `RequestedByUserId` is required only for Central-owned OnlineOrderCancellation refunds. The two fields are mutually exclusive by source authority. Branch validates the employee against its active `BranchEmployeeSession` and `BranchAccessSnapshot`; Central online refunds use the Central user who approved/initiated the cancellation refund.
- RefundPaymentMethodId must identify the approved Cash method. A refund against an invoice originally paid wholly or partly by an electronic method requires a valid Central approval decision and recorded reason before cash is paid.
- Refunds remain linked to every original successful tender through one or more `RefundTenderAllocations` rows. Cash is the payout method; it does not change the original tender history.
- A refund is not paid until the required Central approval has been received and validated by the Branch.
- Cumulative successful allocations per original payment transaction cannot exceed that tender's successfully paid amount; enforce with transaction-safe locking/conditional update across all refunds.
- Partial refunds are represented as separate refund records and/or partial status transitions; never increase successful refunded total beyond the original paid amount.
- Every POS/customer refund is paid in cash and recorded in Branch CashDrawerTransactions. No POS refund is paid back to a bank card or another electronic instrument.
- Online order refunds are also fulfilled as cash at the responsible Branch only after the applicable Central approval and branch authorization workflow; the exact customer handover workflow must be defined in the fulfillment procedure.

### 5.2 `payments.RefundLines` — Same authority as Refunds

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundLineId | uniqueidentifier | No | PK; UUID v4 |
| RefundId | uniqueidentifier | No | FK → Refunds |
| SourceLineId | uniqueidentifier | Yes | Original invoice/order/return line GUID |
| RefundedQuantity | decimal(18,3) | Yes | Optional quantity where line-based |
| LineRefundAmount | decimal(18,3) | No | Positive allocated amount |
| RowVersion | rowversion | No | Concurrency token |

**Constraints**
- Refund → RefundLines is 1:N when line allocation applies.
- Enforce `CK_RefundLines_RefundedQuantity_Positive_WhenPresent` (`RefundedQuantity IS NULL OR RefundedQuantity > 0`) and `CK_RefundLines_LineRefundAmount_Positive` (`LineRefundAmount > 0`); add an index on (RefundId).
- Sum of line refund amounts must equal RefundAmount; if a refund is not line-based, use a single explicit adjustment line with reason.
- Returned product quantities and eligible refund amounts must be validated against the original invoice/order/return.

### 5.2A `payments.RefundTenderAllocations` — Same authority and database as Refunds

This child table is the authoritative persisted mapping between one refund aggregate and each original successful payment tender. It is required even when a refund has only one original tender, so single- and split-tender refunds use one consistent model.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundTenderAllocationId | uniqueidentifier | No | PK; UUID v4 |
| RefundId | uniqueidentifier | No | Required same-database FK → Refunds |
| OriginalPaymentTransactionId | uniqueidentifier | No | Original successful tender transaction identity; local FK only where the source row is local, otherwise channel/branch-scoped correlation per F-47-02 |
| AllocatedRefundAmount | decimal(18,3) | No | Positive cash refund amount allocated to this original tender |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and allocation rules**
- Enforce one allocation per Refund and stable source-tender identity tuple: Central unique `(SourceBranchId, RefundId, OriginalPaymentTransactionId)`; Branch unique `(RefundId, OriginalPaymentTransactionId)`.
- Index OriginalPaymentTransactionId for cumulative cap checks. Central's `(SourceBranchId, OriginalPaymentTransactionId)` FK targets the PaymentTransactions alternate key `(SourceBranchId, SourceRecordId)`; Branch uses the local single-column FK.
- `CK_RefundTenderAllocations_AllocatedRefundAmount_Positive` enforces AllocatedRefundAmount > 0.
- The sum of AllocatedRefundAmount for a RefundId must equal the parent RefundAmount exactly at the currency precision; the sum of successful allocations across all refunds must never exceed each original PaymentTransaction's successful paid amount.
- Allocation is proportional to the original successful tender amounts. For JOD (three decimal places), calculate rounded-down proportional shares first, then distribute any remaining 0.001 JOD units in a deterministic stable order by (SourceBranchId where applicable, OriginalPaymentTransactionId), skipping tenders with no remaining refundable capacity. Reject if the requested refund cannot be fully allocated without exceeding a tender cap.
- Every allocation must reference a successful original tender in the same invoice/order payment set, with matching currency. Validate this cross-row/source invariant transactionally; do not model it as a row-local CHECK.
- RefundLines continue to allocate by source invoice/order/return line. They are independent of tender allocations; their totals must separately equal RefundAmount when line allocation applies.
- RefundTenderAllocations exists only alongside its owning Refunds authority: Branch for POS and Central for Central-owned online authority plus synchronized POS history. Central uses SourceBranchId/SourceRecordId and the composite FKs defined in TD-32H §17.3; Branch uses local single-column FKs.
- The aggregate and all tender-allocation rows are inserted/updated atomically under the refund idempotency key and the invoice/tender concurrency controls.

**First-release source boundary:** `OnlineOrderReturn=2` remains a reserved registry value only. No OnlineOrderReturn Refund may be created until an owner-approved `OrderReturns` / `OrderReturnLines` source model exists. `OnlineOrderCancellation=4` is supported through the existing Central `online.Orders`, `OrderCancellationRequests`, `OrderCancellationDecisions` and `OrderCancellationDecisionLines` workflow; RefundLines resolve to the approved `online.OrderLines`. Do not substitute the cancellation workflow for a product-return aggregate.

### 5.3 `payments.RefundAttempts` — Not used for customer cash refunds

The customer refund policy is cash-only. This table is not part of the approved customer refund execution workflow and must not be used to send customer refunds through an online payment provider. Retain it as a reserved schema proposal only if a separate provider-initiated financial reversal use case is approved later; no such use case is currently in scope.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundAttemptId | uniqueidentifier | No | PK; UUID v4 |
| RefundId | uniqueidentifier | No | FK → Central Refunds |
| AttemptNumber | int | No | Positive sequence |
| ProviderRefundReference | nvarchar(150) | Yes | Provider refund reference |
| AttemptStatus | tinyint | No | Created / Pending / Confirmed / Failed / TimedOut |
| IdempotencyKey | uniqueidentifier | No | Stable provider refund attempt key |
| StartedAtUtc | datetime2(3) | No | UTC |
| CompletedAtUtc | datetime2(3) | Yes | UTC |
| ResponseCode | nvarchar(80) | Yes | Sanitized provider response |
| ResponseSummary | nvarchar(500) | Yes | Sanitized provider response |

**Constraints**
- Unique RefundId + AttemptNumber and unique IdempotencyKey.
- Repeated provider notifications/retries cannot create a second successful refund for the same underlying operation.

### 5.4 `payments.RefundMethodExceptionRequests` and `RefundMethodExceptionDecisions`

**`RefundMethodExceptionRequests`** — Branch-origin request for Central approval to pay a customer refund in cash when the original payment included an electronic tender

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundMethodExceptionRequestId | uniqueidentifier | No | PK; stable GUID across copies |
| RefundId | uniqueidentifier | No | Refund GUID |
| RequestedRefundMethodId | uniqueidentifier | No | Cash; customer payout method is fixed by policy |
| Reason | nvarchar(1000) | No | Required reason |
| RequestedByEmployeeId | uniqueidentifier | No | Central Employee GUID for the authenticated Branch employee who submitted the request |
| RequestedAtUtc | datetime2(3) | No | UTC |
| RequestStatus | tinyint | No | Submitted / Approved / Rejected |
| RowVersion | rowversion | No | Concurrency token |

**`RefundMethodExceptionDecisions`** — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundMethodExceptionDecisionId | uniqueidentifier | No | PK; UUID v4 |
| RefundMethodExceptionRequestId | uniqueidentifier | No | FK → Central request copy |
| Decision | tinyint | No | Approve / Reject |
| ApprovedRefundMethodId | uniqueidentifier | Yes | Required when approved |
| Reason | nvarchar(1000) | No | Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |

**Constraints**
- One request covers the Refund aggregate. It is required when any `RefundTenderAllocations` row identifies an electronic original tender; the decision validates all such allocations. The requested payout method is Cash; no single OriginalPaymentMethodId is stored on the request.
- `RefundMethodExceptionRequests.RequestedByEmployeeId` identifies the Branch employee and is validated against the authenticated BranchEmployeeSession and active BranchAccessSnapshot; it is not a local FK because Branch has no Employee master table.
- Central must approve or reject the cash payout before the Branch releases money from the drawer.
- The approved decision is synchronized to the originating Branch and applied only through a valid authenticated command; no local self-approval.
- Enforce `CK_RefundMethodExceptionDecisions_ApprovedRefundMethod_Representation`: Decision=Approve requires ApprovedRefundMethodId NOT NULL; Decision=Reject requires ApprovedRefundMethodId NULL.
- Exactly one final Central decision is permitted per request. Enforce a UNIQUE constraint/index on `RefundMethodExceptionDecisions.RefundMethodExceptionRequestId`; a new review after a rejection must be represented by a new request, preserving the original decision history.


### 5.5 `payments.RefundExecutions` — Branch cash payout execution authority

This is the immutable record of the actual cash handover. It is not a provider refund attempt.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| RefundExecutionId | uniqueidentifier | No | PK; Guid v4 |
| RefundId | uniqueidentifier | No | Stable Central/Branch correlation GUID; no local FK and no cross-database FK |
| SourceType | tinyint | No | POSRefund=1 / OnlineOrderRefund=2 |
| SourceTransactionId | uniqueidentifier | No | Local POS return/invoice or Online order correlation GUID |
| RefundAmount | decimal(18,3) | No | Positive cash amount |
| CurrencyCode | char(3) | No | JOD in first release |
| CashDrawerTransactionId | uniqueidentifier | No | Local FK → sales.CashDrawerTransactions |
| ExecutedByEmployeeId | uniqueidentifier | No | Central Employee GUID correlation; validated against the authenticated Branch employee session and active Branch access snapshot; no local FK because Branch has no org.Employees master table |
| ExecutedAtUtc | datetime2(3) | No | UTC |
| OperationId | uniqueidentifier | No | Stable idempotency identity |
| CentralCommandId | uniqueidentifier | Yes | Required for OnlineOrderRefund and POSRefund with any original successful electronic tender; NULL only for cash-only POS refunds |

**Constraints and transaction boundary**
- Unique RefundId, OperationId and CashDrawerTransactionId; one cash execution per refund and one cash-drawer event cannot pay two refunds.
- Enforce `CK_RefundExecutions_RefundAmount_Positive` (`RefundAmount > 0`), `CK_RefundExecutions_SourceType_Code` (`SourceType IN (1,2)`) and `CK_RefundExecutions_CentralCommandId_Representation` (`(SourceType = 2 AND CentralCommandId IS NOT NULL) OR SourceType = 1`). The latter requires a command for OnlineOrderRefund while allowing POSRefund command presence to be governed by the cross-row tender/approval workflow.
- For POSRefund, CentralCommandId may be NULL only when all original successful tenders were cash. If any original successful tender was electronic, Application validation requires a valid Central approval command before payout.
- RefundId/SourceType/SourceTransactionId must match the validated refund aggregate and source transaction before payout.
- The CashDrawerTransaction must be a cash-out/refund transaction with the same amount and currency.
- CashDrawerTransactionId is the local FK to sales.CashDrawerTransactions. ExecutedByEmployeeId is not a Branch FK; validate it against the authenticated active BranchEmployeeSession and its active org.BranchAccessSnapshotEmployees entry.
- RefundExecution, CashDrawerTransaction, refund-control cap update, ProcessedOperations and Outbox effect commit in one Branch transaction. A successful execution row is immutable; reversal is a separate compensating cash-drawer/financial event.
- Central receives the same RefundId, SourceBranchId and OperationId as an idempotent execution acknowledgement. No cross-database FK is created.


## 6. Provider reconciliation

### 6.1 `payments.PaymentReconciliations` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentReconciliationId | uniqueidentifier | No | PK; UUID v4 |
| PaymentProviderAccountId | uniqueidentifier | No | FK → PaymentProviderAccounts; exact merchant/provider account |
| SettlementReference | nvarchar(150) | No | Provider settlement batch/reference within the account scope |
| SourceReference | nvarchar(500) | No | Immutable source file/API reference; no credentials or signed secrets |
| SourcePayloadHash | binary(32) | No | SHA-256 of exact imported source bytes before parsing/sanitization |
| SettlementTimeZoneId | nvarchar(100) | No | Provider/source time-zone identifier used to interpret SettlementDate |
| SanitizedImportMetadata | nvarchar(max) | Yes | JSON object of sanitized processing metadata; max 16,384 bytes; no secrets/cardholder data |
| ImportMetadataSchemaVersion | smallint | Yes | Required value 1 when SanitizedImportMetadata is present; NULL otherwise |
| SettlementDate | date | No | Provider settlement business date |
| CurrencyCode | char(3) | No | Currency |
| ProviderTotalAmount | decimal(18,3) | No | Provider-reported total |
| SystemTotalAmount | decimal(18,3) | No | System-calculated matched total |
| DifferenceAmount | decimal(18,3) | No | Provider minus system |
| ReconciliationStatus | tinyint | No | Imported / Matching / Matched / Difference / Reviewed / Closed |
| ImportedAtUtc | datetime2(3) | No | UTC |
| ReviewedByUserId | uniqueidentifier | Yes | Central reviewer |
| ReviewedAtUtc | datetime2(3) | Yes | UTC |
| ReviewNotes | nvarchar(1000) | Yes | Resolution notes |
| RowVersion | rowversion | No | Concurrency token |

### 6.2 `payments.PaymentReconciliationLines` — Central

`SanitizedImportMetadata` is validated as a version-1 JSON OBJECT. Enforce `CK_PaymentReconciliations_ImportMetadata_Representation`: NULL metadata requires NULL version; non-NULL metadata requires SchemaVersion=1, `ISJSON(SanitizedImportMetadata, OBJECT)=1` and DATALENGTH <= 16,384 bytes. Invalid or oversized metadata rejects the reconciliation import; the exact source file bytes remain represented by SourcePayloadHash.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PaymentReconciliationLineId | uniqueidentifier | No | PK; UUID v4 |
| PaymentReconciliationId | uniqueidentifier | No | FK → PaymentReconciliations |
| PaymentTransactionId | uniqueidentifier | Yes | Central transaction/projection GUID |
| ProviderTransactionReference | nvarchar(150) | Yes | Provider reference |
| ProviderAmount | decimal(18,3) | No | Provider amount |
| SystemAmount | decimal(18,3) | Yes | Internal amount when matched |
| DifferenceAmount | decimal(18,3) | No | Difference |
| MatchStatus | tinyint | No | Matched / MissingInSystem / MissingInProvider / AmountMismatch / Duplicate |
| ResolutionStatus | tinyint | No | Open / Resolved / AcceptedDifference |
| ResolutionNotes | nvarchar(1000) | Yes | Central resolution |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Reconciliation → lines is 1:N.
- Unique (PaymentProviderAccountId, SettlementReference); provider identity is derived through PaymentProviderAccounts, with no duplicate PaymentProviderId on the reconciliation.
- Each reconciliation is scoped to exactly one provider account. A settlement source spanning multiple merchant/provider accounts must be split into one reconciliation per account.
- `PaymentReconciliationLines.ProviderAmount` and nullable `SystemAmount` are non-negative. Enforce `CK_PaymentReconciliationLines_Amounts_NonNegative` (`ProviderAmount >= 0 AND (SystemAmount IS NULL OR SystemAmount >= 0)`).
- Enforce `CK_PaymentReconciliationLines_DifferenceAmount_Consistent` (`DifferenceAmount = ProviderAmount - COALESCE(SystemAmount, 0)`). An unmatched provider row has NULL SystemAmount and a positive provider difference; a missing-in-provider row may have ProviderAmount=0 and a positive system amount. Cross-row reconciliation totals remain transactional, not CHECKs.
- SourceReference, SourcePayloadHash, SettlementTimeZoneId and SanitizedImportMetadata preserve source and interpretation context for replay, audit and investigation.
- A reconciliation identifies missing/duplicate/mismatched provider transactions and preserves Central review outcome.
- Reconciliation is operational payment control, not a general ledger or accounting module.

## 7. Cross-module transaction boundaries

| Workflow | Owning transaction boundary | Related records |
|---|---|---|
| POS cash payment | Branch DB | PaymentTransaction + cashier confirmation + SalePaymentAllocation + CashDrawerTransaction |
| POS electronic payment (independent bank terminal) | Branch transaction record with cashier-recorded confirmation | PaymentTransaction GUID + cashier confirmation + optional bank receipt/reference + allocation; sale completes only after the cashier records a successful terminal outcome. No provider API, SDK, webhook, PaymentAttempt or automated terminal verification is involved |
| Online checkout | Central DB | Order + PaymentTransaction + reservation state; Branch stock reservation is a separate local transaction |
| Provider callback | Central DB | ProviderEvent deduplication + transaction state transition + Outbox/event publication |
| POS cash refund | Branch DB | Refund + RefundLines + CashDrawerTransaction + Outbox |
| Online order cash refund | Central approval plus Branch payout | Refund + RefundLines + Central decision + Branch CashDrawerTransaction + Outbox; no provider refund execution |
| Refund-method exception | Central approval boundary | Request + Central decision + authorized refund command |
| Provider reconciliation | Central DB | Reconciliation header + lines + reviewed resolution |

No distributed transaction is used. Each local transaction is atomic and cross-site progress is idempotent through the approved Outbox/Inbox/OperationId model.

## 8. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| PMT-01 | PaymentMethods supports cash and electronic methods |
| PMT-02, PMT-03 | PaymentTransactions, Attempts and trusted ProviderEvents |
| PMT-04, PMT-12, PMT-13, PMT-16 | Refunds, RefundLines and idempotency constraints; RefundAttempts remains reserved and outside the approved customer cash-refund workflow |
| PMT-05 | RefundMethodExceptionRequests/Decisions; original method retained by default |
| PMT-06–PMT-11, PMT-14 | Linked return and exchange schema in TD-20; Refunds links to source return/order/invoice |
| PMT-15, P11 | SalePaymentAllocations and PaymentTransactions; full confirmed total required |
| Online 15-minute payment window | Central online PaymentTransactions and order/reservation lifecycle; late callbacks remain traceable |
| FIN/SEC audit requirements | Actor/time/reason plus AuditEntries and SecurityEvents |
| Tax/e-invoicing decision | No tax engine/provider integration is added; placeholders remain outside this schema |

## 9. Technical risks for review

1. POS bank-terminal topology is resolved: the bank terminal is independent and has no application integration; cashier records the successful result and optional bank reference. Online provider integration remains Central-owned.
2. Provider-specific idempotency guarantees, external-reference uniqueness, callback signatures and API behavior remain adapter compatibility gates and must be validated against the selected provider's official contract.
3. Split-tender refund allocation is specified by TD-31/TD-32H: allocate proportionally across original tender allocations, apply a deterministic remainder and per-payment refund caps, then pay the customer in cash from the Branch drawer. Concurrency, replay and ambiguous-timeout tests remain implementation evidence gates.
4. The customer refund rule is cash-only; TD-31/TD-32H define Central approval and Branch execution for online-order refunds. End-to-end customer handover procedure and acceptance tests remain fulfillment/integration evidence.
5. Provider event retention and sanitized payload handling exclude secrets/cardholder data; exact retention periods, archival and redaction remain subject to the legally validated retention/privacy matrix.
6. Partial refund retry and ambiguous provider outcomes are covered by idempotent attempts, reconciliation and compensating records in TD-32H; provider-specific timeout behavior and recovery tests remain open.
7. Central refund exception approval reaches Branch through the durable authenticated command/acknowledgement model; disconnected-Branch replay and no-payout-before-approval tests remain open.
8. Provider settlement import preserves source reference/hash, time-zone identifier and sanitized metadata; concrete file/API format and timezone interpretation remain adapter-specific integration gates.

## 10. Approval boundary and next step

TD-21 specifies Payments & Refunds only. It does not create SQL tables, EF Core entities, DDL or migrations. The next detailed group is Online Orders and Customer/Loyalty/Fulfillment, followed by Expenses/Maintenance, Alerts, Audit and Reporting.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## 11. Provider-account identity and refund ownership amendment (2026-11-29)

### 11.1 Provider account scope

The physical payment provider model includes Central `payments.PaymentProviderAccounts` as defined in TD-32H. Add PaymentProviderAccountId to PaymentProviderConfigurations, PaymentProviderEvents and provider-integrated PaymentTransactions/PaymentAttempts. Provider event uniqueness is (PaymentProviderAccountId, ProviderEventId); idempotency and external transaction references are scoped to that same account. POS cashier-recorded terminal transactions have no provider account.

### 11.2 Refund ownership by channel

- POS refund request, refund record, cash drawer payout and execution evidence are Branch-authoritative. Central stores an immutable synchronized copy for consolidated financial/audit history; it does not create a duplicate editable refund authority.
- Online order refund decision/approval is Central-authoritative. The Central RefundId and OperationId are sent as a durable command to the responsible Branch. Branch creates a local execution record with the same RefundId, performs the cash payout and returns a durable acknowledgement. Central marks the refund completed only after the valid Branch acknowledgement.
- Electronic-source refunds require Central approval before Branch cash payout. Cash-source POS refunds may be completed under the normal Branch authority and local policy. The original payment transaction and per-tender caps remain the limit for every refund.
- Central and Branch copies are correlated by RefundId, SourceBranchId and OperationId; no cross-database FK is created. A unique source identity prevents duplicate synchronization.
- A Central synchronized POS refund copy is read-only and cannot independently initiate a second cash payout.


### 11.3 Branch cash payout execution record

TD-32G defines Branch table `payments.RefundExecutions` as the physical cash handover record. It stores the stable RefundId, source type/transaction, amount/currency, local CashDrawerTransactionId, executing EmployeeId, UTC time, OperationId and CentralCommandId when required. CentralCommandId is mandatory for Online refunds and POS refunds with any original electronic tender; it is NULL only for cash-only POS refunds. RefundId and OperationId are unique. It is not a provider refund attempt. POS Refunds originate in Branch and are synchronized read-only to Central; Online Refunds are Central-approved and Branch-executed using the same RefundId and durable command acknowledgement. See TD-32G section 12 for exact columns, constraints and transaction boundary.


### 11.4 Provider account ownership

The Central provider account entity is part of the provider configuration authority: PaymentProviderAccounts owns the stable provider/merchant account identity and environment. PaymentProviderConfigurations, PaymentProviderEvents and provider-integrated PaymentTransactions/PaymentAttempts reference PaymentProviderAccountId. POS cashier-recorded terminal tender has no provider account. Exact physical fields and composite keys are specified in TD-32H.


### 11.5 Branch projection boundary

For Branch projections of PaymentMethods, the Central PaymentProviderAccountId is not a cross-database FK. The POS receives only the approved local tender settings it needs; it does not receive provider credentials, webhook secrets or authority to initiate online provider operations. Branch POS bank-terminal methods remain CashierRecorded and have no PaymentProviderAccountId. Branch POS PaymentTransactions therefore keep PaymentProviderAccountId NULL; only Central provider-integrated online transactions/attempts/events reference the Central account row.
