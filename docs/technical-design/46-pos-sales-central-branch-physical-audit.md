# TD-46 — POS, Sales, Returns and Cash Drawers Central/Branch Physical Audit (Batch 6)

**Date:** 2026-12-05  
**Baseline:** `master` after PR #244 merge (`7e4c1468a7769a6d0982fe9c9b628a259a77b290`)  
**Scope:** TD-13 §3.6 POS/Sales/Cash Drawers; TD-14 §7 relationships; TD-20 logical specifications; TD-32G Branch physical decisions and FK/delete audit.  
**Status:** Source crosswalk completed and two inventory/relationship omissions reconciled; all six findings (F-46-01..06) carry recorded dispositions. SQL Server 2025 contract evidence is recorded for F-46-01/02/03/05/06; F-46-04 immutable-discount Domain acceptance tests passed in PR #305 CI. F-46-04 persistence/transaction and concurrent refund-cap gates remain open. Not final schema approval.

## 1. Audit method and limits

This batch reconciles the POS/Sales table inventory with TD-20 and TD-32G, checks Branch sale atomicity, invoice numbering, immutable price/attribute/discount snapshots, exact batch-cost issues, return/inspection/disposition lineage, cancellation, shifts/drawers, Central history projections and local FK/delete behavior.

A documented mapping is not proof of deployed SQL behavior. No SQL Server 2025 catalog or isolated integration environment was available. No EF Core, DDL or migration is authorized by this audit.

## 2. Inventory crosswalk and corrections

TD-13 §3.6 originally listed **23** sales tables. TD-20 §5.5.1 and TD-32G §17 define an additional physical table, `sales.SalesInvoiceDiscountLineAllocations`, as an owner-approved immutable invoice snapshot component. TD-13 did not list it. This audit branch adds the missing table to TD-13 §3.6.

TD-14 §7 also did not list the new allocation table's two parent relationships. This audit branch adds the SalesInvoiceDiscounts → allocations and SalesInvoiceLines → allocations relationships, including the invoice-scoped composite-FK rule.

The physical POS/Sales source set therefore contains **24** distinct tables. TD-13 now includes all 24. The current global count is 228 named rows, comprising 227 active inventory entries (226 physical tables plus the deferred PayrollTrackingRecords placeholder) and the separately excluded RefundAttempts proposal.

| # | Table | Logical source | Physical source |
|---:|---|---|---|
| 1 | `sales.CashierShifts` | TD-20 §3.1 | TD-32G §§4, 8, 13, 18 |
| 2 | `sales.CashDrawerTransactions` | TD-20 §3.2 | TD-32G §§4, 8, 18 |
| 3 | `sales.CashDrawerReconciliations` | TD-20 §3.3 | TD-32G §§4, 8, 18 |
| 4 | `sales.SuspendedSales` | TD-20 §4.1 | TD-32G §§8, 18 |
| 5 | `sales.SuspendedSaleLines` | TD-20 §4.1 | TD-32G §18 |
| 6 | `sales.InvoiceSequences` | TD-20 §5.1 | TD-32G §§2, 8 |
| 7 | `sales.SalesInvoices` | TD-20 §5.2 | TD-32G §§2, 3, 5, 8, 18 |
| 8 | `sales.SalesInvoiceLines` | TD-20 §5.3 | TD-32G §§5, 8, 18 |
| 9 | `sales.SalesInvoiceLineAttributeSnapshots` | TD-20 §5.4 | TD-32G §§5, 8, 14, 18 |
| 10 | `sales.SalesInvoiceDiscounts` | TD-20 §5.5 | TD-32G §§8, 15, 18 |
| 11 | `sales.SalesInvoiceDiscountLineAllocations` | TD-20 §5.5.1; added to TD-13 in this audit | TD-32G §17 |
| 12 | `sales.SalesInvoiceBatchIssues` | TD-20 §5.6 | TD-32G §§8, 18 |
| 13 | `sales.CompositeSaleComponentIssues` | TD-20 §5.6 | TD-32G §§8, 18 |
| 14 | `sales.SalePaymentAllocations` | TD-20 §5.7 | TD-32G §§8, 15, 18 |
| 15 | `sales.InvoicePrintRecords` | TD-20 §5.8 | TD-32G §§8, 15, 18 |
| 16 | `sales.InvoiceCancellationRequests` | TD-20 §6.1 | TD-32G §§7, 16, 18 |
| 17 | `sales.InvoiceCancellationDecisions` | TD-20 §6.2 | TD-32G §§7, 16, 18 |
| 18 | `sales.SalesReturns` | TD-20 §7.1 | TD-32G §§6, 15, 18 |
| 19 | `sales.SalesReturnLines` | TD-20 §7.1 | TD-32G §§6, 15, 18 |
| 20 | `sales.SalesReturnBatchAllocations` | TD-20 §7.2 | TD-32G §§6, 18 |
| 21 | `sales.SalesReturnInspections` | TD-20 §7.3 | TD-32G §§6.2, 15, 18 |
| 22 | `sales.SalesReturnDispositions` | TD-20 §7.4 | TD-32G §§6.2, 15, 18 |
| 23 | `sales.SalesReturnExceptionDecisions` | TD-20 §7.5 | TD-32G §§6, 15, 18 |
| 24 | `sales.ExchangeLinks` | TD-20 §7.6 | TD-32G §§6, 18 |

