# Phase 7 — Central/Branch Physical Schema Readiness Review

**Review date:** 2026-12-13  
**Repository baseline:** `master` at `9eddbb666ffd15bcd2bb50c4c9029cd871b00f18`  
**Scope:** Initial readiness review of TD-13, TD-14, TD-32, TD-32A..TD-32M, TD-52 and the Phase 7 approval gate.  
**Disposition:** **NOT APPROVED — preliminary review only.** This report does not grant owner approval and does not authorize EF Core, DbContexts, DDL or migrations.

## 1. Inventory reconciliation

The authoritative inventory and closure ledger currently record:

- 228 distinct TD-13 named rows are reconciled: 227 active inventory entries plus the separately excluded `payments.RefundAttempts` proposal.
- All 228 named rows have an audit/source crosswalk; the 227 active entries comprise 226 detailed physical table specifications plus one deferred placeholder.
- `operations.PayrollTrackingRecords` is the one explicitly deferred, non-physical placeholder; it has no approved columns or physical table mapping.
- `payments.RefundAttempts` is a proposal only and is explicitly excluded from first-release physical implementation.
- TD-13 is a logical inventory and TD-14 is a logical relationship map. Neither is executable DDL or proof of deployed schema.

These counts establish source coverage, not a row-by-row final approval of every physical table, column, FK, alternate key, unique/filtered index, CHECK, precision, rowversion, delete action, projection identity and transaction boundary.

**Supplemental literal-name verification (2026-12-13):** an initial exact-name scan across TD-32A..TD-32M returned 22 inventory names without a literal match in those files. Cross-checking the authoritative logical specifications TD-16..TD-23, durable-messaging physical authority TD-12, the bounded audit reports TD-41..TD-51 and the 228-row matrix confirms that all 22 have recorded source mappings. They are not missing tables or missing source specifications; this was a limitation of searching only the TD-32A..M text. This source-level correction does not replace the remaining column/key/index/CHECK/precision/projection review. A separate inventory-scope cross-check confirms all 36 TD-13 §3.4 Inventory/Stock table names appear in TD-32E/TD-32L/TD-32M, with no unmatched Inventory/Stock table name. The 228-row crosswalk itself contains 228 unique table identifiers (no duplicate row keys). A direct scan confirms all 228 identifiers also appear in TD-14's logical relationship matrix (228/228); this is relationship-source coverage, not proof that every FK/alternate key/predicate is fully approved.

## 2. Module specification readiness

| Specification | Recorded status | Phase 7 disposition |
|---|---|---|
| TD-32A Identity/Organization | Delegated design approval; package gate remains | Mapping review required; offline credential/security implementation boundary remains separate |
| TD-32B Product Catalog | Approved for physical mapping | Include in full cross-database parity review |
| TD-32C Procurement | Approved for physical mapping | Include in full Central/Branch and source-projection review |
| TD-32D Branch Access/Offline | Approved for mapping; credential-verifier security design blocked | **Blocking security decision/evidence:** verifier cryptography, key custody and threat model |
| TD-32E Branch Inventory | Approved for physical mapping | Include all Branch-local FK, ledger and concurrency boundaries |
| TD-32F Pricing/Promotions | Approved for physical mapping | Include Central authority and Branch projection parity |
| TD-32G POS/Sales/Returns | Approved for physical mapping | Include Branch execution and Central synchronized history parity |
| TD-32H Payments/Refunds | Approved for physical mapping | Preserve explicit first-release exclusion of RefundAttempts |
| TD-32I Online/CRM/Fulfillment | Implementation baseline; final reconciliation/sign-off pending | **Not yet final package-approved** |
| TD-32J Operations/Maintenance/Audit | Implementation baseline; final reconciliation/sign-off pending | **Not yet final package-approved** |
| TD-32K Bilingual Product Catalog | Owner-approved direction; final cross-schema reconciliation pending | **Not yet final package-approved** |
| TD-32L Central Inventory | Draft physical mapping; detailed review and final package approval pending | **Blocking documentation maturity/reconciliation gap** |
| TD-32M Branch Inventory Reconciliation | Owner-approved design decisions; physical mapping supplement | Verify exact parity with TD-32E/TD-32L and TD-14 |

A module-level delegated approval is not a substitute for final approval of the complete Central or Branch package.

## 3. Cross-cutting blockers and evidence boundaries

### 3.1 Whole-package table/relationship review

The final pass must reconcile every one of the 226 physical table specifications against TD-13 and TD-14, including:

- database placement and authority (Central, Branch, or independent local projection);
- PKs, alternate keys, composite FKs and exact ordered FK columns;
- cross-database GUID correlations versus real local FKs (no cross-database SQL FK);
- unique and filtered indexes, including filter predicates;
- CHECK names and predicates against TD-36/TD-37;
- SQL type, length, precision/scale, nullability and defaults;
- rowversion and immutable/source-version semantics;
- delete behavior (NO ACTION) and nullable relationship semantics;
- source Branch/SourceRecord identity, projection parent/child keys and replay uniqueness;
- aggregate, transaction, concurrency, idempotency and recovery invariants that cannot be expressed as row-local DDL.

The existing source crosswalk and SQL contract tests are inputs to this review, not a replacement for it.

### 3.2 Explicitly unresolved implementation/security gates

