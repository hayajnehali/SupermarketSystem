# TD-41 — Central Identity and Branch Access Physical Audit (Batch 1)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #239 merge (`376323ffd4128f2c8f2ddf8efa6f4dd02dc1335d`)  
**Scope:** TD-13 Identity/Organization inventory and the related Central/Branch physical definitions in TD-15, TD-14, TD-32A and TD-32D.  
**Status:** Inventory/source reconciliation completed for this batch; field-level closure is blocked by the findings below. This is not final Central/Branch schema approval.

## 1. Audit method and limits

This batch checks that each TD-13 Identity/Organization table has an authoritative physical-definition location, that Central authority and Branch projection ownership remain distinct, and that documented relationships and local delete behavior are represented in the physical supplements.

A source definition being present is not proof that every column, key, FK, index, CHECK, precision, rowversion, projection rule or transaction boundary has passed final row-by-row verification. No SQL Server catalog was available to establish that constraints exist, are enabled/trusted, or behave as specified. No EF Core mapping or migration is implied.

## 2. TD-13 inventory-to-physical-source crosswalk

All 20 Identity/Organization entries in TD-13 §3.1 have a corresponding physical-definition source. Fourteen are Central-owned and six are Branch-owned or Branch-local projections.

| # | Table | Physical source | Ownership result |
|---:|---|---|---|
| 1 | `auth.Users` | TD-32A §3.1 | Central Identity authority |
| 2 | `auth.UserRoles` | TD-32A §3.2 | Central; references the existing `org.Roles` catalogue |
| 3 | `auth.LoginAttempts` | TD-32A §3.3 | Central append-only authentication history |
| 4 | `auth.CustomerSessions` | TD-32A §8.1 | Central customer-session persistence; separate from employee sessions |
| 5 | `org.Branches` | TD-15 §3.1; TD-32A §14.6 | Central branch master |
| 6 | `org.Employees` | TD-15 §3.2; TD-32A §§14.4, 14.6 | Central employee profile; unique required Identity UserId |
| 7 | `org.EmployeeBranchAssignments` | TD-15 §3.3; TD-32A §14.6 | Central effective-dated assignment history |
| 8 | `org.Roles` | TD-15 §3.4; TD-32A §§14.3, 14.6 | Central RBAC catalogue and the single IdentityRole<Guid> store |
| 9 | `org.Permissions` | TD-15 §3.4; TD-32A §14.6 | Central permission catalogue |
| 10 | `org.RolePermissions` | TD-15 §3.5; TD-32A §14.6 | Central role-permission relationship |
| 11 | `org.EmployeePermissionGrants` | TD-15 §3.6; TD-32A §14.6 | Central employee-specific permission changes |
| 12 | `org.RegisteredDevices` | TD-15 §3.7; TD-32A §§14.2, 14.4, 14.6 | Central device authority; Branch receives a separate approved snapshot |
| 13 | `org.EmployeeSessions` | TD-15 §3.8; TD-32A §§14.1, 14.2, 14.4, 14.6 | Central employee-session authority |
| 14 | `org.RuntimePolicies` | TD-15 §3.11; TD-32A §§14.4, 14.6 | Central runtime-policy authority |
| 15 | `org.BranchAccessSnapshots` | TD-15 §3.9; TD-32D §2.1 | Branch-local approved snapshot header |
| 16 | `org.BranchAccessSnapshotEmployees` | TD-15 §3.10; TD-32D §2.2 | Branch-local employee authorization snapshot |
| 17 | `org.BranchAccessSnapshotPermissions` | TD-15 §3.10; TD-32D §§2.3, 9 | Branch-local final permission results |
| 18 | `org.BranchAccessSnapshotDevices` | TD-32D §§2.4, 8 | Branch-local device-validation projection |
| 19 | `org.BranchEmployeeSessions` | TD-32D §3.1 | Branch-local offline session state |
| 20 | `org.BranchRuntimePolicies` | TD-15 §3.12; TD-32D §4 | Branch-local projection of Central policies |

**Crosswalk result:** 20/20 inventory entries have an identifiable physical-definition source. This is source coverage only; it is not a pass of the complete column/key/index audit.

## 3. Reconciliations confirmed in the source documents