**Crosswalk result:** 24/24 physical POS/Sales tables have identifiable logical and physical sources. The TD-13 and TD-14 omissions were corrected in the merged audit work; the current 228-row named inventory and 227-entry active inventory counts are reconciled in TD-52 and the Phase 7 crosswalk matrix. This is source coverage only, not final field-level sign-off.

## 3. Reconciliations confirmed

1. **Shift and drawer:** Branch owns cashier shifts, cash drawer transactions and closing reconciliations. Only one active shift per Branch/Cashier is allowed. Drawer transactions are append-only and reconciled to the shift close.
2. **Invoice numbering:** InvoiceSequences is a Branch/year allocator, not a PK. Invoice numbers are unique by Branch + SequenceYear + sequence; sequence allocation must remain safe across year boundaries and Branch time-zone changes.
3. **Atomic sale:** Invoice, invoice lines, discount snapshots/allocations, batch issues, composite component issues, payment allocations, cash-drawer effects and Outbox record commit in one Branch transaction.
4. **Invoice snapshots:** Completed invoices retain immutable bilingual product/unit names, populated product attributes, price, discount and exact batch-cost issues. Later catalogue or price changes never rewrite historical invoice facts.
5. **Discount allocation:** TD-32G §17 defines invoice-scoped composite FKs from SalesInvoiceDiscountLineAllocations to both its discount and invoice line. Allocation totals equal the source basket discount exactly; deterministic largest-remainder apportionment uses 0.001 JOD units and stable tie-breaking.
6. **Returns:** A return is not a new SalesInvoice and does not consume an invoice sequence. The original invoice remains immutable. Return batch allocations trace to original invoice batch issues and historical costs.
7. **Inspection/disposition:** Each inspected quantity portion has one outcome; disposition quantity is capped by that inspection. Sellable return, quarantine and disposal approval are separate stock workflows.
8. **Cancellation:** Paid invoice cancellation requires a Central decision; Branch compensation and status transition are atomic and idempotent. A Central approval alone does not mutate the invoice.
9. **Central history:** TD-32G §8 defines read-only Central history copies for Branch-owned facts. Central is not a second authority for Branch invoice, drawer, return or stock execution.
10. **Delete behavior:** TD-32G §18 enumerates Branch-local NO ACTION relationships and selected Central review-copy relationships. No cross-database FK is introduced.

## 4. Findings requiring resolution

### F-46-01 — SalesReturnDispositions omits explicit local inventory FKs

**Severity:** High — stock-effect and return-disposition referential-integrity ambiguity.

TD-20 §7.4 defines SalesReturnDispositions.InventoryMovementId as a local inventory movement GUID when posted and InventoryQuarantineId as a local quarantine GUID when quarantined. The Branch database contains `inventory.InventoryMovements` and `inventory.InventoryQuarantines` (TD-18 §§5.1, 9.1), but TD-32G §18.1 lists no local FKs for these disposition columns.

TD-20 also describes InventoryDisposalRequestId as a Central disposal request GUID, while TD-18 §9.2 defines InventoryDisposalRequests as a Branch-origin request with a Central approval copy. TD-32G §18.2 leaves this as a Central correlation unless a same-database Branch target is explicitly defined, but the Branch request table is already specified.

