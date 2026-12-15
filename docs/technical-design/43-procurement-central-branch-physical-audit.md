# TD-43 — Suppliers and Procurement Central/Branch Physical Audit (Batch 3)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #241 merge (`898f1e956441a3f2ed66aa2fea52bc5b060cc766`)  
**Scope:** TD-13 §3.3 Procurement inventory; TD-14 §4 relationships; TD-17 logical specifications; TD-32C physical supplements.  
**Status:** Inventory/source crosswalk and targeted integrity review completed; all three findings (F-43-01..03) carry recorded design dispositions. F-43-01 and F-43-02 have SQL Server 2025 contract evidence. F-43-03 has source-level coverage for all 77/77 unique TD-32C CHECK identifiers across the Procurement row-local, numeric-code, receipt, remaining-row, payload and supplier-return test suites; the nullable-code and 255 negative-boundary cases were strengthened in the 2026-12-15 Phase 7 PR and passed PR #330 CI (107/107 Physical Schema tests and 42/42 Architecture tests). Aggregate transaction/concurrency and Application validation remain separate runtime obligations. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the Procurement table inventory against the detailed logical and physical sources, checks Branch-origin/Central-authority boundaries, same-parent composite relationships, delete behavior, row-local checks, JSON payload rules and transaction/concurrency invariants.

A documented physical contract is not proof of a deployed SQL constraint. No SQL Server catalog or isolated SQL Server 2025 integration environment was available for this review. No EF Core, DDL or migration is authorized by this audit.

## 2. TD-13 inventory-to-source crosswalk

All 28 Procurement table entries, including the later inventory additions for SupplierPaymentAllocations and PurchaseOrderRevisions, have a detailed source location in TD-17 and/or TD-32C.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `procurement.Suppliers` | TD-17 §3.1 | TD-32C §17.1 |
| 2 | `procurement.SupplierContacts` | TD-17 §3.2 | TD-32C §15.6 |
| 3 | `procurement.SupplierProductTerms` | TD-17 §3.3 | TD-32C §15.7 |
| 4 | `procurement.SupplierReturnTerms` | TD-17 §3.4 | TD-32C §17.2 |
| 5 | `procurement.SupplierProductPrices` | TD-17 §3.3 | TD-32C §15.2 |
| 6 | `procurement.SupplierProductIdentifiers` | TD-17 §3.3 | TD-32C §15.1 |
| 7 | `procurement.PurchaseRequests` | TD-17 §4.1 | TD-32C §18.1 |
| 8 | `procurement.PurchaseRequestLines` | TD-17 §4.1 | TD-32C §15.3 |
| 9 | `procurement.PurchaseRequestDecisions` | TD-17 §4.2 | TD-32C §18.2 |
| 10 | `procurement.PurchaseRequestDecisionLines` | TD-17 §4.2 | TD-32C §18.3 |
| 11 | `procurement.PurchaseOrders` | TD-17 §5.1 | TD-32C §18.4 |
| 12 | `procurement.PurchaseOrderLines` | TD-17 §5.2 | TD-32C §15.8 |
| 13 | `procurement.PurchaseReceipts` | TD-17 §6.1 | TD-32C §18.5 |
| 14 | `procurement.PurchaseReceiptLines` | TD-17 §6.2 | TD-32C §18.6 |
| 15 | `procurement.PurchaseReceiptDecisions` | TD-17 §6.3 | TD-32C §18.7 |
| 16 | `procurement.PurchaseReceiptDecisionLines` | TD-17 §6.3 | TD-32C §18.8 |
| 17 | `procurement.SupplierInvoices` | TD-17 §7.1 | TD-32C §19.1 |
| 18 | `procurement.SupplierInvoiceLines` | TD-17 §7.1 | TD-32C §15.4 |
| 19 | `procurement.SupplierInvoiceMatchLines` | TD-17 §7.2 | TD-32C §19.2 |
| 20 | `procurement.SupplierInvoiceDiscrepancies` | TD-17 §7.3 | TD-32C §19.3 |
| 21 | `procurement.SupplierInvoiceDueDates` | TD-17 §7.4 | TD-32C §15.9 |
| 22 | `procurement.SupplierPayments` | TD-17 §7.4 | TD-32C §6.1 |
| 23 | `procurement.SupplierPaymentAllocations` | TD-13 §3.3 inventory addition; TD-17 §7.4 payment model | TD-32C §6.2 |
| 24 | `procurement.PurchaseOrderRevisions` | TD-13 §3.3 inventory addition | TD-32C §10.3 |
| 25 | `procurement.SupplierReturns` | TD-17 §8.1 | TD-32C §20.1 |
| 26 | `procurement.SupplierReturnLines` | TD-17 §8.1 | TD-32C §20.2 |
| 27 | `procurement.SupplierReturnEvents` | TD-17 §8.2 | TD-32C §20.3 |
| 28 | `procurement.SupplierReturnSettlements` | TD-17 §8.3 | TD-32C §20.4 |

