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

## 6. Phase 6b — Online/Fulfillment + CRM/Loyalty contract evidence (2026-12-12, PR #295)

**Commit under test:** `db74c55` (branch `test/phase6b-fulfillment-crm-evidence`, based on merged Phase 6a `c3448a9`). **Pull request:** #295.

### 6.1 Commands executed and results

| # | Command | Result |
|---|---|---|
| 1 | `dotnet build -c Release SupermarketSystem.sln` | **Build succeeded — 0 errors, 0 warnings** |
| 2 | `dotnet test -c Release tests/PhysicalSchema.SqlServer2025.IntegrationTests --filter FullyQualifiedName~FulfillmentCrm` | **18/18 passed** (7 CHECK facts + 9 key/FK facts + 2 registry-parity facts) |
| 3 | `dotnet test -c Release SupermarketSystem.sln` (full suite, `--no-build`, same environment) | **354/354 passed, 0 failed** |

Full-suite breakdown (command 3):

| Test project | Passed | Total |
|---|---:|---:|
| Central.Domain.UnitTests | 68 | 68 |
| Branch.Domain.UnitTests | 178 | 178 |
| Architecture.Tests | 39 | 39 |
| Central.SqlServer.IntegrationTests | 2 | 2 |
| PhysicalSchema.SqlServer2025.IntegrationTests | 67 | 67 (49 pre-existing + 18 new) |
| **Total** | **354** | **354** (336 pre-existing + 18 new) |

### 6.2 What this evidence proves (Phase 6b scope)

Test files added in PR #295:

| File | Evidence |
|---|---|
| `tests/.../Infrastructure/FulfillmentCrmContractSchemas.cs` | Isolated contract DDL derived from TD-22 column definitions, TD-32I §8 keys/FKs and TD-36 §13/§15 checks: Central = 24 named CHECKs, 8 unique constraints + 1 filtered unique index, 16 NO ACTION FKs; Branch = 3 named CHECKs + 2 NO ACTION FKs |
| `tests/.../FulfillmentCrmCheckContractTests.cs` | Positive/negative execution of all 27 in-scope CHECKs + `sys.check_constraints` catalog equality (exactly 27 names, enabled and trusted) |
| `tests/.../FulfillmentCrmKeyFkContractTests.cs` | Unique/filtered-index catalog (8 + 1), 18-FK catalog (16 Central + 2 Branch, all NO ACTION enabled and trusted), positive/negative tuple proofs per relationship |
| `tests/.../FulfillmentCrmCheckRegistryParityTests.cs` | TD-36 ↔ TD-37 ↔ contract-DDL name parity for exactly the 27 names, with the exact approved predicate preserved verbatim in all three |

Coverage proven by executed tests:

| Evidence item | Result |
|---|---|
| TD-36 §15 seven Central row-local CHECKs | Approved values accepted; zero/negative quantities, invalid periods and attempt count 0 rejected with 547 |
| `CK_FreeDeliveryRules_ConditionPayload_Size` (8192) and `..._IsJson` | Exact 8192-byte payload accepted, 8194-byte payload and non-JSON text rejected (547) |
| LoyaltyProgramRules six CHECKs | Valid payloads/periods accepted; oversize 16384-byte boundary (16386 rejected), non-JSON, `PointsValidityDays = 0` and inverted effective period rejected (547) |
| Loyalty ledger + phone verification CHECKs | Positive earned/allocation points and valid expiry/attempt rows accepted; zero/negative points, `Remaining > Earned`, inverted expiry and negative attempt count rejected (547) |
| CRM row-locals + `SourceType` | Distinct duplicate-resolution columns and ordered unassignment accepted; identical columns and unassignment-before-assignment rejected (547); SourceType 1..5 accepted, 0 and 6 rejected (547) |
| Branch three CHECKs | Picked ≤ ordered and non-negative, trimmed-non-empty barcode and positive returned quantity accepted; violations rejected (547) |
| `sys.check_constraints` catalog | Central = exactly the 24 in-scope names, Branch = exactly 3; all enabled and trusted with stored definitions |
| Unique/filtered keys | 8 alternate-key uniques reject duplicate tuples (2601/2627); `UX_ComplaintAssignments_CustomerComplaintId WHERE UnassignedAtUtc IS NULL` allows one active assignment, rejects a second active one, allows new assignments after unassignment |
| FK catalog | Exactly 18 finding-scoped FKs (16 Central + 2 Branch), all `ON DELETE NO ACTION` (`delete_referential_action = 0`), enabled and trusted |
| FK tuple behavior | Wrong-branch task, wrong-customer notification/dispute, wrong-city area, missing inventory parent, wrong-account allocation, foreign-actor matrix and mismatched complaint assignment/action pairs all rejected (547); NO ACTION delete blocking proven; NOT NULL `LoyaltyAccountId` rejects NULL (515) |
| Registry parity | TD-36 and TD-37 both contain exactly the same 27 names; every approved predicate preserved verbatim in TD-36, in the TD-37 source certificate and in the contract DDL (`CHECK (predicate)`) |