**Disposition — design reconciled (2026-12-05):** `InventoryMovementId` and `InventoryQuarantineId` now have optional Branch-local NO ACTION FKs to the corresponding Branch inventory rows. `InventoryDisposalRequestId` is the original Branch-generated `InventoryDisposalRequests.InventoryDisposalRequestId`, not a Central-generated request/decision ID; Branch has an optional local NO ACTION FK to its request header. The Central synchronized SalesReturnDispositions copy preserves that source GUID and has a same-database composite NO ACTION FK `(SourceBranchId, InventoryDisposalRequestId)` to the Central request projection `(SourceBranchId, SourceRecordId)` defined in TD-32L §3.4. The Central movement/quarantine projection tuples are now defined in TD-32G §19 using `(SourceBranchId, source GUID)` against the unique `(SourceBranchId, SourceRecordId)` keys; Central-generated PKs are not used as source identifiers. TD-14 §5, TD-18 §9.2, TD-20 §7.4 and TD-32G §§18.1–18.2 are aligned. No column/table or cross-database FK is added.

Application validation must still prove that each referenced movement, quarantine and request line belongs to the same return/disposition and exact batch/quantity; the FKs establish local existence only. SQL Server 2025 (17.x) tests passed in PR #276 for all three Branch-local FKs. PR #277 adds Central projection tests for movement, quarantine and disposal-request references: same-Branch acceptance, optional NULLs, wrong-Branch and missing-parent rejection, and NO ACTION delete protection. These are isolated contract-DDL tests, not production DDL or migration evidence.

### F-46-02 — Central POS history projection FK tuples remain incomplete

**Severity:** High — Central history integrity and source-projection ambiguity.

**Disposition — design reconciled (2026-12-05):** TD-32G §19 now enumerates the Central-local NO ACTION projection FK matrix for shifts/drawers, invoices and lines, discounts and invoice-scoped discount allocations, batch/component issues, payment allocations, cancellation requests, returns/return children, inspections/dispositions, inventory movement/quarantine/disposal projections and exchange links. Each relationship uses `(SourceBranchId, original Branch parent GUID)` → `(SourceBranchId, SourceRecordId)`; Central-generated projection PKs are never confused with Branch source identifiers. Invoice-scoped alternate keys on the Central discount and invoice-line projections make each basket-discount allocation resolve to both principals under the same invoice and Branch.

No new column or table is introduced. The source Branch identity is bound into every tuple; there are no cross-database FKs. PR #277 initially tested the disposition inventory projections. **PR #305 completes the SQL Server 2025 contract-DDL catalog evidence for all 30 local relationships in this TD-32G §19 matrix**, including the previously untested Central InventoryMovements and InventoryQuarantines tuples, invoice-scoped discount allocation keys and Central SalePaymentAllocations → PaymentTransactions source tuple. Every FK is enabled, trusted and NO ACTION; valid same-Branch rows are accepted, a wrong-Branch invoice-line reference is rejected and deleting a referenced invoice is blocked. Duplicate source replay/idempotency and immutable projection transaction behavior remain separate runtime gates. F-46-05 has separate composite-key evidence in PR #273. F-46-06 Branch FK evidence is in PR #273 and Central projection evidence is now part of PR #305; PaymentMethodId parity remains under F-47-01.

### F-46-03 — Several row-local POS/return CHECK predicates have no stable names

**Severity:** Medium — physical constraint and source-manifest traceability gap.

TD-32G §8 describes row-local checks without deterministic names, while TD-32G §§13–15 name numeric code allowlists. Examples include:

- SalesInvoiceLines: Quantity > 0, BaseQuantity > 0, ConversionFactorSnapshot > 0, non-negative monetary values, DiscountAmount <= GrossLineAmount and NetLineAmount = GrossLineAmount - DiscountAmount.
- SalesInvoiceLineAttributeSnapshots: DisplayOrder >= 0 and the exactly-one typed-value-group predicate.
- SalesInvoiceDiscountLineAllocations: AllocationBasisAmount > 0 and AllocatedAmount >= 0.
- SalesReturnInspections.InspectedQuantity > 0.
- SalesReturnDispositions.Quantity > 0.

