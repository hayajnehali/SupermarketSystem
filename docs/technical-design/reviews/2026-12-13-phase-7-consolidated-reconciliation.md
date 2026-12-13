# Phase 7 — Consolidated Central/Branch Schema Reconciliation

**Date:** 2026-12-13  
**Baseline:** `master` at `9eddbb666ffd15bcd2bb50c4c9029cd871b00f18`  
**Disposition:** Reconciliation corrections recorded; final Central/Branch approval is still pending.

## 1. Inventory boundary

TD-13 contains 228 distinct named rows. Of these, **227 are active inventory entries** and one (`payments.RefundAttempts`) is a reserved proposal explicitly excluded from the initial inventory/physical scope. The active inventory is:

- **226 physical tables** with detailed definitions across TD-15–TD-23, TD-12 and TD-32A..TD-32M.
- `operations.PayrollTrackingRecords`: one deferred non-physical placeholder; no columns or table are to be invented.

`payments.RefundAttempts` is separately documented as an excluded proposal in TD-13/TD-21/TD-32H and has no initial physical table, EF entity or migration. Thus the consistent counts are 228 named TD-13 rows = 227 active inventory entries + one excluded proposal; 227 active entries = 226 physical tables + one deferred placeholder.

The eleven audit-batch crosswalks were re-counted against all TD-13 named rows by exact table name. They cover **228/228** rows with no missing names, extra names or duplicates, including the excluded RefundAttempts proposal:

| Audit batch | Scope | Crosswalk rows |
|---|---|---:|
| TD-41 | Identity / Organization / Branch Access | 20 |
| TD-42 | Product Catalog | 15 |
| TD-43 | Procurement | 28 |
| TD-44 | Inventory / Stock | 36 |
| TD-45 | Pricing / Promotions | 12 |
| TD-46 | POS / Sales / Returns | 24 |
| TD-47 | Payments / Refunds | 16 |
| TD-48 | Online / Fulfillment | 36 |
| TD-49 | CRM / Loyalty | 11 |
| TD-50 | Operations / Maintenance / Audit / Reporting | 25 |
| TD-51 | Durable Messaging / Offline Sync | 5 |
| **Total** | **All 228 named TD-13 rows, including the excluded proposal** | **228** |

This is exact inventory-to-audit source coverage. It must not be misrepresented as the final column/key/index/constraint sign-off for every physical table. The generated table-by-table source matrix is `docs/technical-design/reviews/2026-12-13-phase-7-td13-table-source-crosswalk-matrix.md`.


## 2. Reconciliation corrections

### 2.1 SQL Server delete action

TD-14 described `online.StorePolicies.ApprovedByUserId` with `ON DELETE RESTRICT`, while TD-32I's physical FK matrix specifies `ON DELETE NO ACTION`. SQL Server uses NO ACTION; TD-14 and the historical TD-24 owner-decision record now match TD-32I and the physical standards. EF Core must explicitly use `DeleteBehavior.NoAction`.

### 2.2 Branch maintenance work-log projection

TD-23 and TD-24 establish Central technician-work authority and Branch operational-ready confirmation under the same work-log GUID, but TD-32J deferred the exact Branch-side column subset. TD-32J now defines:

- Branch PK/correlation `MaintenanceWorkLogId`.
- Branch-local `MaintenanceRequestId` FK to Branch `maintenance.MaintenanceRequests`, NO ACTION.
- Confirmation fields `BranchOperationalConfirmation`, `ConfirmedByEmployeeId`, `ConfirmedAtUtc`, `ConfirmationOperationId`, `ConfirmationNotes`, plus Branch RowVersion.
- Central Employee GUID validation through the authenticated Branch session/access snapshot; no Branch Employee table or cross-database FK.
- Idempotent confirmation synchronization; Central technician description, assignment, report reference and cost remain unchanged.
- TD-14 now records both local parent relationships and explicitly distinguishes the Central assignment/work-log FKs from the Branch confirmation projection; TD-23 §6.4 now documents the exact Central/Branch column boundary; no cross-database FK is introduced.
- Central retains final review/closure authority.