**Scope note:** the 27 names exclude the two ProductRequestLines payload CHECKs (F-42-03 → Phase 6b2) and code-value CHECKs owned by other findings; catalog equality therefore asserts per-name membership of exactly these 27, not prefix set-equality. **All constraint/index object names in the contract DDL are test-artifact names** per TD-26 §2 — the approved documents specify only column tuples and `NO ACTION` behavior for these keys/FKs (no literal `AK_`/`FK_`/index names exist in `docs/`, grep-verified).

### 6.3 Findings covered by this evidence

| Finding | State after PR #295 |
|---|---|
| F-48-01 (Branch inventory FKs) | SQL Server 2025 contract evidence recorded |
| F-48-02 (composite keys/FKs) | Contract evidence recorded for the two Orders/DeliveryAreas keys and four expressible composite FKs; `OrderCancellationDecisionLines` and `DeliveryAssignments` tuples remain Application runtime gates |
| F-48-04 (10 row-local CHECKs) | SQL Server 2025 contract evidence recorded |
| F-48-05 (ConditionPayload JSON/size) | SQL Server 2025 contract evidence recorded |
| F-49-01 (loyalty account FK + SourceType map) | SQL Server 2025 contract evidence recorded |
| F-49-02 (allocation `LoyaltyAccountId` + composite FKs) | Contract evidence recorded; `EarnTransactionId`-must-be-Earn cross-row rule remains an Application runtime gate |
| F-49-03 (complaint composites + filtered index) | SQL Server 2025 contract evidence recorded |
| F-49-04 (six actor FKs) | SQL Server 2025 contract evidence recorded |
| F-49-05 (ten CRM/Loyalty row-local CHECKs + payload contracts) | SQL Server 2025 contract evidence recorded |

Ledger recount after this run: **22** findings with recorded SQL Server 2025 contract evidence, **27** design-only with evidence pending, 0 without disposition, 1 release guardrail (TD-52 §2.E counts line, 2026-12-12).

### 6.4 Explicitly not covered (remain open gates)

- **Non-DDL findings** stay pending as runtime/application gates: F-48-03 (atomic task-creation transaction contract), plus F-51-04, F-46-04 and F-47-04 from Phase 6a.
- F-48-02's two non-expressible tuples and F-49-02's `EarnTransactionId` type rule remain Application transaction gates.
- Phase 6b2 (F-42-03 ProductRequestLines payload CHECKs and F-43…F-46-03), Phase 6c (F-41/F-50) and Phase 6d (final full-suite evidence run + TD-52 recount) are appended to this file as they complete.
- No migration, EF Core mapping or production-schema deployment exists (roadmap rule 6 / TD-52 §4 gate remains).


## 7. Phase 6b2 — Pricing/Promotions + POS/Sales/Returns contract evidence (2026-12-12, PR #305)

**Commit under test:** `948c54fb0741b0af411bd2623b176662156e3db3` (branch `test/complete-f45-f46-pricing-pos-evidence`). **Pull request:** #305.

### 7.1 Commands executed and results

| Test scope | Result |
|---|---|
| `.NET 10` build | **Build succeeded** |
| Central.Domain.UnitTests | **68/68 passed** |
| Central.SqlServer.IntegrationTests | **2/2 passed** |
| Branch.Domain.UnitTests | **178/178 passed** |
| Architecture.Tests | **40/40 passed** |
| PhysicalSchema.SqlServer2025.IntegrationTests | **88/88 passed** |
| NuGet direct/transitive license audit | **Passed** |
| **Total executed test facts across all five test projects** | **376/376 passed, 0 failed** |

### 7.2 F-45 Pricing/Promotions evidence

Test files added in PR #305:

| File | Evidence |
|---|---|
| `PricingPromotionConstraintContractTests.cs` | All 22 TD-32F §14 row-local CHECK predicates plus 15 TD-32F §12 code allowlists execute against Central and Branch contract copies; positive/negative rows and exact enabled/trusted catalog-name equality. |
| `PricingPromotionFkAndUniquenessTests.cs` | Central FK matrix (34 local FKs, including actor/customer/Branch references) and Branch projection FK matrix (16 local FKs) are instantiated; all enabled/trusted and NO ACTION. Central actor existence, optional CustomerId and Branch correlation policy are checked; Branch CustomerId/BranchId/actor GUIDs have no local identity FK. Redemption transaction unique keys and four filtered quota-scope indexes are tested for duplicate rejection. |
| `BranchPricingSnapshotLifecycleTests.cs` | Bootstrap zero-active state, filtered at-most-one active index, serialized activation per Branch, successful replacement, injected-failure rollback and concurrent replacement leaving exactly one active snapshot. The lock-row stored procedure is a test-only realization of the approved serialized transaction protocol, not an application publisher. |
| Architecture.Tests `Pricing_and_POS_row_local_check_sources_must_match_TD36_and_TD37_registries` | Verifies all 22 Pricing and 12 POS source predicates against TD-36 and TD-37; corrected the POS attribute typed-value-group predicate in both registries to preserve the exact approved predicate. |

**F-45 status after PR #305:**
- F-45-01: Central/Branch local FK and NO ACTION contract evidence recorded.
- F-45-02: bootstrap, filtered uniqueness, serialized activation, rollback and concurrent activation contract evidence recorded.
- F-45-03: partial evidence — Central CustomerId FKs, TransactionType code checks, redemption unique keys and quota filtered indexes verified. Typed POSInvoice/OnlineOrder header/line/customer/Branch validation and coupon-to-promotion matching remain atomic Application gates.
- F-45-04: all 22 row-local checks plus 15 code allowlists verified on Central and Branch; catalog and TD-36/TD-37 predicate parity passed.
- F-45-05: Central actor FK existence and NO ACTION verified. Employee-only AccountType and permission authorization remain Application gates; an FK proves existence only.

### 7.3 F-46 POS/Sales/Returns evidence

| File | Evidence |
|---|---|
| `PosSalesReturnCheckContractTests.cs` | All 12 TD-32G §20 SalesInvoiceLines, typed attribute snapshot, discount allocation, return inspection and disposition CHECKs execute on Branch and Central synchronized-history contract copies; positive/negative boundaries and enabled/trusted catalog equality. |
| `PosCentralProjectionFkMatrixTests.cs` | Full TD-32G §19 Central POS history projection matrix: **30** local SourceBranchId-scoped relationships, including invoice-scoped discount allocation keys, batch/product/unit lineage, return lineage, inventory movement/quarantine/disposal and payment transaction projection. Catalog equality, valid same-Branch seed rows, wrong-Branch rejection and NO ACTION delete protection are verified. |
| Existing `SalesReturnTests.cs` | Branch Domain tests execute the immutable original basket-discount allocation behavior for partial returns, multiple discounts, zero-share rows and largest-remainder ties. All 178 Branch.Domain tests passed in this CI run. |

**F-46 status after PR #305:**
- F-46-02: full 30-relationship Central projection FK contract evidence recorded. Duplicate source replay/idempotency and immutable projection transaction behavior remain runtime gates.
- F-46-03: all 12 named row-local CHECKs verified on Branch and Central; exact TD-36/TD-37 predicate parity passed.
- F-46-04: immutable basket-discount return calculations passed at Domain level; SQL persistence/transaction proof and concurrent return/refund caps remain open.
- F-46-01, F-46-05 and F-46-06 retain their earlier SQL Server 2025 evidence in PRs #276/#277/#273; F-46-06 Central payment-transaction projection tuple is now additionally covered by PR #305.

### 7.4 Evidence limits and remaining gates

All new SQL tests use isolated test-created contract DDL on SQL Server 2025 (17.x). They do **not** inspect or deploy the production Central/Branch schema and do not authorize EF Core, DbContexts or migrations.

Still open:
- F-45 typed transaction source/customer/Branch checks and coupon-redemption semantic matching at the Application transaction boundary.
- F-45 Employee-only actor authorization, quota aggregate caps, offline consumption/idempotency/reconciliation, and complete publication payload/hash/replay behavior.
- F-46 duplicate source replay/idempotency and immutable Central projection transaction behavior.
- F-46-04 persistence/transaction proof and concurrent return/refund cap enforcement.
- Whole-package physical schema verification, Phase 6d sign-off and separate Central/Branch physical approval.