**Disposition — design reconciled (2026-12-05):** TD-32G §20 now assigns 12 deterministic `CK_{Table}_{Rule}` names and exact row-local predicates for Branch POS/Sales/Returns tables and their Central immutable synchronized-history copies. The set covers positive invoice/base quantities and conversion factor, non-negative monetary amounts, discount cap and net-amount arithmetic, attribute display order and exact ValueType-to-single-typed-value-group mapping, positive allocation basis, non-negative allocated amount, positive inspected quantity and positive disposition quantity. TD-36 §12 and TD-37 now contain the matching source-index and manifest entries. Existing WeightSource and manual-weight actor checks remain separate. Aggregate basket-discount equality, cumulative inspection/disposition quantities and concurrent return/refund caps remain transaction/application invariants. No columns, tables or numeric codes are added or changed. **SQL Server 2025 contract evidence recorded in PR #305:** all 12 SalesInvoiceLines, attribute snapshot, discount allocation, return inspection and disposition CHECKs are executed on both Branch and Central synchronized-history copies with positive/negative cases; catalog checks assert exact names, enabled and trusted state. Architecture.Tests verifies the exact source predicates against TD-36 and TD-37.

### F-46-04 — Return calculations must consume the immutable basket-discount allocations

**Severity:** High — financial correctness/feature-completion gate.

TD-32G §17.2 requires the exact basket discount to be allocated across eligible invoice lines and preserves the allocation rows as immutable completed-sale evidence. TD-32G §17.3 states that return calculations must use the saved original allocations and explicitly says the return-domain calculation must be updated before basket-discount returns are considered complete.

**Implementation disposition — Domain path and acceptance tests verified:** `SalesReturn.AddLine` selects the original invoice line's immutable `DiscountLineAllocations`; `SalesReturnLine.Create` combines the original line-level discount snapshot with those saved basket allocations and apportions the cumulative discount across partial-return quantities. It does not query current promotion definitions, prices or catalogue state. Tests cover partial returns, multiple independently identified basket discounts, an eligible zero-share allocation, and deterministic largest-remainder ties. These tests passed in PR #305 CI (Branch.Domain.UnitTests: 178/178). SQL Server persistence/transaction evidence and full return/refund concurrency-cap evidence remain separate gates.

**Owner classification recorded (2026-12-13):** F-46-04 is a reconciled design with Domain acceptance tests already passing. Its remaining persistence/transaction and concurrent refund-cap tests are mandatory Application/runtime implementation evidence; their absence does not by itself block physical-schema review. The finding remains open until that evidence is produced.

### F-46-05 — Sale and return batch provenance lacks complete same-product/source-line keys

**Severity:** High — stock-cost and return-provenance integrity.

Before reconciliation, TD-20 §5.6 gave SalesInvoiceBatchIssues separate SalesInvoiceLineId and InventoryBatchId references without a ProductId/ProductUnitId tuple; CompositeSaleComponentIssues stored component identity without a matching batch tuple FK; and SalesReturnBatchAllocations referenced its return line and issue through independent single-column FKs. Those relationships did not prove same-product/unit or exact original invoice-line provenance.

**Disposition — owner-approved physical shape (2026-12-05):** TD-44 F-44-02 has already established the Branch alternate key `AK_InventoryBatches_Batch_Product_Unit` on `(InventoryBatchId, ProductId, ProductUnitId)`. The POS design should reuse that exact tuple rather than define a competing InventoryBatch key.

