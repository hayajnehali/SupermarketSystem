# Phase 6 — SQL Server 2025 verification evidence

**File:** `docs/evidence/phase-6-sqlserver-2025-evidence.md`
**Purpose:** save the run results and evidence required by Phase 6 of `docs/roadmaps/ROADMAP-TO-API.md` («التحقق الشامل باستخدام SQL Server 2025 … حفظ نتائج التشغيل والأدلة ضمن ملفات المشروع»).
**Evidence standard:** execution evidence as defined in TD-52 §2 (positive/negative tests on an isolated SQL Server 2025 instance, contract-DDL scope only). This file records what was actually executed; nothing here is inferred.
**Rule reminder:** isolated contract-DDL tests are not proof that the production schema was deployed or approved (roadmap rule 6). No migration exists yet; EF Core remains gated by TD-52 §4.

## 1. Environment (all runs below)

| Item | Value |
|---|---|
| Date | 2026-12-12 |
| SQL Server | SQL Server 2025 — container `sqlserver2025-f47`, image `mcr.microsoft.com/mssql/server:2025-latest`, port `14333` |
| Server version | `ProductVersion` starts with `17.` (asserted by every test via `SqlServer2025TestDatabase.CreateAsync`) |
| Connection | environment variable `SUPERMARKET_SQLSERVER_TEST_CONNECTION` (`Data Source=localhost,14333;User ID=sa;…;TrustServerCertificate=True;Encrypt=True`) |
| Test databases | one throwaway database per test, created and dropped by the test harness |
| Commit under test | `3ecb0b9` (branch `test/phase6a-messaging-check-evidence`) |
| Pull request | #294 |

## 2. Commands executed and results (Phase 6a, 2026-12-12)

| # | Command | Result |
|---|---|---|
| 1 | `dotnet build -c Release SupermarketSystem.sln` | **Build succeeded — 0 errors, 0 warnings** |
| 2 | `dotnet test -c Release tests/PhysicalSchema.SqlServer2025.IntegrationTests --filter FullyQualifiedName~DurableMessaging` | **9/9 passed** (7 contract facts + 2 registry-parity facts) |
| 3 | `dotnet test -c Release SupermarketSystem.sln` (full suite, same environment) | **336/336 passed, 0 failed** |

Full-suite breakdown (command 3):

| Test project | Passed | Total |
|---|---:|---:|
| Central.Domain.UnitTests | 68 | 68 |
| Branch.Domain.UnitTests | 178 | 178 |
| Architecture.Tests | 39 | 39 |
| Central.SqlServer.IntegrationTests | 2 | 2 |
| PhysicalSchema.SqlServer2025.IntegrationTests | 49 | 49 (40 pre-existing + 9 new) |
| **Total** | **336** | **336** (327 pre-existing + 9 new) |

## 3. What this evidence proves (Phase 6a scope)

Test files added in PR #294:

| File | Evidence |
|---|---|
| `tests/PhysicalSchema.SqlServer2025.IntegrationTests/Infrastructure/DurableMessagingContractSchemas.cs` | Isolated contract DDL derived from TD-12 §3/§9.2/§10.1: Central = 35 named CHECKs, Branch = 26 (`sync.BranchCommands` is Central-only per TD-12 §1), plus PK/unique/filtered indexes |
| `tests/PhysicalSchema.SqlServer2025.IntegrationTests/DurableMessagingCheckContractTests.cs` | Positive/negative execution evidence |
| `tests/PhysicalSchema.SqlServer2025.IntegrationTests/DurableMessagingCheckRegistryParityTests.cs` | TD-36 ↔ TD-37 ↔ contract-DDL name and exact-predicate parity for all 35 checks |

Coverage proven by executed tests:

| Evidence item | Result |
|---|---|
| TD-12 §9.2 payload CHECKs (12 named) | Positive rows accepted; non-JSON payloads and oversize payloads (262144-byte envelope / 65536-byte outcome via `REPLICATE`) rejected with error 547 |
| TD-12 §9.2/§10.1 row-local CHECKs (21 shared + BranchCommands) | Valid state/sequence rows accepted; out-of-range codes, negative attempt counts/schema versions rejected with 547 |
| TD-12 §10.1 pairing CHECKs (10 named) | Leased/acknowledged/quarantined/terminal rows rejected when lease/outcome/error fields are missing or a terminal row keeps its lease — all rejected with 547 |
| Reserved status value | `BranchCommands.CommandStatus = 3` rejected with 547 (not an assignable value) |
| `sys.check_constraints` catalog equality | Central = exactly the 35 registry names; Branch = exactly 26; `BranchCommands` table absent in Branch |
| Unique/filtered keys | Duplicate `MessageId` (Outbox), `(SourceSystem, MessageId)` (Inbox, same MessageId from the other source stays distinct), both `ProcessedOperations` filtered uniques (branch-scoped and branch-NULL), `CommandId`, `(BranchId, OperationId, CommandType)`, `(Direction, BranchId, StreamName)` and the filtered aggregate-sequence unique — all duplicate inserts rejected with 2601/2627 |
| Registry parity | TD-36 and TD-37 contain exactly the same 35 names; every approved predicate is preserved verbatim in TD-36, in the TD-37 source certificate and in the contract DDL (`CHECK (predicate)`) |

## 4. Findings covered by this evidence

| Finding | State after PR #294 |
|---|---|
| F-51-01 (messaging payload CHECK contracts) | SQL Server 2025 contract evidence recorded |
| F-51-02 (TD-12 named row-local CHECK registry) | SQL Server 2025 contract evidence recorded |
| F-51-03 (ten lease/status/outcome pairing CHECKs) | SQL Server 2025 contract evidence recorded |

Ledger recount after this run: **13** findings with recorded SQL Server 2025 contract evidence, **36** design-only with evidence pending, 0 without disposition, 1 release guardrail (TD-52 §2.E counts line, 2026-12-12).

## 5. Explicitly not covered (remain open gates)

- **Non-DDL findings** stay pending as runtime/application gates: F-48-03 (atomic task-creation transaction contract), F-51-04 (retention/purge behavior — TD-12 §11), F-46-04 (return valuation persistence/concurrency), F-47-04 (per-tender cap arithmetic).
- Phases 6b–6d (fulfillment/CRM composite keys and `LoyaltyAccountId`, operations/access snapshot index and `CashDepositLines`, and the final full-suite evidence run) are appended to this file as they complete.
- Concurrency, replay, rollback and delete-behavior evidence beyond the executed cases, and the final whole-package owner sign-off (TD-52 §3 workstream 6), remain open.