### 2.3 TD-32K test sequencing

TD-32K listed EF Core materialization tests under tests required before schema approval, conflicting with the roadmap's prohibition on EF Core before Phase 7 approval and Phase 8 Domain coverage. The EF Core materialization test is now explicitly deferred to Phase 9, after schema approval and mapping authorization. Phase 7 uses Domain tests plus direct SQL Server contract tests for bilingual columns and pair CHECKs; no EF Core implementation is pulled forward.

### 2.4 TD-32L section numbering and cross-reference

TD-32L appended its Central FK delete-behavior, supplier-return provenance and row-local quantity CHECK sections after §§17–18 but reused section numbers 13–15. They are now §§19–21. TD-32M and TD-44's references to the Central FK matrix now correctly point to TD-32L §19.

### 2.5 Targeted SQL Server evidence wording in physical specifications

TD-32B, TD-32G and TD-32I now state the already-recorded isolated SQL Server 2025 contract evidence for F-42-02 (PR #313), F-46-03 (PR #305), and F-48-04/F-48-05/F-49-05 (PR #295), rather than incorrectly saying those contracts are still untested. TD-32J now records F-50-04 actor-FK evidence from PR #311 and the Branch/Central MaintenanceWorkLogs relational metadata tests added in PR #318; durable outbox atomicity, replay/conflict and Branch-to-Central synchronization remain runtime gates. All of this remains isolated contract DDL, not production migration proof.

### 2.7 Physical-specification section and cross-reference reconciliation

A cross-document pass found duplicate section numbers in TD-32B, TD-32D and TD-32E, making references such as `TD-32D §6` and `TD-32E §12` ambiguous. The appended material is now labelled as appendices without moving source text or changing schema rules: TD-32B Appendix A/B (catalogue code contracts), TD-32D Appendix A (Branch access local FK delete behavior), and TD-32E Appendices A–C (Branch inventory FK matrix, supplier-return provenance/stock reservation alignment, and row-local quantity CHECKs). All affected references in TD-16, TD-24, TD-36, TD-41, TD-44, TD-48, TD-52 and TD-32M were reconciled. The F-41-01/02 evidence wording was also aligned with PR #307; F-48-03 and F-51-04 are explicitly treated as Application/operations runtime evidence gates rather than missing row-local SQL constraints. The same pass aligned TD-32J §§3/13 with the exact Branch `MaintenanceWorkLogs` projection already defined in §14.1/§14.2; older summary sentences no longer describe that subset as awaiting definition. No physical schema shape or business rule changed.

### 2.8 Source-document section-ID integrity

A wider pass found duplicate numbered headings in the historical source/audit documents TD-13, TD-14, TD-22, TD-24 and the TD-32 implementation register. The later addenda now have unique identifiers: TD-13 §6A; TD-14 §§12A/13A/14A; TD-22 §14A; TD-32 register §11A; and TD-24's later audit batch now uses §§14.48–14.78 (with the intervening procurement FK correction identified as §14.17A). Existing earlier section IDs cited by other documents were preserved, including TD-24 §14.32 and §14.39A. This removes ambiguous source citations without changing the underlying approved design decisions. The full technical-design Markdown set (68 files) was scanned for duplicate numbered section headings after the corrections; none remain. The 228-row source matrix was also checked for duplicate table identifiers (228/228 unique), and the Inventory/Stock subset maps 36/36 names into TD-32E/TD-32L/TD-32M. A separate cross-check confirms that all 228 matrix table identifiers occur in TD-14's relationship matrix; this establishes traceability coverage only, not full row-level acceptance of each relationship.

### 2.6 Central InventoryBatches supplier provenance alternate key

TD-32L §20 used a five-column `InventoryBatches` alternate key for the `SupplierReturnLines` composite FK, but §3.1's authoritative alternate-key and index lists omitted it. The key is now declared in §3.1 with named unfiltered unique index `UX_InventoryBatches_SourceReceiptProvenance`; TD-44 and the 228-row source matrix now point to §§19–20.

The related historical open findings TD-24 §§14.30–14.31 are now explicitly marked closed by the later approved TD-32C §20.2 mapping. TD-17 §8.1, TD-32C §§16/20.2, TD-32E, TD-32L §§3.1/20 and TD-14 now agree on both Branch and Central tuples. New SQL Server 2025 tests cover the exact composite FK, key-column order, unique-index target, NO ACTION behavior and invalid batch/receipt/product/unit combinations in both databases. Supplemental tests also cover eight supplier-return row-local CHECK contracts across Branch/Central and settlement evidence in Central. PR #318 CI passed: Physical Schema SQL Server 2025 102/102; Architecture 41/41; Central SQL 2/2; Central Domain 68/68; Branch Domain 178/178; NuGet license audit and .NET 10 build succeeded (391/391 tests across these suites). Detailed evidence is in `docs/evidence/phase-7-supplier-return-maintenance-contract-evidence-2026-12-13.md`. TD-24's duplicate historical section numbers were also disambiguated (`14.30A`, `14.31A`, `14.37A`, `14.38A`, `14.39A`), and all known TD-32C references were updated. The supplier-return quantity/cost/settlement physical rules are closed in TD-32C §20.4; the aggregate returnable-quantity concurrency gate remains an Application runtime obligation.

## 3. Security and runtime disposition

These items remain explicitly open and are not represented as completed by this documentation pass:

| Item | Correct disposition |
|---|---|
| TD-32D Offline credential verifier | TD-32D §7 already approves the Branch snapshot/session relational mapping for physical mapping; no verifier/hash/key column or table is approved. The cryptographic verifier remains a pre-implementation security gate: threat model, derivation, salt/key separation, protected storage, rotation, backup/restore, compromise response and stale-revocation window. Do not copy Central password hashes or reusable tokens to Branch. If the security review later requires relational reference/version fields, reopen the physical package rather than adding them by inference. |
| F-41-02 | Partial SQL evidence for filtered at-most-one active snapshot; post-activation exactly-one, atomic publication/rollback and concurrency remain Application/transaction tests. |
| F-43-03 | Eleven core Procurement CHECK contracts plus eight supplemental supplier-return CHECK contracts tested; wider Procurement CHECK/code/FK/index and transaction/concurrency evidence remains incomplete. |
| F-46-04 | Domain return valuation covered; persistence, transaction and concurrency proof remains. |
| F-47-04 | Tender/refund allocation caps and atomic concurrency remain Application/transaction proof. |
| F-48-03 | Atomic creation of the required Picking plus Delivery/Pickup tasks remains an Application transaction gate. |
| F-51-04 | Retention, purge ordering, legal/security holds and recovery behavior remain runtime/operations proof. |

The successful 102/102 SQL Server 2025 physical contract suite, 41/41 Architecture tests, 248/248 .NET tests and NuGet license audit prove only the isolated contracts actually included in CI. They do not prove production DDL deployment, EF Core/Migration parity, or all application/runtime invariants.

## 4. Approval gate

This report records source-level corrections and the explicit disposition of non-DDL gates. It does **not** sign on behalf of the project owner and does not grant final approval.

Separate final approval records for Central and Branch still require acceptance of the complete 226-table row-by-row review: database placement/authority, columns and nullability, PK/alternate keys, ordered local composite FKs, unique/filtered indexes, exact CHECK predicates, SQL types/precision/scale/defaults, rowversion, NO ACTION delete behavior, projection source identity/version, and transaction/concurrency boundaries.

Until both package approvals are explicitly recorded:

- No EF Core Configurations or DbContexts.
- No DDL or Migrations.
- No Phase 8 Domain Entity coverage sign-off against an unapproved physical schema.

**Conclusion:** The known cross-document inconsistencies above are corrected in this pass. Phase 7 remains open for complete table-by-table acceptance and separate Central/Branch owner approval; no unsupported completion claim is made.