1. **Normal sale batch issue:** TD-20 now adds required `ProductId` and `ProductUnitId` helper columns to `SalesInvoiceBatchIssues`, copied from the immutable `SalesInvoiceLines` row. The invoice line exposes alternate key `(SalesInvoiceLineId, ProductId, ProductUnitId)`; composite NO ACTION FKs bind both the issue to that invoice-line tuple and `(InventoryBatchId, ProductId, ProductUnitId)` to the existing `InventoryBatches` alternate key. This proves the selected batch and invoice line carry the same product/unit tuple.
2. **Composite component issue:** the existing `ComponentProductId` and `ComponentProductUnitId` now participate in composite NO ACTION FK `(InventoryBatchId, ComponentProductId, ComponentProductUnitId)` → `InventoryBatches(InventoryBatchId, ProductId, ProductUnitId)`. The existing invoice-line FK remains; component product identity is intentionally not required to equal the composite sale's parent ProductId.
3. **Return batch allocation:** TD-20 adds required `OriginalSalesInvoiceLineId` to `SalesReturnBatchAllocations`, copied from its `SalesReturnLines` row. Composite NO ACTION FKs bind `(SalesReturnLineId, OriginalSalesInvoiceLineId)` to the return-line alternate key and `(SalesInvoiceBatchIssueId, OriginalSalesInvoiceLineId)` to `SalesInvoiceBatchIssues(SalesInvoiceBatchIssueId, SalesInvoiceLineId)`. A batch allocation therefore cannot point to an issue from another original invoice line. A no-invoice exception may have no original line, but it cannot create an original-invoice batch allocation.

**Central synchronized-history parity:** TD-32G §19 now defines Central-local composite FKs scoped by `SourceBranchId` for all five product/unit and original-line relationships. The required keys are `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` on Central `inventory.InventoryBatches` (TD-32L §3.1), `(SourceBranchId, SourceRecordId, ProductId, ProductUnitId)` on Central `sales.SalesInvoiceLines`, `(SourceBranchId, SourceRecordId, SalesInvoiceLineId)` on Central `sales.SalesInvoiceBatchIssues`, and `(SourceBranchId, SourceRecordId, OriginalSalesInvoiceLineId)` on Central `sales.SalesReturnLines`. Central retains original Branch GUIDs and never creates cross-database FKs or substitutes Central-generated projection IDs.

**Disposition — design reconciled; owner approval recorded (2026-12-05):** the three helper columns and all Branch/Central composite keys are incorporated in TD-20, TD-32G, TD-32L and TD-14. No cross-database FK is introduced. SQL Server 2025 positive/negative composite-FK, wrong-product/unit, wrong-source-line, wrong-Branch and NO ACTION tests passed in PR #273 (recorded in §5/§6 below; line aligned 2026-12-08); no runtime EF Core/DDL/migration implementation is claimed.

### F-46-06 — SalePaymentAllocations.PaymentTransactionId needs a Branch-local FK

**Severity:** Medium — tender evidence integrity.

TD-20 §5.7 describes PaymentTransactionId as a local Payments transaction GUID. TD-32G §18.2 leaves it outside the enumerated FK matrix, although POS PaymentTransactions are Branch-authoritative in the same database. PaymentMethodId is a separate method-configuration reference; its Branch and Central projection FK parity is now reconciled under TD-47 F-47-01 and TD-32G §18.1–§18.2.

**Required reconciliation:** enumerate a required Branch-local NO ACTION FK from `sales.SalePaymentAllocations.PaymentTransactionId` to `payments.PaymentTransactions(PaymentTransactionId)`. TD-20 §5.7 already marks the column NOT NULL, and TD-21/TD-32H establish Branch PaymentTransactions rows for both cash and independent terminal tenders; therefore no cash NULL exception is valid. Central also stores synchronized POS PaymentTransactions history. Its exact SourceBranchId/source GUID key and Central-local composite FK from synchronized SalePaymentAllocations are now specified in TD-32H §17.1–§17.2 and TD-32G §19 under F-47-02; Central SQL Server 2025 evidence remains pending. PaymentMethodId is reconciled under F-47-01 and must not be reopened here. Provider-account and Central-only configuration identifiers remain correlations; no cross-database FK is introduced.

**Disposition — design reconciled and SQL Server 2025-verified (recorded 2026-12-08):** the required Branch-local NO ACTION FK `SalePaymentAllocations.PaymentTransactionId` → Branch `PaymentTransactions.PaymentTransactionId` is specified in TD-32G; the Branch design was required in PR #272 and validated on SQL Server 2025 in PR #273 (missing-parent rejection, NULL rejection and NO ACTION delete blocking), as already recorded in §5 and §6 below. Central synchronized POS transaction source identity and the composite allocation FK remain specified under F-47-02 with Central SQL Server 2025 evidence pending. PaymentMethodId remains reconciled under F-47-01. No cross-database FK is introduced.

## 5. Additional evidence gates