1. **Identity profile ownership:** `auth.Users` is the only Central Identity user store. `org.Employees` and `crm.Customers` are separate business profiles with unique required UserId relationships. AccountType/profile exclusivity is an Application Layer transaction invariant; no cross-table XOR CHECK or trigger is approved.
2. **Role ownership:** `org.Roles` is the sole role catalogue and IdentityRole<Guid> store. Do not create a second `auth.Roles` table. `auth.UserRoles` references `org.Roles`.
3. **Session separation:** Central `org.EmployeeSessions`, Branch `org.BranchEmployeeSessions`, and Central `auth.CustomerSessions` have different ownership and security responsibilities. Central credentials/tokens are not copied into Branch session rows.
4. **Projection boundary:** Branch device, employee, permission and runtime-policy rows are local projections. Central GUIDs retained in Branch are correlation identities unless a Branch-local FK is explicitly defined; no cross-database FK is introduced.
5. **Delete behavior:** TD-32A §14.6 and TD-32D Appendix A explicitly specify NO ACTION for the local FKs they enumerate. This audit does not infer cascade behavior from EF Core conventions.

## 4. Findings requiring resolution before package sign-off

### F-41-01 — BranchEmployeeSessions does not declare same-snapshot employee/device FKs

**Severity:** High — referential-integrity ambiguity.

TD-32D §3.1 stores `EmployeeId`, `DeviceId` and `BranchAccessSnapshotId` in `org.BranchEmployeeSessions`. TD-32D §2.2 and §2.4 define unique keys on:

- `BranchAccessSnapshotEmployees(BranchAccessSnapshotId, EmployeeId)`
- `BranchAccessSnapshotDevices(BranchAccessSnapshotId, DeviceId)`

At the initial audit baseline, the BranchEmployeeSessions FK inventory did not enumerate the session-to-snapshot-employee and session-to-snapshot-device relationships. The owner-approved F-41-01 disposition below resolves that gap by adding both composite local FKs to TD-32D §3.1 and Appendix A, and TD-14 §2 now lists all three dependencies.

**Required decision:** explicitly choose and document the enforcement boundary. The database-enforced option is to add composite local FKs:

- `(BranchAccessSnapshotId, EmployeeId)` → `BranchAccessSnapshotEmployees(BranchAccessSnapshotId, EmployeeId)`
- `(BranchAccessSnapshotId, DeviceId)` → `BranchAccessSnapshotDevices(BranchAccessSnapshotId, DeviceId)`

If the owner chooses transaction-only enforcement instead, document the exact atomic validation/locking contract and the accepted direct-write limitation. Do not silently add either behavior during EF mapping.

**Disposition — design reconciled (2026-12-09):** the owner chose the database-enforced option. `BranchEmployeeSessions` now declares two composite local `ON DELETE NO ACTION` FKs — `(BranchAccessSnapshotId, EmployeeId)` → `BranchAccessSnapshotEmployees(BranchAccessSnapshotId, EmployeeId)` and `(BranchAccessSnapshotId, DeviceId)` → `BranchAccessSnapshotDevices(BranchAccessSnapshotId, DeviceId)` — referencing the matching membership unique keys already declared in TD-32D §2.2/§2.4. No column, table or cross-database FK is added; `EmployeeId`/`DeviceId` remain Central GUID values resolved through the local membership rows. The activation/session transaction remains the atomic publication boundary and the FKs are the final persistence safeguard against direct writes. TD-32D §3.1/Appendix A and TD-14 §2 are aligned. SQL Server 2025 positive/negative composite-FK evidence is recorded in PR #307 (isolated contract DDL only; no production deployment is claimed). No EF Core, DDL or migration is authorized.

### F-41-02 — Active-snapshot invariant needs an explicit bootstrap state

**Severity:** Medium — lifecycle/constraint ambiguity.

TD-32D §2.1 describes exactly one active snapshot and a filtered unique index on IsActive=1. That index enforces *at most* one active row; it does not enforce that an active row exists. The document does not explicitly distinguish initial Branch provisioning (before the first valid snapshot) from steady state after activation.

**Required decision:** state whether zero active snapshots are permitted only before first successful activation, and whether every operational Branch must have exactly one active snapshot thereafter. Keep the filtered unique index for the at-most-one database guarantee; document the lifecycle transaction that establishes the required post-activation state.

