# Phase 7 — Offline Credential Verifier Threat Model and Security Decision Proposal

**Date:** 2026-12-13
**Scope:** Branch offline employee authentication; Central-to-Branch verifier publication; local key custody and recovery.
**Status:** Owner-approved security design baseline (2026-12-15); implementation remains blocked pending deployment-specific security review and required tests.
**Amended on 2026-12-31:** the branch makes and protects the verifier itself, so sections 3.2 and 4 no longer apply as written (TD-65, decision 1).
**Authority:** TD-29, TD-41 and TD-54.

## 1. Owner decision — approved 2026-12-15

The project owner approved this proposal as the security design baseline. The approval covers the threat model, independently derived Argon2id verifier direction, signed and Branch/device-bound encrypted artifact, per-Branch/device protected key custody, rotation/restore/compromise controls, strict expiry and fail-closed behavior. Exact Argon2id parameters, any justified FIPS alternative, public-key algorithm/key sizes, cryptographic library, OS keystore/TPM integration and recovery ceremony remain subject to deployment-specific security review. This approval does not authorize implementation, Offline enablement, schema changes or credential columns/tables. Required security/runtime tests and platform capability evidence remain mandatory.

## 1. Decision scope

Approve or amend the security contract below before any offline credential-verifier code is written. This proposal intentionally does not add relational columns or tables. If an opaque artifact reference/version is ultimately needed, its Domain representation must be approved before persistence is implemented under TD-54.

## 2. Assets and trust boundaries

| Asset | Security objective |
|---|---|
| Employee password | Never persisted or logged in plaintext; never copied to Branch |
| Central Identity PasswordHash/SecurityStamp | Remain Central-only; never copied to Branch |
| Offline verifier artifact | Allows bounded local password verification without becoming a reusable bearer credential |
| Branch decryption key | Non-exportable where supported; unique per Branch/device trust boundary |
| Central signing key | Authenticates verifier publication; unavailable to Branch runtime |
| Snapshot/session state | Bound to the active Branch access snapshot, approved employee and registered device |
| Audit evidence | Records outcomes and correlation metadata only; never password, verifier hash, salts, key material or tokens |

Assume an attacker may read or modify a Branch database backup, copy a verifier artifact, control an ordinary Branch application account, roll back a database/clock, or temporarily disconnect the Branch. A full compromise of the Branch host/OS or its hardware-protected private key is a higher-severity compromise and cannot be made safe by database encryption alone.

## 3. Proposed verifier construction

1. Generate a verifier independently of ASP.NET Identity's Central PasswordHash. Do not hash the Central PasswordHash as a substitute for the employee password.
2. At an authenticated Central credential-enrollment/password-change boundary, derive a separate offline verifier from the employee-entered password using **Argon2id**, a unique cryptographically random salt per employee credential version, and a versioned parameter set. Benchmark the selected memory/time/parallelism parameters on the minimum supported Branch hardware; select parameters no weaker than the current OWASP Password Storage guidance at implementation time. Store algorithm and parameter identifiers with the artifact so future upgrades are explicit.
3. Where a validated/FIPS-constrained deployment cannot use Argon2id, require a documented exception and use a separately reviewed PBKDF2-HMAC-SHA-256 profile with a work factor meeting the current OWASP recommendation. Do not silently downgrade between algorithms.
4. The Branch receives only the derived verifier artifact, never the password or Central Identity hash. The artifact is not a token and cannot authenticate to Central APIs.
5. Use constant-time verifier comparison. Apply per-employee and per-device throttling, progressive delay, bounded attempts, and auditable lockout/recovery behavior. Do not reveal whether an employee identifier exists.
6. Use a credential version and issued/expiry timestamps. A password change, employee disablement, device revocation or explicit Central revocation invalidates the previous artifact at the next successful synchronization. Offline exposure is bounded by the existing 24-hour maximum and 30-minute idle timeout; no local extension is permitted.

## 4. Artifact authenticity, confidentiality and binding

Proposed envelope contract:

- Canonical, versioned payload: BranchId, EmployeeId, registered DeviceId (or the explicitly approved Branch device scope), credential version, verifier algorithm/parameters, salt, verifier output, issued-at UTC, expires-at UTC, Central snapshot/version reference and artifact identifier.
- Central signs the canonical payload with a dedicated signing key. Branch pins the Central verification key and rejects invalid signatures, unknown key IDs, unsupported schema/algorithm versions, wrong Branch/device/employee binding, expired artifacts and replayed older credential versions.
- Encrypt the artifact for the intended Branch/device using an envelope-encryption design with authenticated encryption (AES-256-GCM for the data envelope) and a recipient public key. Keep encryption and signing keys separate. Never reuse a GCM nonce with the same key.
- The corresponding private decryption key is generated and protected on the Branch host/device using an OS-backed keystore and hardware protection (TPM/HSM) where available. The key is not stored beside the ciphertext in the database or in application configuration.
- If the supported deployment cannot provide the required protected key custody, the Branch must not enable Offline credential verification until an explicit, documented compensating-control decision is approved. Do not fall back to a shared fleet-wide symmetric key or a plaintext key in appsettings.

