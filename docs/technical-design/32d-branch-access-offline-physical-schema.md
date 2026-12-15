# TD-32D — Branch Access, Offline Sessions and Policy Snapshot Physical Schema

**Version:** 0.1  
**Status:** Delegated physical mapping approved; Offline credential-verifier security baseline owner-approved on 2026-12-15; implementation/enablement remains blocked pending deployment review and required tests.  
**Date:** 2026-11-28  
**Depends on:** TD-15, TD-26, TD-29, TD-30, TD-31 and TD-32.

## 1. Authority boundary

- Central remains authoritative for Employees, Roles, Permissions, RegisteredDevices, EmployeeSessions and RuntimePolicies.
- A Branch stores only its own approved access/device/policy snapshots and local session state.
- No Branch database contains Central password hashes, Identity security stamps, reusable Central access/refresh tokens or a full employee directory.
- The local authorization snapshot is valid for no more than 24 hours from the last successful Central verification. A local process restart or clock reset cannot extend it.
- Idle timeout is 30 minutes. The local session expires at the earlier of its approved session expiry and the 24-hour Offline authorization boundary.
- When connectivity returns, normal sensitive operation is not restored merely because the API is reachable. The Branch must durably synchronize, refresh the access/device/policy snapshots, reconcile pending work, and receive successful Central verification/authorization.

## 2. Branch access snapshot

### 2.1 `org.BranchAccessSnapshots`

Use the TD-15 columns and add `LastCentralVerifiedAtUtc` as the explicit start of the 24-hour Offline validity calculation.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BranchAccessSnapshotId | uniqueidentifier | No | PK; UUID v4 |
| SourceVersion | bigint | No | Monotonic Central publication version |
| GeneratedAtUtc | datetime2(3) | No | Central generation time |
| LastCentralVerifiedAtUtc | datetime2(3) | No | UTC; last successful Central verification |
| AppliedAtUtc | datetime2(3) | No | Local durable apply time |
| ValidUntilUtc | datetime2(3) | No | Must not exceed LastCentralVerifiedAtUtc + 24 hours |
| PayloadHash | binary(32) | No | SHA-256 of canonical snapshot |
| IsActive | bit | No | Exactly one active snapshot |
| RowVersion | rowversion | No | Concurrency token |

- Unique SourceVersion.
- Filtered unique index where IsActive=1.
- Bootstrap lifecycle (F-41-02, owner-approved 2026-12-09): zero active snapshots is valid only during initial Branch provisioning before the first successful activation; from that activation onward every operational Branch must have exactly one active snapshot. The filtered unique index enforces at most one; existence after activation is established by the atomic activation transaction (§10.2 step 5) and proven by negative tests for a missing active snapshot and a rejected second activation.
- A snapshot is activated only after complete payload/hash validation and atomic application of its child rows.
- Preserve previous snapshot metadata for audit/recovery; only one snapshot is active.
- Branch cannot extend ValidUntilUtc or change LastCentralVerifiedAtUtc.

### 2.2 `org.BranchAccessSnapshotEmployees`

Retain TD-15 columns: BranchAccessSnapshotEmployeeId, BranchAccessSnapshotId, EmployeeId (Central GUID, no cross-database FK), EmployeeNumber, DisplayName, EmploymentStatus and SnapshotEffectiveAtUtc.

- Unique (BranchAccessSnapshotId, EmployeeId).
- Local FK only to BranchAccessSnapshots.
- Contains only employees authorized for this Branch; no credentials or sensitive HR fields.

### 2.3 `org.BranchAccessSnapshotPermissions`

Retain TD-15 columns: BranchAccessSnapshotPermissionId, BranchAccessSnapshotEmployeeId, BranchId, PermissionCode, Effect, EffectiveFromUtc and EffectiveToUtc.

- Unique (BranchAccessSnapshotEmployeeId, PermissionCode).
- Local FK only to BranchAccessSnapshotEmployees.
- PermissionCode is a stable Central permission identifier; Branch cannot create or edit permissions.
- `Effect` is a final effective permission result, not a grant/revoke operation: `Granted=1`, `Denied=2`. Central computes it after role permissions, employee grants/revocations, Branch assignment and applicable context; Branch combines the stored result with current local device/session context.
- A missing `(BranchAccessSnapshotEmployeeId, PermissionCode)` row in the active snapshot is denied by default; do not synthesize a `Granted` row from absence.
- Enforce `CK_BranchAccessSnapshotPermissions_Effect_Code` with `Effect IN (1,2)`. This catalogue is independent of Central `EmployeePermissionGrantEffect` (`Grant=1`, `Revoke=2`).