**Disposition — design reconciled (2026-12-09); SQL Server 2025 transaction-contract evidence extended in PR #331 (2026-12-15):** the owner approved the lifecycle exactly as proposed: zero active snapshots are permitted only during initial Branch provisioning before the first successful activation, and every operational Branch must have exactly one active snapshot from that activation onward. The approved filtered unique index on `IsActive = 1` remains the database at-most-one guarantee. PR #307 verifies bootstrap/at-most-one index behavior. PR #331 adds SQL Server 2025 transaction-fixture tests for post-activation exactly-one, fail-closed handling if an operational Branch has no active snapshot, persisted child counts/relationships, atomic rollback, serialized concurrent SourceVersion publication, idempotency/hash conflicts, session rebinding/revocation and unchanged session deadlines. CI passed 111/111 Physical Schema tests, 42/42 Architecture tests, 2/2 Central SQL tests, 68/68 Central Domain tests and 178/178 Branch Domain tests. The procedure is test-only and does not prove production Application-service integration or deployment. No column, index or table is added.

### F-41-03 — TD-14 relationship inventory omits BranchEmployeeSessions dependencies

**Severity:** Medium — relationship traceability gap.

TD-14 §2 lists the snapshot header-to-employee and employee-to-permission relationships, but does not list BranchEmployeeSessions' dependency on its snapshot, employee snapshot entry and device snapshot entry. This must be reconciled with the enforcement decision for F-41-01 so the logical relationship matrix and physical FK contract cannot diverge.

**Disposition — design reconciled (2026-12-09):** TD-14 §2 now lists all three `BranchEmployeeSessions` dependencies — the snapshot FK and the two composite same-snapshot employee/device FKs — consistent with the F-41-01 enforcement decision; no divergence remains between the logical matrix and the physical FK contract for these relationships.

## 5. Evidence still outstanding

- **F-41-01 — recorded in PR #307:** SQL Server 2025 integration tests exercise valid and mismatched same-snapshot employee/device composite FKs, reject deletion of referenced membership rows, and inspect both FKs as enabled/trusted with `NO ACTION`. This is isolated contract DDL evidence, not production-schema verification.
- **F-41-02 — SQL Server 2025 transaction-contract evidence in PR #331, in addition to PR #307:** bootstrap/at-most-one index behavior; operational zero-active state rejected; exactly-one after activation; child-count/relationship validation; monotonic SourceVersion, idempotency and hash-conflict handling; rollback of header/children/active pointer/session changes; serialized concurrency; eligible-session rebinding without deadline extension; invalid-session revocation; and default-deny behavior when a permission row is removed. CI passed 111/111 Physical Schema tests. The fixture is not production code; actual Application-service integration remains required when that service is implemented.
- Remaining SQL Server 2025 positive/negative tests for all local CHECKs, unique/filtered indexes and FK combinations in this package.
- Verification through SQL Server metadata that all remaining constraints are enabled and trusted and that FK delete actions are NO ACTION.
- **F-41-02 transaction-contract evidence (PR #331):** SQL Server 2025 tests cover publication rollback/concurrency, idempotency/replay, session rebinding/revocation and preservation of absolute/idle deadlines. The production Application service must later prove it uses the same transaction boundary; deployment-specific cryptographic/key-custody tests remain separate.
- Offline credential-verifier threat-model baseline is owner-approved (2026-12-15); deployment-specific cryptographic parameters/library, OS keystore/TPM, protected key custody/recovery and required security/runtime tests remain mandatory before implementation or Offline enablement under TD-32D §5.
- Full Central and Branch package audit and explicit whole-package owner sign-off remain open.

## 6. Batch disposition

- TD-13 source crosswalk: **20/20 located**.
- Ownership/projection boundary: **documented at source level; runtime proof pending**.
- F-41-01: **design reconciled; isolated SQL Server 2025 contract evidence recorded in PR #307** (same-snapshot composite FKs, mismatch rejection, NO ACTION delete blocking, enabled/trusted metadata). F-41-03: **design reconciled 2026-12-09; SQL evidence not applicable beyond the relationship contract** and remains included in the package audit. F-41-02: **design reconciled; SQL Server 2025 transaction-contract evidence recorded in PR #331** in addition to PR #307's filtered-index evidence (111/111 Physical Schema CI passed); production Application-service integration and deployment-specific security tests remain separate gates. No production schema shape was changed.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover the Product Catalog Central authority and Branch read-only projections, using TD-13 §3.2, TD-14 §3, TD-16, TD-32B and TD-32K. Findings must be recorded before any physical mapping is changed.