The exact public-key algorithm, key sizes, platform APIs and approved cryptographic library must be selected in an implementation security review against the actual supported deployment OS/runtime. This document does not choose an unverified package or claim a completed penetration test.

## 5. Restore, rotation and compromise

- Use separate keys per Branch trust boundary; compromise of one Branch must not decrypt other Branch artifacts.
- Version signing and recipient-encryption keys independently. Support overlapping verification during planned rotation, explicit retirement, and rejection of retired key IDs after the defined transition window.
- Backups contain encrypted artifacts only. A restored Branch database without its matching protected private key remains unable to verify offline credentials; it must reconnect and re-enrol/reprovision rather than bypass protection.
- Key backup/escrow, if required for disaster recovery, must use a separately protected recovery authority, dual control and an audited restore ceremony. Do not export private keys into ordinary database or application backups.
- On suspected Branch host/key compromise: disable Offline authentication for that Branch, revoke its recipient key and affected verifier versions centrally, rotate/reprovision the Branch key, force online re-verification, investigate audit evidence, and reissue artifacts only after the host is trusted.
- Device replacement requires explicit Central device registration and fresh artifact issuance; copying the old artifact or private key is prohibited.

## 6. Runtime and clock rules

- Offline authentication requires a currently valid signed artifact, active employee/device membership in the active Branch snapshot, matching Branch/device binding, and unexpired 24-hour Central-verification window.
- Use an injected UTC clock and persist the last trusted Central time/version. Detect wall-clock rollback or implausible time discontinuity; fail closed for Offline authentication until trusted time is re-established. A process restart must not reset the 24-hour or idle window.
- Snapshot activation, verifier replacement and session binding must be atomic with the approved snapshot activation contract in TD-41. A failed publication cannot partially activate credentials or preserve a session against a revoked/old snapshot.
- Reconnection does not immediately restore sensitive operations: follow the approved durable synchronization, snapshot refresh, pending-work reconciliation and Central authorization sequence.

## 7. Required tests before implementation gate closure

- Positive/negative verifier vectors, unique salts, algorithm/parameter version parsing, constant-time comparison review and password-change reissue.
- Wrong Branch, wrong Device, wrong Employee, expired artifact, stale credential version, invalid signature, altered ciphertext/tag, unknown key ID and unsupported schema/algorithm rejection.
- Replay/rollback of an older artifact and duplicate publication idempotency.
- Per-employee/device throttling, lockout/recovery, no user enumeration, and proof that logs/telemetry contain no password/verifier/salt/key/token.
- Employee disablement, device revocation, snapshot replacement, disconnect/reconnect and 24-hour/30-minute boundaries.
- Clock rollback, process restart, database restore without key, protected-key restore ceremony, key rotation/retirement and Branch key compromise.
- Verify that no Central PasswordHash, SecurityStamp, refresh token, reset token or bearer credential exists in Branch storage, logs, backups or sync payloads.
- Security review of the selected crypto library/platform keystore, threat-model sign-off and deployment-specific penetration/abuse testing.

## 8. Explicit non-goals and prohibitions

- No Central Identity PasswordHash/SecurityStamp/token replication.
- No shared symmetric secret across Branches.
- No plaintext private key in SQL, source control, environment files or ordinary backups.
- No offline verifier extension beyond the approved 24-hour maximum.
- No silent cryptographic downgrade, key reuse, nonce reuse, or bypass when key material is missing.
- No schema change is proposed here; any artifact reference/version column requires a separate documented schema decision.

## 9. Approval record

| Decision | Status |
|---|---|
| Threat model and assets | **Owner-approved design baseline — 2026-12-15** |
| Argon2id verifier profile | **Approved as the default design direction**; exact parameters/library pending implementation security review |
| Signed, Branch/device-bound encrypted artifact | **Approved as the design direction**; algorithms/platform APIs pending deployment review |
| Protected private-key custody and recovery | **Mandatory and owner-approved**; platform capability and recovery ceremony pending |
| Offline enablement | **Still blocked** until platform review and required security/runtime tests pass |
| EF Core / DbContexts / DDL / migrations | Not authorized by this proposal |

**Conclusion:** The owner has approved this proposal as the security design baseline. This closes the owner-decision ambiguity only; it does not close the implementation and security evidence gates under TD-54 or authorize credential-verifier implementation. The implementation team must complete deployment-specific platform/cryptographic review and produce the required runtime/security evidence before Offline enablement.