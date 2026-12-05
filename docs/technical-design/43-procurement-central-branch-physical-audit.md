# TD-43 — Suppliers and Procurement Central/Branch Physical Audit (Batch 3)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #241 merge (`898f1e956441a3f2ed66aa2fea52bc5b060cc766`)  
**Scope:** TD-13 §3.3 Procurement inventory; TD-14 §4 relationships; TD-17 logical specifications; TD-32C physical supplements.  
**Status:** Inventory/source crosswalk and targeted integrity review completed; findings remain open. Not final schema approval.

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

TD-17 §8.1 describes `SupplierReturns.PurchaseReceiptId` as the original receiving GUID. TD-17 §6.1 and TD-32C §18.5 establish that PurchaseReceipts are Branch execution records with Central synchronized copies. However, TD-32C §20.1 says the Branch PurchaseReceiptId remains a “Central GUID correlation” unless an approved local projection exists, while the Central copy has a local FK to Central PurchaseReceipts. TD-32C §20.5 separately requires Branch to validate the return header receipt against every line's receipt lineage.

The current wording does not explain why a Branch-originated return header references a Branch-originated receipt as a Central GUID correlation, or whether the lack of a Branch-local FK is an intentional transaction-only integrity decision.

**Required decision/reconciliation:** identify PurchaseReceiptId as the original Branch-origin receipt GUID preserved unchanged in Central. Explicitly choose one of:
- Add a Branch-local NO ACTION FK from Branch SupplierReturns.PurchaseReceiptId to Branch PurchaseReceipts.PurchaseReceiptId, while retaining the Central-local FK to the synchronized Central copy; or
- Keep the Branch FK intentionally absent, but document the reason and the exact atomic validation/locking contract that proves the header receipt matches every return line's receipt/batch lineage.

Reconcile TD-14 §4, TD-32C §§16.2–16.3 and 20.1/20.5. Do not label a Branch-origin GUID as Central-generated.

### F-43-02 — JSON/structured payloads need explicit schema-version contracts

**Severity:** Medium — payload evolution and validation ambiguity.

The Procurement sources include several payload-like columns with incomplete schema-version wording:

- `SupplierProductTerms.TermsPayload`: TD-32C §15.7 adds JSON validity and says Application validates against an approved schema, but does not identify the schema version carried/selected by each stored terms version.
- `SupplierReturnTerms.AcceptedReasons`: TD-32C §17.2 defines a structured JSON list and ISJSON CHECK, but does not define its versioned shape or strict application-schema validation.
- `PurchaseOrderRevisions.SnapshotPayload`: TD-32C §10.3 requires ISJSON and calls the snapshot versioned, but does not distinguish the PurchaseOrder revision number from the payload schema version.
- `PurchaseRequestLines.ProposedAdditionalInfo`: TD-17 §4.1 describes structured proposal data without defining its encoding, schema/version, size limit or strict validation/rejection behavior.

TD-26 §5 requires JSON payload columns to use SQL ISJSON where supported and to be validated against a versioned application schema.

**Required decision/reconciliation:** document the encoding, schema version, supported version policy, maximum size and validation behavior for each field. For JSON, define the exact ISJSON CHECK name/predicate and the application schema/version used to validate it. If ProposedAdditionalInfo is not JSON, specify its serialization and validation contract explicitly. Do not assume the PurchaseOrder business RevisionNumber is also a payload-schema version.

### F-43-03 — Several row-local Procurement CHECKs lack stable names

**Severity:** Medium — physical source-manifest and migration traceability gap.

TD-26 §2 defines stable CHECK naming, and §7 requires row-local CHECKs where possible. The following source predicates are described without deterministic names in TD-32C:

- SupplierPayments.PaymentAmount > 0 (TD-32C §6.1).
- SupplierPaymentAllocations.AllocatedAmount > 0 (TD-32C §6.2).
- PurchaseOrders.CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1 (TD-32C §10.3).
- PurchaseOrderRevisions.RevisionNumber >= 1 and ISJSON(SnapshotPayload) = 1 (TD-32C §10.3).

Other Procurement constraints, including the payment code allowlists, supplier terms JSON/effective-period checks, receipt state predicates and invoice matching constraints, already have explicit names in TD-32C.

**Required decision/reconciliation:** assign deterministic names following TD-26 §2, record the exact predicates and owning database, and add the resulting rows to TD-36/TD-37. The Draft-only nullable current revision rule must remain distinct from the positive revision-number rule.

## 5. Additional evidence gates

- SQL Server 2025 positive/negative tests for every Procurement CHECK, unique/filtered index, composite FK and NO ACTION delete behavior.
- Concurrency tests for supplier-term version allocation/overlap, PO revision creation/current-pointer updates, supplier payment allocations, invoice match quantity caps, receipt excess approval and supplier-return reservations/handover.
- Verify Branch-to-Central synchronization preserves source GUIDs and cannot replay duplicate receipt batches, invoice lines, return events or stock movements.
- Verify the Central filtered unique receipt-line-to-inventory-batch projection and the Branch source receipt-line composite FK through SQL Server metadata and integration tests.
- Whole-package Central/Branch audit, explicit owner sign-off and security/retention evidence remain open.

## 6. Batch disposition

- TD-13 Procurement source crosswalk: **28/28 located**.
- Central/Branch authority and synchronization boundaries: **documented at source level; runtime proof pending**.
- F-43-01 through F-43-03: **open; no schema shape changed by this audit**.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Inventory, stocktaking, transfers and disposal using TD-13 §3.4, TD-14 §5, TD-18 and TD-32L. Findings must be recorded before any physical mapping is changed.