### 2.4 `org.BranchAccessSnapshotDevices` — new Branch-local projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BranchAccessSnapshotDeviceId | uniqueidentifier | No | PK; UUID v4 |
| BranchAccessSnapshotId | uniqueidentifier | No | FK → BranchAccessSnapshots |
| DeviceId | uniqueidentifier | No | Central device GUID; no cross-database FK |
| DeviceCode | nvarchar(50) | No | Central approved device code |
| DeviceType | tinyint | No | Approved device type |
| DeviceStatus | tinyint | No | Last approved Central status |
| CredentialThumbprint | nvarchar(128) | Yes | Public certificate/key fingerprint only |
| SnapshotEffectiveAtUtc | datetime2(3) | No | UTC |

- Unique (BranchAccessSnapshotId, DeviceId).
- Branch cannot register, activate or revoke devices locally.
- No private key, shared secret or plaintext credential is stored in this table.

## 3. Branch-local employee session state

### 3.1 `org.BranchEmployeeSessions` — new Branch-local table

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| BranchEmployeeSessionId | uniqueidentifier | No | PK; UUID v4 |
| EmployeeId | uniqueidentifier | No | Central employee GUID; no cross-database FK |
| DeviceId | uniqueidentifier | No | Approved local snapshot device GUID |
| BranchId | uniqueidentifier | No | Validated hosting Branch identity |
| BranchAccessSnapshotId | uniqueidentifier | No | FK → local active snapshot |
| IssuedAtUtc | datetime2(3) | No | UTC |
| LastActivityAtUtc | datetime2(3) | No | UTC |
| LastCentralVerifiedAtUtc | datetime2(3) | No | UTC; must be within 24-hour policy |
| ExpiresAtUtc | datetime2(3) | No | UTC; cannot exceed Offline boundary |
| RevokedAtUtc | datetime2(3) | Yes | UTC |
| RevocationReason | nvarchar(300) | Yes | Safe reason code/details |
| RowVersion | rowversion | No | Concurrency token |

**Rules**
- A session is valid only if the Employee is active in the current approved snapshot, the Device is active in the same snapshot, BranchId matches the hosting Branch, the snapshot is active/unexpired, the session is not revoked/expired, and idle time is under 30 minutes.
- Same-snapshot membership is database-enforced by two composite local FKs with `ON DELETE NO ACTION`: `(BranchAccessSnapshotId, EmployeeId)` → `org.BranchAccessSnapshotEmployees(BranchAccessSnapshotId, EmployeeId)` and `(BranchAccessSnapshotId, DeviceId)` → `org.BranchAccessSnapshotDevices(BranchAccessSnapshotId, DeviceId)`. The matching membership unique keys are declared in §2.2 and §2.4; no column, table or cross-database FK is added, and `EmployeeId`/`DeviceId` remain Central GUID values resolved through the local snapshot membership rows. The activation/session transaction stays the atomic publication boundary; the composite FKs are the final persistence safeguard against direct writes that bypass validation (owner-approved enforcement boundary, F-41-01).
- Only the authentication/session application service can create, refresh or revoke local session rows.
- Session refresh does not extend the 24-hour Offline authorization limit.
- A new snapshot that disables an employee/device or removes the required permission invalidates affected local sessions immediately when applied.
- No bearer token or refresh-token secret is persisted here. Session credentials are handled by the approved authentication mechanism and secure platform storage.

## 4. Branch runtime policy projection

Retain TD-15 `org.BranchRuntimePolicies`: BranchRuntimePolicyId, PolicyCode, PolicyVersion, PolicyValue, EffectiveFromUtc, ReceivedAtUtc, PayloadHash, IsActive and RowVersion.

- Unique (PolicyCode, PolicyVersion).
- Filtered unique index permits one active version per PolicyCode.
- PolicyValue must pass versioned schema validation and payload hash verification before activation.
- Branch cannot create, edit, extend or publish Central policies.
- An expired policy is not locally extended. Where a policy is mandatory for operation, expiry blocks the affected capability.

## 5. Security implementation gate — owner-approved design baseline; implementation evidence pending