**Crosswalk result:** 28/28 Procurement inventory entries have identifiable logical and physical sources. This is source coverage only, not final column/key/index/constraint approval.

## 3. Reconciliations confirmed

1. **Supplier authority:** Supplier master, supplier terms, product identifiers and supplier price history are Central-owned. Branches do not maintain an independent supplier master.
2. **Purchase requests:** Branch originates the request and lines; Central owns decisions. Stable request/line GUIDs are preserved in Central copies. Decision lines use composite same-request FKs so a decision cannot approve a line from another request.
3. **Purchase orders:** Central creates and approves POs. PurchaseOrderRevisions are append-only approved snapshots; the current-revision pointer is nullable while Draft and is updated atomically with revision creation.
4. **Receiving:** Branch owns physical receipt facts and batch creation. Central holds synchronized copies and owns excess/exception decisions. Exceptional receiving is not physically accepted until the required Central approval is present.
5. **Invoice matching:** Branch registers invoice facts; Central performs strict invoice ↔ approved PO ↔ actual receipt matching. A receipt without a PO line is not eligible for three-way match. Aggregate quantity caps are serialized centrally.
6. **Supplier payments:** Central-only payment header with child SupplierPaymentAllocations. Same-supplier composite FKs prevent a payment from allocating against another supplier's invoice. Allocation totals and invoice outstanding caps are transactional.
7. **Supplier returns:** Branch owns request origin, stock reservation, preparation and handover; Central owns supplier approval and settlement. Return-line batch provenance uses composite keys and exact source receipt-line identity.
8. **Delete behavior:** TD-32C §16 requires NO ACTION for local Procurement FKs; Branch/Central copies enforce only their own local relationships. Cross-database GUID correlations are not SQL FKs.
9. **Actor policy:** TD-32C §16.4 intentionally keeps actor GUIDs as correlations unless a specific actor FK is separately approved (for example, PurchaseOrderRevisions actor FKs in §10.3). This audit does not infer additional auth.Users or org.Employees FKs from column names.

## 4. Findings requiring resolution

### F-43-01 — SupplierReturns.PurchaseReceiptId ownership and Branch FK boundary are ambiguous

**Severity:** Medium — source identity and referential-integrity ambiguity.

**Disposition — design resolved (2026-12-05):** `PurchaseReceiptId` is the original Branch-generated `PurchaseReceipts.PurchaseReceiptId`, preserved unchanged in Central. A Branch-local NO ACTION FK now links Branch `SupplierReturns.PurchaseReceiptId` to Branch `PurchaseReceipts`; the Central synchronized copy has its own Central-local NO ACTION FK to Central `PurchaseReceipts`. This uses the existing receipt header in each database, adds no column or table, and creates no cross-database FK. The return-line/batch receipt-line lineage and transaction locking contract in §20.5 remain additional consistency checks, not substitutes for the header FK.

The logical relationship is recorded in TD-14 §4, the source identity is clarified in TD-17 §8.1, and the physical FK/copy rules are explicit in TD-32C §§16.2–16.3 and 20.1. SQL Server 2025 contract evidence is recorded in `ProcurementSupplierReturnReceiptFkTests`: the Branch and Central copies are tested independently; valid parents are accepted, missing parents rejected (547), referenced receipt deletion blocked by NO ACTION, and FK metadata verified enabled/trusted. This is isolated contract DDL, not production deployment. **Supplemental Phase 7 evidence in PR #318:** `CentralSupplierReturnBatchProvenanceFkTests` also verifies the Branch and Central SupplierReturnLines batch/receipt/product/unit composite FKs, exact referenced alternate-key/index, local ProductUnit FKs, NO ACTION, and invalid tuple rejection.

### F-43-02 — JSON/structured payloads need explicit schema-version contracts

**Severity:** Medium — payload evolution and validation ambiguity.

The Procurement sources include three payload columns whose serialization/version/size contracts were incomplete:

- `SupplierProductTerms.TermsPayload`: TD-32C §15.7 had JSON validity but did not define a stored schema version or bounded size.
- `SupplierReturnTerms.AcceptedReasons`: TD-32C §17.2 defined a structured JSON list but not a versioned envelope, strict schema or size limit.
- `PurchaseOrderRevisions.SnapshotPayload`: TD-32C §10.3 required JSON and called the snapshot versioned, but did not distinguish the PurchaseOrder business revision number from payload schema version or bound its size.

**Scope correction:** `ProductRequestLines.ProposedAdditionalInfo` is a Product Catalog field in TD-16 §3.11, not a Procurement field. It remains tracked separately by F-42-03 and is excluded from this finding.

TD-26 §4.1 requires JSON payload columns to use SQL ISJSON checks where supported and to be validated against a versioned application schema.