- TD-32D: offline credential verifier cryptography, key custody and threat model remain a mandatory pre-implementation security gate. A detailed proposal is now recorded in `reviews/2026-12-13-offline-credential-verifier-threat-model-proposal.md` and linked from TD-32D §5; it is not owner-approved and does not close the gate.
- TD-32A: Identity mapping acceptance and security-sensitive session/token behavior must remain explicit; do not infer a physical rule from a generic ASP.NET Identity default.
- TD-32I/TD-32J: storage/security, Worker retry/backoff, report formula/source-lineage acceptance, audit retention/legal policy and final Central/Branch mapping reconciliation remain outside the completed module baseline.
- TD-32L: Central inventory projection and governance mapping is still marked Draft; reconcile every Central projected source/child key and relationship with TD-32C/TD-32E/TD-32M and TD-14 before approval.
- TD-52 records partial evidence for F-41-02 and F-43-03. The owner explicitly classified F-46-04, F-47-04, F-48-03 and F-51-04 (2026-12-13) as Application/Worker or operations implementation/runtime-test gates rather than blockers solely because they require runtime evidence. They remain open and mandatory until their owning implementation phases produce and record the required evidence; they are not represented as SQL DDL evidence.

### 3.3 SQL evidence boundary

Phase 6 passed the documented SQL Server 2025 contract suite and its CI checks. Those tests use isolated contract DDL. They do not prove production schema deployment, EF Core parity, migration correctness, or whole-schema introspection. Production DDL parity is a later verification step after approved mappings and migrations exist.

## 4. Release exclusions and deferred inventory

- `operations.PayrollTrackingRecords`: retain as an explicitly deferred non-physical inventory placeholder; do not invent columns or create a table.
- `payments.RefundAttempts`: remain excluded from the first-release physical schema; do not add it without a new explicit decision.
- No cross-database FK, distributed SQL transaction, or second editable Branch authority may be introduced while reconciling projections.

## 5. Required closure sequence

1. Complete the 226-table row-by-row Central/Branch review against TD-13, TD-14 and TD-32A..TD-32M.
2. Resolve TD-32I/J/K final cross-schema reconciliation and mature TD-32L from Draft to reviewed physical mapping.
3. Close or explicitly disposition the TD-32D offline credential-verifier security gate and all TD-52 findings that the owner classifies as approval blockers.
4. Reconcile TD-36/TD-37, TD-34/TD-35 and TD-38..TD-40 with every relevant physical specification and document any justified exception.
5. Publish separate final approval records for Central and Branch, including the cross-database projection boundary and all deferred/release-excluded objects.
6. Update TD-52 and the roadmap only from reviewed evidence and explicit owner approval.

## 6. Approval record

| Package | Status | Approver/date |
|---|---|---|
| Central physical schema | **Pending — not approved** | Pending |
| Branch physical schema | **Pending — not approved** | Pending |
| Cross-database projection boundary | **Pending whole-package sign-off** | Pending |

**Conclusion:** Phase 7 has started with a documented readiness review, but the physical schema is not yet approved. EF Core, DbContexts, DDL and migrations remain blocked.


## 7. Evidence update — 2026-12-15 (supersedes only the dated evidence statements above)

- **F-43-03:** PR #330 reconciled all 77/77 unique TD-32C named CHECK identifiers against six SQL Server 2025 Procurement test suites. It added nullable SupplierReturnTerms NULL acceptance, 255 rejection and an Architecture guard enforcing exact source/test-set equality. CI passed Physical Schema 107/107, Architecture 42/42, Central SQL 2/2, Central Domain 68/68 and Branch Domain 178/178; NuGet and .NET 10 passed.
- **F-41-02:** PR #331 adds SQL Server 2025 transaction-contract tests for bootstrap-only zero-active state, exactly-one activation, rollback, concurrent SourceVersion publication, idempotency/hash conflicts, session rebinding/revocation and deadline preservation. CI passed Physical Schema 111/111, Architecture 42/42, Central SQL 2/2, Central Domain 68/68 and Branch Domain 178/178; NuGet and .NET 10 passed. The fixture is test-only; production Application-service integration remains required.
- **TD-32D Offline verifier:** the owner approved the threat-model proposal as the security design baseline on 2026-12-15. This resolves the design-decision ambiguity, not the implementation gate: deployment-specific cryptographic parameters/library, OS keystore/TPM, key custody/recovery and required security/runtime tests remain mandatory before implementation or Offline enablement.
- **Inventory scope:** the 228-row TD-13 crosswalk represents 226 in-scope physical tables, one deferred non-physical `operations.PayrollTrackingRecords` placeholder and one excluded `payments.RefundAttempts` proposal. The earlier 22-name literal scan gap was reconciled to existing source mappings; the 36 Inventory/Stock names also have source coverage. These checks establish source coverage only.
- **Still open:** row-by-row final review of all 226 physical tables against TD-13, TD-14 and their physical source specifications; final cross-schema reconciliation of TD-32I/TD-32J/TD-32K; maturity/review of TD-32L; exact parity of TD-32M with TD-32E/TD-32L/TD-14; production Application integration for F-41-02; deployment-specific Offline security/runtime evidence; and separate final Central and Branch owner approvals.

**Approval status remains NOT APPROVED.** These evidence updates do not authorize EF Core, DbContexts, DDL or migrations and do not replace the 226-table review or explicit owner sign-off.