The cryptographic Offline credential verifier remains deliberately outside the approved relational schema and is not approved for implementation. The owner approved the threat-model proposal as the security design baseline on 2026-12-15; deployment-specific review of Argon2id parameters or any FIPS-driven alternative, cryptographic algorithms/library, OS keystore/TPM, key custody/recovery, rotation/restore, compromise response and required security/runtime tests remains mandatory before implementation or Offline enablement. The approval does not authorize credential columns, tables, EF Core mappings, DDL or migrations.

The proposal recommends a separately derived Argon2id verifier (not a copy or transformation of Central Identity PasswordHash), a signed and Branch/device-bound encrypted artifact, unique salts and credential versions, protected per-Branch/device private-key custody, explicit rotation/restore/compromise procedures, strict 24-hour expiry and fail-closed clock rollback behavior. Exact cryptographic parameters, algorithms, library and platform keystore remain subject to deployment-specific security review.

**Approval boundary (updated 2026-12-15):** the owner has approved the proposal as the security design baseline. This resolves the design-decision approval only. Offline credential verification remains disabled and is not approved for implementation until deployment-specific cryptographic/library/keystore/key-custody review is complete and the required security/runtime tests pass. Do not copy Identity PasswordHash, SecurityStamp, password reset tokens, refresh tokens or bearer credentials into Branch. No credential columns or tables are introduced by this proposal. If a reviewed design ultimately needs an opaque artifact reference/version, reconcile that shape separately before schema approval.






## 6. Required constraints and tests

- One active access snapshot per Branch database.
- One active device snapshot record per DeviceId in the active snapshot.
- Session references only the active snapshot and approved device.
- Validate 24-hour Offline ceiling and 30-minute idle timeout using injected UTC clock.
- Test snapshot expiry, clock rollback, process restart, revoked employee/device, removed permission, branch mismatch, stale snapshot, reconnect/reconciliation and duplicate snapshot application.
- Every snapshot publication and session invalidation is audited and synchronized idempotently.

## 7. Approval record

The owner delegated detailed design decisions on 2026-11-28. The Branch snapshot/session schema above is approved for physical mapping. On 2026-12-15, the owner approved the linked Offline credential-verifier threat model as the security design baseline. Deployment-specific cryptographic/platform review, protected-key custody/recovery evidence and required security/runtime tests remain mandatory before implementation or Offline enablement.


## 8. Branch device snapshot code constraints

On Branch `org.BranchAccessSnapshotDevices`, enforce `CK_BranchAccessSnapshotDevices_DeviceType_Code` with `DeviceType IN (1,2,3,4,5)` and `CK_BranchAccessSnapshotDevices_DeviceStatus_Code` with `DeviceStatus IN (1,2,3,4)`. These are exact projections of Central `RegisteredDeviceType` and `RegisteredDeviceStatus`; the Branch must not reinterpret, renumber or map them to the TD-23 asset catalogue. Snapshot application rejects an unknown code before activating the snapshot, and the SQL CHECK is the final persistence boundary.

## 9. Branch snapshot permission result code constraint

For Branch `org.BranchAccessSnapshotPermissions`, enforce the final-result catalogue with named CHECK constraint `CK_BranchAccessSnapshotPermissions_Effect_Code`: `Effect IN (1,2)`, where `Granted=1` and `Denied=2`. A missing permission row in the active snapshot is denied by default. This result catalogue is independent of Central `EmployeePermissionGrantEffect` (`Grant=1`, `Revoke=2`); the latter records permission-change operations, not the final snapshot result. Snapshot application must reject unknown Effect values before activating the snapshot.


## 10. Owner-approved snapshot activation and session continuity — 2026-12-02

The owner approved the following atomic activation contract for the Branch access snapshot:

### 10.1 Canonical payload and integrity

- The sender constructs one versioned canonical payload and computes SHA-256 over the exact UTF-8 bytes that are transmitted. The receiver verifies the hash over those same received bytes before parsing/activation; it must not deserialize and reserialize the payload to calculate a replacement hash.
- Canonicalization is versioned and deterministic: fixed property order; arrays sorted by their stable identity keys; GUIDs in lowercase hyphenated D format; UTC timestamps in one fixed ISO-8601 representation and precision; numeric values in invariant culture without locale separators or exponent notation; explicit, consistent null/omission rules; UTF-8 without BOM.
- The payload carries its canonicalization/schema version. A future canonicalization change requires a new version and compatibility tests.
- SHA-256 proves payload integrity only. It does not authenticate the sender. Snapshot delivery must independently use authenticated Central-to-Branch transport or an authenticated/signed envelope; an otherwise valid hash from an unauthenticated sender is not sufficient authorization.

