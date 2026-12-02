# TD-41 — Snapshot Domain and Activation Design

**Version:** 0.1  
**Status:** Owner-approved Domain/Application design; physical implementation remains gated  
**Date:** 2026-12-02  
**Depends on:** TD-15, TD-20, TD-32D, TD-32G and TD-34

## 1. Purpose and boundary

This document consolidates the approved Domain/Application contracts for two independent Branch snapshot families:

1. POS invoice-line product-attribute snapshots, created when a sale is completed.
2. Branch access-policy snapshots, staged, verified and atomically activated.

The two snapshot families have different lifecycles and ownership. They must not share an enum merely because both use the word “snapshot”.

This document approves design rules and acceptance criteria only. It does not authorize C# entities, EF Core configurations, DbContexts, DDL, migrations or deployment. Final Central/Branch physical-schema reconciliation and explicit physical approval remain mandatory. Offline credential-verifier cryptography and key custody remain a separate security gate.

## 2. POS invoice attribute snapshots

### 2.1 Domain ownership

The Branch POS/Sales Domain owns the immutable invoice-line attribute snapshot child. The live catalogue is a Branch-local read projection; the snapshot must not depend on a live Central or Branch attribute-definition entity after the sale is complete.

Recommended Domain concept: SalesInvoiceLineAttributeSnapshot, owned by SalesInvoiceLine/SalesInvoice aggregate lifecycle. Its persisted type codes are the TD-20 contract:

| ValueType | Code |
|---|---:|
| Text | 1 |
| Number | 2 |
| Boolean | 3 |
| Date | 4 |

Do not import a Central-owned enum into Branch.Domain. If an enum is introduced during the later approved implementation phase, it belongs to the Branch POS/Sales Domain and must mirror the stable codes above. The catalogue's value type is a cross-module data contract, not permission to create a cross-database runtime dependency.

### 2.2 Completion-time source and input contract

- The Application completion use case reads the current Branch-local catalogue projection at the time the invoice is completed. Values read when a draft line was first added are not authoritative for completion.
- The completion input identifies every line by SalesInvoiceLineId, not only ProductId. A single product may occur on more than one invoice line.
- For each line, resolve the product's effective attributes through the approved category inheritance rules: global definitions, the product's category and its ancestors, without duplicating inherited definitions.
- Only active, applicable definitions with an actual valid product value are included. Inactive definitions and unset/null values are omitted.
- Text is present only when the required Arabic/English pair is supplied and at least one localized value contains non-whitespace content. Preserve the original text exactly; do not trim or silently normalize it.
- Number zero and Boolean false are valid actual values. Date is present when its nullable typed value is supplied.
- For each included attribute capture AttributeCode, AttributeNameAr, AttributeNameEn, ValueType, the matching typed value and the effective product-value DisplayOrder as they exist at completion.
- A product-specific DisplayOrder takes precedence over the definition's display order. The snapshot stores the effective value used for invoice presentation.
- The existing TD-20 schema remains unchanged by this decision: no FK to live ProductAttributeDefinitions and no new projection-version column. A projection version may be emitted to diagnostics, but it is not a persisted snapshot field.

### 2.3 Aggregate lifecycle and transaction

The Application layer prepares the completion snapshot input and invokes the Branch aggregate's completion operation. The Domain validates and adds the child snapshots as part of the same operation that transitions the invoice to Completed.

The Branch transaction must atomically persist:
- invoice completion and immutable invoice/line snapshots;
- all SalesInvoiceLineAttributeSnapshots;
- confirmed payment allocations;
- stock batch issues and inventory movements;
- the corresponding Outbox message.

A failure in any part must roll back the complete sale. There must be no completed invoice missing its attribute snapshots, and no attribute snapshots for an invoice that did not complete.

After completion, invoice lines and their attribute snapshots are immutable. Corrections follow the approved cancellation/return workflow; no update/delete path may rewrite historical values.

### 2.4 Typed-value validation

Domain and SQL Server validation must agree exactly:

- Text (1): TextValueAr and TextValueEn are both non-null; NumberValue, BooleanValue and DateValue are null.
- Number (2): NumberValue is non-null; both text fields, BooleanValue and DateValue are null.
- Boolean (3): BooleanValue is non-null; both text fields, NumberValue and DateValue are null.
- Date (4): DateValue is non-null; both text fields, NumberValue and BooleanValue are null.
- Unknown ValueType codes, partial text pairs and multiple populated value groups are rejected.
- DisplayOrder must be greater than or equal to zero.
- AttributeCode is unique within one SalesInvoiceLine. The uniqueness key is (SalesInvoiceLineId, AttributeCode).

The snapshot retains attribute names and values even if the current definition is renamed, deactivated or deleted later.

## 3. Branch access snapshot

### 3.1 Permission result semantics

BranchAccessSnapshotPermissions.Effect represents the final effective permission result in a Branch access snapshot:

- Granted = 1
- Denied = 2
- A missing permission row in the active snapshot means Denied by default.

This catalogue is independent of Central EmployeePermissionGrantEffect (Grant = 1, Revoke = 2), which records permission-change operations rather than the final result. The named SQL CHECK contract is CK_BranchAccessSnapshotPermissions_Effect_Code with Effect IN (1,2).

### 3.2 Canonical payload and SHA-256

The Central publisher creates a versioned canonical payload. SHA-256 is calculated over the exact UTF-8 bytes sent to the Branch. The Branch verifies the hash over those exact received bytes before parsing and activation. It must not deserialize and reserialize the payload to calculate a new hash.

Canonicalization rules:
- fixed property ordering;
- arrays sorted by stable identity keys;
- GUIDs serialized in lowercase hyphenated D format;
- timestamps serialized as UTC in one fixed ISO-8601 representation and precision;
- numbers serialized with invariant culture, without locale separators or exponent notation;
- explicit and consistent rules for null versus omitted properties;
- UTF-8 without BOM;
- canonicalization/schema version included in the payload.

Any future canonicalization change requires a new version and compatibility tests. SHA-256 proves integrity, not sender identity. Authenticated Central-to-Branch transport or an authenticated/signed envelope is independently mandatory.

### 3.3 Validation and atomic activation

Before activation, the Branch validates sender authentication, exact-byte payload hash, supported schema/canonicalization version, Branch identity, SourceVersion ordering, all code catalogues, employee/device/permission relationships and the complete payload structure.

Rules:
1. Reject malformed payloads, unknown codes, invalid relationships and older SourceVersion values.
2. Reject the same SourceVersion with a different payload hash.
3. Reapplying the same SourceVersion with the same hash is idempotent and causes no duplicate rows or repeated activation side effects.
4. A complete newer snapshot may supersede skipped intermediate versions.
5. Stage the header and all employee, permission and device rows; validate persisted row counts and relationships; then switch the active snapshot in one Branch SQL transaction.
6. Preserve old snapshots as immutable history. Enforce at most one active snapshot with the approved filtered unique index.
7. A missing permission row is Denied. Reject unknown Effect codes before activation.

The active-snapshot switch and all session rebinding/revocation effects in §3.4 are one transaction. A failure must leave both the previous active snapshot and all session state unchanged.

### 3.4 Session continuity across activation

Every session references the active snapshot. Consequently, activation of a new snapshot must not leave valid sessions pointing at the old snapshot.

Within the activation transaction:
- Lock the active snapshot and the relevant session set.
- Evaluate each non-revoked session against the incoming snapshot.
- Rebind an otherwise valid session's BranchAccessSnapshotId to the new snapshot if its employee and device remain active, belong to the same Branch and all session-level validity checks still pass.
- Preserve session identity, creation time, absolute Offline deadline and idle deadline. Rebinding never renews or extends a deadline.
- Revoke sessions whose employee/device is missing, inactive or mismatched to the Branch, or whose session has expired, reached its idle timeout or passed the absolute Offline deadline. Record revocation time and reason for audit.
- Evaluate permissions per request against the new active snapshot. A missing or denied permission immediately denies the affected operation; it does not by itself revoke an otherwise valid authenticated session.
- If any activation/rebinding/revocation operation fails, roll back all of them together.

The existing 24-hour absolute Offline ceiling and 30-minute idle timeout remain unchanged. Process restart or clock rollback must never extend the absolute deadline. The trusted-time/clock-rollback mechanism remains part of the separate security design.

## 4. Acceptance tests

