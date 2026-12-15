# Phase 7 — Branch access snapshot activation evidence

**Finding:** F-41-02 — active-snapshot bootstrap and atomic publication lifecycle  
**PR:** #331 — test: verify atomic Branch access snapshot activation  
**Test commit:** `79b5b101bcd9930a5bd508823f303f27c7b9a2de`  
**Date:** 2026-12-15

## SQL Server 2025 evidence

The PR CI completed successfully:

| Check | Result |
|---|---:|
| Physical schema integration tests (SQL Server 2025) | 111/111 passed |
| Architecture tests | 42/42 passed |
| Central SQL integration tests | 2/2 passed |
| Central Domain unit tests | 68/68 passed |
| Branch Domain unit tests | 178/178 passed |
| NuGet direct/transitive license audit | Passed |
| .NET 10 build and test workflow | Passed |

The five test suites contain 401 passing tests in total (111 + 42 + 2 + 68 + 178). The license audit and build workflow also succeeded.

## F-41-02 behavior exercised

The new `BranchAccessSnapshotActivationContractTests` fixture exercises the approved TD-32D §2.1 and §10.2–10.3 transaction contract:

1. First activation moves a Branch from the permitted bootstrap state (zero active snapshots) to exactly one active snapshot.
2. An operational Branch with prior snapshot history cannot silently return to the zero-active bootstrap state.
3. SourceVersion is monotonic; same version + same hash is idempotent; same version + different hash is rejected.
4. Concurrent publications serialize and leave the highest accepted SourceVersion active.
5. A failed publication rolls back the new header and child rows, active pointer, session rebinding and revocation changes.
6. Valid sessions rebind to the new snapshot without changing IssuedAtUtc, LastActivityAtUtc, LastCentralVerifiedAtUtc or ExpiresAtUtc.
7. Sessions with removed employees, inactive devices, Branch mismatch, expiry, idle timeout or expired Offline authorization are revoked in the same transaction.
8. Removing a permission does not unnecessarily destroy a valid session; absence of the permission row in the new snapshot remains denied by default.

The existing `BranchAccessSnapshotIntegrityTests` continues to verify the filtered unique index: bootstrap is allowed, a second active snapshot is rejected, inactive snapshots are allowed, and the index is inspected through SQL Server metadata. PR #307 continues to provide F-41-01 same-snapshot composite-FK evidence.

## Evidence boundary

The activation procedure is created only inside the isolated SQL Server test database as a transaction-contract fixture. It is **not** a production stored procedure or Application service, and it does not prove production deployment. Its transaction-owned application lock is a test-fixture serialization mechanism, not a newly approved production schema object or a mandatory implementation choice.

F-41-02 now has SQL Server 2025 transaction-contract evidence in addition to the PR #307 filtered-index evidence. Production Application-service integration must still implement and test the same atomic boundary; the deployment-specific Offline credential-verifier library, cryptographic parameters, OS keystore/TPM, key custody/recovery, rotation/restore and security tests remain separate gates. No production DDL, EF Core mapping, DbContext or migration is introduced or authorized by this evidence.