### 10.2 Validation, idempotency and atomic activation

1. Verify sender authentication, payload hash, supported schema/canonicalization version, Branch identity, SourceVersion ordering and all numeric code catalogues before writing an active version.
2. Reject malformed payloads, unknown codes, invalid employee/device/permission relationships, older versions, and the same SourceVersion paired with a different payload hash.
3. Reapplying the same SourceVersion with the same hash is idempotent and produces no duplicate rows or repeated activation side effects.
4. A complete newer snapshot may supersede skipped intermediate versions; it is not necessary to receive every intermediate version.
5. Stage the header and all employee, permission and device rows; validate persisted counts/relationships; then switch the active snapshot in one Branch SQL transaction. Preserve prior snapshots as immutable history. The one-active-snapshot invariant is enforced by the approved filtered unique index. This same transaction is the lifecycle gate: it moves the Branch from the bootstrap state (zero active snapshots permitted only before first activation) to steady state (exactly one active snapshot required from then on), and negative tests cover an operational Branch left without an active snapshot and an attempt to activate a second snapshot while one is active (F-41-02, owner-approved 2026-12-09).
6. A missing permission row in the active snapshot means Denied. Explicit permission rows use Granted=1 and Denied=2; unknown values are rejected before activation.

### 10.3 Session continuity when a snapshot is activated

- Session validity is tied to the currently active snapshot. Therefore, simply activating a new snapshot without updating existing session references would unintentionally invalidate every session that references the previous snapshot.
- During activation, lock the active snapshot/session set and evaluate each non-revoked, non-expired session against the incoming snapshot in the same transaction.
- Rebind an otherwise valid session's BranchAccessSnapshotId to the new snapshot when its employee and device remain active, belong to the same Branch, and all session-level validity rules still hold. Preserve the original session identity, creation time, absolute offline deadline and idle deadline; rebinding must never renew or extend any of them.
- Revoke a session in the same transaction when its employee or device is absent, inactive, mismatched to the Branch, or the session has expired/reached its idle limit or absolute Offline deadline. Record the revocation reason/time for audit.
- Permission authorization remains request-level against the newly active snapshot. A removed or missing permission is denied immediately for the affected operation; it does not by itself require destroying an otherwise valid authenticated session. This prevents stale authorization while avoiding needless logout for unrelated permissions.
- If the activation transaction fails, neither the active snapshot pointer nor any session binding/revocation change may partially commit.
- On process restart or clock rollback, do not recalculate/extend the absolute Offline deadline. Use a trusted monotonic/UTC time strategy from the security design; the 24-hour ceiling and 30-minute idle timeout remain unchanged.

These rules resolve the prior ambiguity between “sessions reference the active snapshot” and “only affected sessions are invalidated.” This section is a design contract only; it does not authorize implementation of the offline credential verifier or its cryptographic/key-custody design.



## 10.4 SQL Server 2025 transaction-contract evidence — PR #331

The test-only `BranchAccessSnapshotActivationContractTests` fixture exercises the §10.2–10.3 persistence transaction contract on SQL Server 2025: bootstrap and exactly-one active state, rejection of a return to bootstrap after publication, child-count/relationship validation, SourceVersion monotonicity and idempotency, concurrent activation serialization, full rollback on injected failure, session rebind/revocation and unchanged session deadlines, and default-deny behavior after permission removal.

PR #331 CI passed: Physical Schema 111/111, Architecture 42/42, Central SQL 2/2, Central Domain 68/68 and Branch Domain 178/178; NuGet audit and .NET 10 build/test succeeded. Detailed results are recorded in `docs/evidence/phase-7-branch-access-snapshot-activation-evidence-2026-12-15.md`.

**Boundary:** the stored procedure exists only in the isolated test database and is not production code. This evidence validates the SQL transaction contract, not production deployment or the future Application service. The production service must later use and integration-test an equivalent atomic boundary. No production schema shape is changed or newly authorized.

## Appendix A — Explicit local FK delete behavior — Branch access snapshots

All local foreign keys in this Branch access package use ON DELETE NO ACTION (EF Core: explicitly configure DeleteBehavior.NoAction; do not rely on EF Core cascade conventions for required relationships).