### 4.1 Invoice attribute snapshot — Domain/Application

1. Completing an invoice with valid Text, Number, Boolean and Date values creates exactly the corresponding typed snapshots.
2. Boolean false and numeric zero are retained as actual values.
3. Unset/null values produce no snapshot row.
4. Inactive or inapplicable definitions produce no snapshot row.
5. Inherited category attributes are included once; child-specific attributes are included without duplicating inherited definitions.
6. Same ProductId on two invoice lines produces snapshots associated with the correct SalesInvoiceLineId independently.
7. Completion uses the latest Branch-local projection values, names, types and display order, not values cached when the draft line was added.
8. Text with an incomplete localized pair is rejected; whitespace-only text is treated as absent; original accepted text is preserved.
9. Wrong typed group, unknown type, partial/multiple groups, duplicate AttributeCode within one line and negative DisplayOrder are rejected.
10. Failed invoice completion leaves no completed invoice or orphan attribute snapshots.
11. Completed invoice snapshots cannot be edited or deleted through Domain operations.
12. Later rename/deactivation/deletion of the live definition does not alter historical invoice snapshots.

### 4.2 Invoice attribute snapshot — SQL Server

1. Positive insert tests for each valid ValueType.
2. Negative CHECK tests for unknown codes, half text pair, wrong typed group, multiple groups and all-null values.
3. Unique index test for (SalesInvoiceLineId, AttributeCode).
4. FK test to the Branch-local SalesInvoiceLines row and Restrict/No Action delete behavior.
5. DisplayOrder negative-value rejection.
6. Transaction integration test proving invoice completion, snapshots, payment, stock movements and Outbox commit or roll back together.

### 4.3 Access snapshot — Domain/Application

1. Valid authenticated payload with correct SHA-256 activates.
2. Modified payload bytes with unchanged hash are rejected.
3. Correct hash from an unauthenticated sender is rejected.
4. Unsupported canonicalization/schema version is rejected.
5. Same SourceVersion + same hash is idempotent.
6. Same SourceVersion + different hash is rejected.
7. Older SourceVersion is rejected; complete newer version may skip intermediate versions.
8. Unknown permission Effect/device/status codes and invalid employee/device/Branch relationships are rejected before activation.
9. A snapshot with no row for a permission denies that permission.
10. Failure during child staging or activation preserves the old active snapshot.
11. Exactly one active snapshot remains after concurrent activation attempts.
12. Old snapshot history remains immutable.

### 4.4 Session continuity

1. Valid session with active employee and device is rebound to the new snapshot.
2. Removed/inactive employee causes session revocation.
3. Removed/inactive or wrong-Branch device causes session revocation.
4. Permission removed in the new snapshot denies the affected request but does not revoke the otherwise valid session.
5. Rebinding preserves the original absolute deadline, idle deadline and session identity.
6. Rebinding cannot extend the 24-hour Offline ceiling or reset the 30-minute idle timeout.
7. Expired, idle-expired or revoked sessions are not rebound.
8. Activation rollback restores the old snapshot pointer and all original session bindings/revocation state.
9. Process restart and clock rollback cannot extend Offline authorization.

### 4.5 Security and production gates

- Complete the offline verifier threat model, cryptographic construction, key custody/rotation, revocation and compromise-response review before enabling Offline login.
- Use authenticated transport or authenticated/signed payload envelope independently of SHA-256.
- Execute positive/negative CHECK, unique-index, FK, transaction, concurrency, replay and rollback tests on SQL Server 2025. EF Core InMemory is not a substitute.
- Do not authorize implementation of BranchDbContext, EF mappings, DDL or migrations until all Branch physical schema groups and final Central/Branch reconciliation are explicitly approved.

## 5. Approval record

The owner approved this Domain/Application design package on 2026-12-02, including:
- invoice attribute snapshot creation only at completion;
- active/applicable/present value filtering and typed validation;
- immutability and transaction atomicity;
- canonical exact-byte SHA-256 payload verification with separate sender authentication;
- idempotent and atomic access snapshot activation;
- rebinding unaffected sessions and revoking invalid sessions in the same transaction;
- request-level permission evaluation against the newly active snapshot.

This approval does not authorize physical schema changes, C# implementation, EF Core persistence, DDL or migrations.