## 8. Phase 6c2 — Product Catalog actor and row-local CHECK evidence (2026-12-13, PR #313)

**Merged commit:** `a90a5dba43f2f158a5f6616b202c3c7a8330bf6c` (branch `test/f42-product-catalog-integrity-sqlserver-2025-12-13`).

### 8.1 CI commands and results

| Test project/check | Result |
|---|---|
| PhysicalSchema.SqlServer2025.IntegrationTests on SQL Server 2025 (17.x) | **97/97 passed, 0 failed** |
| Central.SqlServer.IntegrationTests | **2/2 passed** |
| Central.Domain.UnitTests | **68/68 passed** |
| Branch.Domain.UnitTests | **178/178 passed** |
| Architecture.Tests | **40/40 passed** |
| NuGet direct/transitive license audit | **Passed** |
| **Total executed test facts** | **385/385 passed, 0 failed** |

### 8.2 F-42-01 — Central actor FK and Branch correlation contract

`ProductCatalogActorFkContractTests.cs` verifies all nine Central actor FKs to `auth.Users(UserId)`: valid actors are accepted; an unknown actor is rejected with SQL error 547; deletion of a referenced user is blocked; all nine FKs are enabled/trusted and use `ON DELETE NO ACTION`. The Branch projection accepts Central actor GUIDs as correlation values and confirms no local Identity FK is created.

### 8.3 F-42-02 — 17 row-local/localized-pair CHECK contracts

`ProductCatalogRowLocalCheckContractTests.cs` executes all 17 named predicates on both Central and Branch isolated contract databases. Valid rows are accepted; invalid display order, self-parent, localized-pair, effective-period, precision, typed-value, media-size and proposal-pair rows are rejected with SQL error 547. The catalog reports exactly the 17 expected CHECK constraints per database, all enabled and trusted.

### 8.4 Evidence limits

These are isolated contract-DDL tests derived from TD-32B §14/§16. They do not prove production schema deployment, EF Core/migration parity, Product Catalog publication atomicity, category-cycle prevention, effective-period overlap concurrency, exactly-one-base-unit activation or strict Application payload validation. No production schema, migration or business rule was changed.


## 9. Phase 6 final verification — consolidated CI run (2026-12-13, PR #315)

**Merged PR:** https://github.com/hayajnehali/SupermarketSystem/pull/315  
**Tested commit:** `221878c5858e7e407148703a27db45be5faf5dbc`  
**Merge commit:** `0127b08f714e8b1d460a2e32f432f8dfaddd37d6`  
**SQL Server:** SQL Server 2025 (17.x), isolated test databases created and removed by CI.

### 9.1 Final CI results

| Check | Result |
|---|---:|
| PhysicalSchema.SqlServer2025.IntegrationTests | **97/97 passed** |
| Central.SqlServer.IntegrationTests | **2/2 passed** |
| Central.Domain.UnitTests | **68/68 passed** |
| Branch.Domain.UnitTests | **178/178 passed** |
| Architecture.Tests | **41/41 passed** |
| **Total test facts** | **386/386 passed, 0 failed** |
| .NET 10 Release build | **Passed** |
| NuGet direct/transitive license audit | **Passed** |

### 9.2 PR #315 — Procurement CHECK and registry reconciliation

- Added SQL Server 2025 positive/negative contract cases for six previously unindexed Procurement CHECKs: three Supplier suspension/actor-timestamp predicates and three SupplierReturnTerms version/return-window/effective-period predicates.
- Extended `ProcurementRowLocalCheckContractTests` from five to **eleven** named CHECK contracts; catalog verification confirms the expected names are enabled and trusted.
- Added Architecture coverage requiring every named CHECK reference in the thirteen physical source documents TD-32A..TD-32M to be represented in TD-36 and TD-37. The source scan found **387 unique named CHECK references** across these documents; all now have registry/manifest membership.
- Reconciled the Branch snapshot permission result CHECK source cross-reference in TD-32A/TD-32D with TD-34 §21 (`Granted=1`, `Denied=2`).

### 9.3 Phase 6 completion boundary

Phase 6 is complete for the **current documented SQL Server 2025 contract-test suite and its architecture/source-registry gates**. This is not a claim that the production 226-table schema has been deployed or introspected: all SQL contract tests use isolated test DDL, and EF Core mappings/migrations do not yet exist. Production DDL parity must be verified after the EF Core model and migrations are generated and reviewed (Phases 9–10). TD-52 runtime/application gates and final Central/Branch owner approval remain separate blockers; this evidence does not close them.