| Principal | Dependent | Dependent FK column(s) | Delete action |
|---|---|---|---|
| org.BranchAccessSnapshots | org.BranchAccessSnapshotEmployees | BranchAccessSnapshotId | NO ACTION |
| org.BranchAccessSnapshotEmployees | org.BranchAccessSnapshotPermissions | BranchAccessSnapshotEmployeeId | NO ACTION |
| org.BranchAccessSnapshots | org.BranchAccessSnapshotDevices | BranchAccessSnapshotId | NO ACTION |
| org.BranchAccessSnapshots | org.BranchEmployeeSessions | BranchAccessSnapshotId | NO ACTION |
| org.BranchAccessSnapshotEmployees | org.BranchEmployeeSessions | (BranchAccessSnapshotId, EmployeeId) composite FK to the §2.2 membership unique key | NO ACTION |
| org.BranchAccessSnapshotDevices | org.BranchEmployeeSessions | (BranchAccessSnapshotId, DeviceId) composite FK to the §2.4 membership unique key | NO ACTION |

Preserve old snapshot headers and child rows as immutable audit/recovery history. A snapshot is deactivated through the atomic activation lifecycle; it is not physically deleted while employees, devices, permissions or session history reference it. BranchRuntimePolicies has no cross-database FK to Central policy rows. Central EmployeeId/DeviceId/BranchId values in Branch tables remain validated GUID correlations, not SQL foreign keys.

No cascade path may cross a Branch database boundary. These are Branch-local constraints only and do not authorize a BranchDbContext, EF mapping, DDL or migration.

### 5.1 Owner-selected platform baseline — Windows Server 2025 (2026-12-15)

The owner selected Windows Server 2025 as the target operating system for Central and Branch servers. This resolves the OS choice only. The hosting provider, physical/virtual host model, actual TPM 2.0 availability, firmware/TPM passthrough, Windows key-storage configuration, cryptographic library/parameters, key custody, rotation/recovery/backup and compromise procedures remain subject to deployment evidence. TPM 2.0 must be verified on the real target host; it must not be assumed from the OS selection. If the required protected-key capability is unavailable, Offline credential verification stays disabled until an explicitly reviewed and tested alternative is approved. This platform decision does not authorize implementation, credential persistence, EF Core mapping, DDL or migrations.


## 5.2 Owner decision — application configuration and protected key material — 2026-12-15

The owner requested that Offline verifier key settings be placed in `appsettings.json`. Adopt the following safe configuration contract for the future implementation:

- Environment-independent, non-secret settings may be represented in the normal `appsettings.json`: verifier profile/version, algorithm identifier, approved parameter-profile identifier, key purpose, key identifier/version, and the Windows certificate-store location/store name plus certificate thumbprint or other opaque key reference.
- Environment-specific references and overrides belong in the corresponding environment configuration (for example `appsettings.Production.json`) or deployment configuration, with strict file ACLs and secret/configuration scanning. Do not commit production-specific identifiers or deployment secrets to source control unless they are explicitly classified as non-sensitive.
- **Never place private signing/decryption keys, symmetric master keys, passwords, raw key bytes, or recoverable secret material in `appsettings.json`, environment JSON files, source control, logs, or ordinary backup copies.** A JSON file is configuration, not a protected key vault.
- On Windows Server 2025, the application resolves the configured key identifier/thumbprint from the Windows Certificate Store (LocalMachine scope where appropriate); private-key access is granted only to the dedicated least-privilege service identity. Prefer a non-exportable private key protected by TPM-backed/CNG provider when the actual host supports and proves it. The certificate thumbprint is a locator, not the private key.
- Key generation/import, per-Branch/device isolation, rotation, revocation, backup/recovery custody, restore drills and compromise response must be documented and tested. Back up recoverable key material only through the approved protected key-backup ceremony, separately from application configuration and ordinary database backups.
- Missing certificate, inaccessible private key, unsupported algorithm/profile, failed integrity/authentication, expired/revoked key or untrusted platform state must fail closed; do not silently fall back to plaintext files or an embedded key.
- The final cryptographic library, algorithms and exact parameters remain subject to the existing deployment-specific security review. This configuration decision does not select or approve those values and does not authorize implementation or Offline enablement.

This records the owner's configuration preference while preserving the existing Phase 7 security gate. It does not add credential columns/tables or alter the approved relational schema.