**Disposition — design reconciled (2026-12-05). SQL Server 2025 contract evidence is recorded in `ProcurementPayloadContractTests`: all three payloads are tested as JSON OBJECTs, including optional NULLs, exact byte limits (32,768 / 16,384 / 1,048,576), malformed/array rejection, over-limit rejection, enabled/trusted CHECK metadata, and required SnapshotPayload nullability. Version-1 property validation, allowed reason-code uniqueness and unknown-property rejection remain Application Layer gates.

**Physical predicate reconciliation (2026-12-12):** the earlier bare `ISJSON(...) = 1` predicates accepted both JSON objects and arrays, while the approved payload envelopes require JSON objects. The three named JSON CHECKs now use SQL Server 2025 `ISJSON(payload, OBJECT) = 1` (preserving NULL-optional behavior for the two nullable columns). TD-36 and TD-37 carry the matching predicates. Version-1 property validation, allowed reason-code uniqueness and unknown-property rejection remain Application Layer responsibilities.

### F-43-03 — Several row-local Procurement CHECKs lack stable names

**Severity:** Medium — physical source-manifest and migration traceability gap.

TD-26 §2 defines stable CHECK naming, and §7 requires row-local CHECKs where possible. The previously unnamed predicates now have deterministic names in TD-32C:

- `CK_SupplierPayments_PaymentAmount_Positive`: `PaymentAmount > 0`.
- `CK_SupplierPaymentAllocations_AllocatedAmount_Positive`: `AllocatedAmount > 0`.
- `CK_PurchaseOrders_CurrentRevisionNumber_Valid`: `CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1`.
- `CK_PurchaseOrderRevisions_RevisionNumber_Positive`: `RevisionNumber >= 1`.
- `CK_PurchaseOrderRevisions_SnapshotPayload_Json`: `ISJSON(SnapshotPayload) = 1`.

The payload byte-limit constraints are separately named under F-43-02. The Draft-only nullable current-revision rule remains distinct from the positive revision-number rule.

**Disposition — design reconciled; CHECK evidence coverage complete at source level (2026-12-15):** the full TD-32C inventory contains 77 unique named CHECK identifiers, and all 77 are referenced by the union of `ProcurementRowLocalCheckContractTests` (11), `ProcurementPayloadContractTests` (6), `ProcurementNumericCodeCheckContractTests` (22), `ProcurementReceiptRowCheckContractTests` (19, PR #327), `ProcurementRemainingRowCheckContractTests` (21, PR #328) and `SupplierReturnRowLocalChecksContractTests` (8); overlapping identifiers are counted once. These suites include positive/negative cases and enabled/trusted metadata checks, with Branch/Central copies exercised independently where applicable. Architecture tests require every TD-32A..TD-32M source CHECK name to appear in TD-36 and TD-37; numeric code predicate parity is checked against TD-34 and the physical source. The 2026-12-15 Phase 7 PR additionally corrects two nullable SupplierReturnTerms code tests to accept NULL and rejects 255 for all numeric allowlists. Its SQL Server 2025 CI passed 107/107 Physical Schema tests; the added evidence is accepted. Aggregate quantity/amount caps, matching, synchronization and transaction/concurrency behavior remain Application/runtime gates, not row-local CHECK claims.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for every Procurement CHECK, unique/filtered index, composite FK and NO ACTION delete behavior.
- Concurrency tests for supplier-term version allocation/overlap, PO revision creation/current-pointer updates, supplier payment allocations, invoice match quantity caps, receipt excess approval and supplier-return reservations/handover.
- Verify Branch-to-Central synchronization preserves source GUIDs and cannot replay duplicate receipt batches, invoice lines, return events or stock movements.
- Verify the Central filtered unique receipt-line-to-inventory-batch projection and the Branch source receipt-line composite FK through SQL Server metadata and integration tests.
- Whole-package Central/Branch audit, explicit owner sign-off and security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Procurement source crosswalk: **28/28 located**.
- Central/Branch authority and synchronization boundaries: **documented at source level; runtime proof pending**.
- F-43-01: **SQL Server 2025 local FK contract evidence recorded** in `ProcurementSupplierReturnReceiptFkTests` (receipt header) and `CentralSupplierReturnBatchProvenanceFkTests` (Branch + Central return-line batch/receipt/product/unit tuples, exact key target, NO ACTION and invalid tuple rejection).
- F-43-02: **SQL Server 2025 payload contract evidence recorded** in `ProcurementPayloadContractTests`; Application schema-version/property validation remains open.
- F-43-03: **77/77 TD-32C named CHECK identifiers now have SQL Server 2025 test-source coverage** across the six Procurement test suites listed above. Positive/negative cases and enabled/trusted metadata are asserted; nullable supplier return-term code fields and 255 rejection are explicitly covered in the current Phase 7 PR, validated by PR #330 CI (107/107 Physical Schema tests). Application-level aggregate, transaction and concurrency obligations remain open separately.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Inventory, stocktaking, transfers and disposal using TD-13 §3.4, TD-14 §5, TD-18 and TD-32L. Findings must be recorded before any physical mapping is changed.