- Atomic rollback across invoice, discount allocation, batch issue, payment allocation, drawer transaction and Outbox remains an application transaction gate; the new SQL tests are isolated FK/CHECK contract DDL.
- Concurrent sale completion, duplicate replay, invoice number allocation around year boundary and return/refund caps remain runtime gates.
- Central projection duplicate source replay/idempotency and immutable history transaction behavior remain runtime gates; PR #305 verifies all 30 TD-32G §19 FK tuples, same-Branch scope, catalog metadata and NO ACTION.
- Verify return calculations continue to use immutable saved discount allocations after promotion/price/catalogue changes; Domain acceptance tests passed, but persistence and transaction proof remain open.
- F-46-05/F-46-06 SQL Server 2025 evidence: four dedicated integration tests passed against SQL Server 2025 (17.x) in PR #273; these are contract-DDL tests and do not claim production DDL/migration deployment.
- Current inventory: 227 unique entries; 135 source-crosswalked and 92 remaining. Further later-approved physical additions still require reconciliation.
- F-46-01: **design reconciled and SQL Server 2025-verified in PR #276** (Branch movement/quarantine/request local FKs, optional NULLs, missing-parent rejection, NO ACTION deletes and Central same-Branch request projection).
- F-46-02: **design reconciled; partial SQL Server 2025 evidence in PR #277** for Central SalesReturnDispositions → InventoryMovements, InventoryQuarantines and InventoryDisposalRequests (same-Branch, NULL, wrong-Branch, missing-parent and NO ACTION). Remaining TD-32G §19 relationships and replay/alternate-key coverage are pending.
- F-46-03: **design reconciled; SQL Server 2025 positive/negative CHECK and source-manifest parity evidence pending**.
- F-46-04: **design reconciled; acceptance tests merged in PR #269; SQL Server 2025 persistence/transaction evidence pending**.
- F-46-05: **design reconciled and owner-approved in PR #271; SQL Server 2025 evidence passed in PR #273** (Branch normal/component batch tuple rejection, exact return-lineage rejection, Central SourceBranchId/product/unit and return-lineage projection rejection).
- F-46-06: **Branch design reconciled in PR #272; Branch SQL Server 2025 required PaymentTransaction FK, missing-reference rejection, NULL rejection and NO ACTION delete evidence passed in PR #273**. Central synchronized POS transaction source identity and composite allocation FK are specified under F-47-02; Central SQL Server 2025 evidence remains pending. PaymentMethodId is reconciled under F-47-01.
- Whole-package Central/Branch sign-off and SQL Server runtime evidence remain open.

## 6. Batch disposition

- TD-13 POS/Sales source inventory: 23 entries were present; the missing approved allocation table has been added, yielding 24 explicit entries.
- TD-14 relationships: invoice-discount allocation parent relationships and the F-46-05 product/unit and original-line batch provenance relationships are reconciled.
- F-46-01: **design reconciled and SQL Server 2025-verified in PR #276** (Branch movement/quarantine/request local FKs, optional NULLs, missing-parent rejection, NO ACTION deletes and Central same-Branch request projection).
- F-46-02: **complete SQL Server 2025 contract evidence recorded in PR #305** for all 30 Central POS projection relationships; replay/idempotency remains a runtime gate.
- F-46-03: **all 12 named row-local CHECKs SQL Server 2025-verified in PR #305** with TD-36/TD-37 predicate parity.
- F-46-04: **Domain acceptance tests passed in PR #305 CI (178/178 Branch.Domain tests)**; persistence/transaction and concurrent refund-cap evidence remain open.
- F-46-05: **design reconciled and owner-approved in PR #271; SQL Server 2025 positive/negative composite-FK and wrong-product/unit/source-line/wrong-Branch evidence passed in PR #273**.
- F-46-06: **Branch FK design and SQL Server 2025 evidence passed in PRs #272/#273**; Central synchronized PaymentTransaction source identity and allocation FK remain under F-47-02. PaymentMethodId is reconciled under F-47-01.
- EF Core entities/configurations, DbContexts, DDL and migrations: **still blocked**.

Next audit batch should cover Payments and Refunds using TD-13 §3.7, TD-14 §7–§8, TD-21 and the applicable TD-32 physical supplements. Findings must be recorded before any physical mapping is changed.
