# Phase 8 — Domain implementation batch evidence

**Date:** 2026-12-16  
**Repository:** `hayajnehali/SupermarketSystem`  
**Branch:** `codex/phase-8-domain-coverage-completion`
**Pull request:** [#336](https://github.com/hayajnehali/SupermarketSystem/pull/336)  
**Status (updated 2026-12-17):** PR #337 is merged and Phase 8 Domain coverage is complete. Entries below preserve the historical state observed when written.

## Current continuation — 2026-12-16

This continuation adds three Aggregate Roots and two focused test files, extending the implemented root inventory from 26 to 29 and the focused test-file inventory from 23 to 25:

- Branch `BranchAccessSnapshot`: verifies exact snapshot bytes by SHA-256, bounds Offline validity, owns employee/permission/device snapshot records, and defaults missing permissions to denial.
- Branch `BranchEmployeeSession`: enforces snapshot membership, idle expiry and an absolute deadline; rebinding a snapshot preserves both deadlines.
- Central `ProductAttributeDefinition`: owns reusable attribute definition lifecycle. `Product` owns typed attribute values, media metadata, barcodes, unit conversions, and composite components.
- Central `Employee` owns effective-dated permission grant/revoke history. `Supplier` owns product terms/prices/identifiers and versioned return terms, following the owner's aggregate-boundary clarifications in TD-52 §22.
- Branch `InventoryBalance` remains an operational Aggregate Root for balance consistency; `InventoryMovements` remains the historical source of truth, following TD-52 §22.

New Domain types and enums are documented in Arabic XML comments. New Product child records are exposed through read-only aggregate methods so the current pre-Phase-9 EF model does not discover unmapped navigation properties by convention; no EF configuration or attribute was added.

Final verification on the current working tree passed: Physical Schema SQL Server 2025 111/111, Central SQL integration 2/2, Central Domain 123/123, Branch Domain 200/200, and Architecture 43/43. The tests used the local Docker SQL Server documented in [Phase 6 SQL Server evidence](phase-6-sqlserver-2025-evidence.md): container `sqlserver2025-f47`, SQL Server 2025 image, port `14333`. The harness creates a uniquely named database per test and drops it afterward. The connection password is read from the container at runtime and is not stored in project documentation or printed. The full solution Release build also succeeded with analyzer warnings and no errors.

Limitations recorded for this continuation: strict `supplier-product-terms/v1` payload property validation, non-GTIN symbology-specific parsing, uploaded media signature/storage validation, product-graph cycle detection, and cross-aggregate uniqueness/transactional checks remain at the owning Application or persistence boundary as specified by the designs. Other rows in the coverage matrix still require implementation or a source-backed non-Domain disposition; this continuation does not close Phase 8.

No EF Core, DbContexts, Infrastructure mappings, production DDL, migrations, packages, or new application architecture patterns were added. Phase 7 remains owner-skipped and technically incomplete; phases 9 and 10 remain blocked.

`Product` now owns Central-governed `ProductBranchAvailability` periods. The Domain rejects invalid UTC intervals and overlapping periods for the same branch (TD-16 §3.4; TD-32B §§11.1, 14). The Central Domain Release build succeeded after this change (0 warnings, 0 errors). The focused test compiled, but local VSTest aborted because the testhost did not connect within 90 seconds. GitHub Actions on commit `b33dd6e` completed successfully: solution build and all test projects, SQL Server 2025 physical-schema tests, Architecture tests, and the NuGet direct/transitive license audit passed.

This continuation also fills six existing stocktake crosswalk rows under the approved Central `Stocktake` root: batch/location freeze snapshots, assignments, first counts, recounts, variance cases and append-only variance decisions. It records source balance versions, exact frozen on-hand reconciliation, conversion snapshots, counter-assignment validation, sequence/reason rules, and adjustment quantity limits from TD-18/TD-32L/TD-32M. The focused project build succeeds; full CI is pending for this later stocktake change.

The same batch also adds Customer-owned phone verification history and the Central `CustomerDuplicateResolution` aggregate, following TD-22 §2.2–2.3. Verification stores a copied OTP hash only; duplicate records retain both customer identities and require approval before completion.

The batch adds the TD-22 §3.1 Cart aggregate and its owned CartLine, with active-cart editing, selected-branch changes, positive quantities, and a terminal order-conversion state. The coverage matrix now has 83 unresolved rows.

It also adds invoice-line attribute snapshots under Branch `SalesInvoiceLine`. Inputs are keyed by exact invoice-line identity, prepared and validated before invoice completion mutates state, and then attached only during completion (TD-20 §5.4 and §10.2). The matrix now has 82 unresolved rows.

## Implemented Aggregate Roots

The consolidated PR currently adds **26 Aggregate Roots** across Central and Branch, with **23 focused unit-test files**.

| Domain type | Authority | Responsibility |
|---|---|---|
| `Central.Domain.Organization.Branch` | Central | Branch master lifecycle; suspension blocks operational changes without deleting history. |
| `Central.Domain.Organization.Employee` | Central | Employee profile separate from Identity; manages effective-dated multi-branch assignments. |
| `Central.Domain.Organization.Role` / `Permission` | Central | Central role and permission catalogues; role-owned grants and system-role protection. |
| `Central.Domain.Procurement.Supplier` | Central | Supplier approval/suspension and supplier-owned contacts; at most one active primary contact. |
| `Central.Domain.Procurement.PurchaseOrder` | Central | Purchase-order lines and price snapshots; approval requires an approved supplier and at least one line. |
| `Branch.Domain.Procurement.PurchaseRequest` | Branch origin | Branch-originated purchase need; Central decision is received as a status, not decided locally. |
| `Branch.Domain.Procurement.PurchaseReceipt` / `SupplierInvoice` | Branch | Physical supplier receipt and invoice registration; Central approval/matching authority remains separate. |
| `Central.Domain.Procurement.SupplierReturn` | Central | Supplier-return approval and settlement; Branch physical preparation/handover is recorded as source evidence. |
| `Branch.Domain.ProductCatalog.ProductRequest` | Branch origin | Creates and submits bilingual product proposals; cannot create or approve Products locally. |
| `Central.Domain.ProductCatalog.ProductRequest` | Central workflow copy | Receives branch proposal lines and appends Central decisions; approval does not create a Product. |
| `Central.Domain.Pricing.PriceVersion` | Central | Versioned price publication; approved/published price rows are immutable. |
| `Central.Domain.Pricing.Promotion` | Central | Typed promotion conditions/rewards and explicit approval, scheduling, activation and expiry. |
| `Central.Domain.Crm.Customer` | Central | Business profile separate from Identity; activation requires verification of the same normalized phone. |
| `Central.Domain.Crm.CustomerComplaint` | Central | Complaint status, employee assignment history and append-only actions. |
| `Central.Domain.Crm.LoyaltyAccount` | Central | Ledger-derived points balance, earn/redeem/expire, earn reversal and redeemed-point restoration. |
| `Central.Domain.Online.OnlineOrder` | Central | Order-line price/product snapshots and fulfillment lifecycle; payment status remains separate. |
| `Central.Domain.Inventory.Stocktake` | Central | Stocktake workflow; counting requires a complete Branch freeze acknowledgement and immutable expected quantities. |
| `Central.Domain.Inventory.StockTransfer` | Central | Approved dispatch and separately authorized, installment-based Branch receipt with quantity caps. |
| `Branch.Domain.Pos.Payments.Refund` | Branch | POS refund lines/tender allocations; cash-only payout and Central exception approval for electronic original tenders. |
| `Branch.Domain.Pos.Fulfillment.PickingSession` | Branch | Picking session, barcode scan history and quantity-safe matching. |
| `Branch.Domain.Pos.Fulfillment.DeliveryAttempt` | Branch | Single first-release delivery attempt with required failure reason. |

## Owned types added

- `ProductBranchAvailability`: Product-owned, Central-governed branch availability period; overlapping periods for the same product/branch are rejected. The status codes match the approved `ProductBranchAvailabilityStatus` family (TD-16 §3.4; TD-32B §11.1).
- `StocktakeAssignment`, `StocktakeLine`, `StocktakeRecount`, `StocktakeVarianceCase`, and `StocktakeVarianceDecision`: Central Stocktake-owned records for assigned blind counts, conversion snapshots, recount sequence and reason, variance investigation, and append-only adjustment decisions (TD-18 §§7.3–7.4; TD-32L; TD-32M).
- `StocktakeScopeLineBatchSnapshot`: immutable freeze snapshot of the batch/location balance buckets, cost, status, expiry and eight-byte source balance version; aggregate freeze confirmation checks its on-hand total against the Branch quantity (TD-18 §7.6; TD-32M §3.2).
- `CustomerPhoneVerification`: Customer-owned OTP hash verification history with expiry, attempt count, and terminal states; activating a Customer requires completing a verification for its current normalized phone (TD-22 §2.2).
- `CustomerDuplicateResolution`: Central aggregate for proposing, approving/rejecting, and completing a duplicate-to-canonical customer link without deletion (TD-22 §2.3).
- `Cart` and `CartLine`: Central customer's editable pre-checkout cart, locked after conversion to an order (TD-22 §3.1).
- `SalesInvoiceLineAttributeSnapshot`: immutable sale-time attribute values attached to an exact invoice line only during invoice completion (TD-20 §5.4 and §10.2).
- `EmployeeBranchAssignment`: employee's effective-dated branch assignment; supports multiple branches as TD-15 requires.
- `SupplierContact`: supplier contact; owned by Supplier.
- `PurchaseOrderLine`: product/unit/quantity/price snapshot; owned by PurchaseOrder.
- `PurchaseRequestLine`: requested product/unit/quantity; owned by Branch PurchaseRequest.
- `ProductRequestLine` and `ProductRequestDecision`: proposed bilingual product data and append-only Central decision history.
- `ProductPrice`: product/unit/branch price snapshot; owned by PriceVersion.
- `OnlineOrderLine` and `OrderStatusHistory`: immutable order snapshot and append-only status transition evidence.
- `StocktakeScopeLine`: stocktake scope and expected-quantity snapshot.
- `PromotionCondition` / `PromotionReward`: typed promotion rules owned by Promotion.
- `PurchaseReceiptLine` / `SupplierInvoiceLine`: Branch-owned receiving and invoice detail.
- `SupplierReturnLine` / `SupplierReturnEvent` / `SupplierReturnSettlement`: Central return workflow with Branch-originated physical evidence.
- `RefundLine` / `RefundTenderAllocation`: POS refund details and original-tender allocation.
- `StockTransferLine` / `StockTransferEvent` / `StockTransferReceiptLine`: immutable transfer lifecycle and receipt installments.
- `PickingLine` / `PickingLineScan`: order-line picking and append-only barcode scans.
- `ComplaintAssignment` / `ComplaintAction`: complaint assignment history and actions.
- `LoyaltyPointLot` / `LoyaltyPointLotAllocation` / `LoyaltyPointTransaction`: account-scoped point ledger and lot accounting.

Each public type includes Arabic XML documentation for its responsibility and ownership. All entity identities come from the existing `EntityBase` UUID v4 policy; no caller-supplied primary keys were introduced.

## Unit-test coverage added

- `tests/Central.Domain.UnitTests/Organization/BranchAndEmployeeTests.cs`
- `tests/Central.Domain.UnitTests/Procurement/SupplierAndPurchaseOrderTests.cs`
- `tests/Central.Domain.UnitTests/ProductCatalog/ProductRequestTests.cs`
- `tests/Central.Domain.UnitTests/Pricing/PriceVersionTests.cs`
- `tests/Central.Domain.UnitTests/Crm/CustomerTests.cs`
- `tests/Central.Domain.UnitTests/Online/OnlineOrderTests.cs`
- `tests/Central.Domain.UnitTests/Inventory/StocktakeTests.cs`
- `tests/Branch.Domain.UnitTests/Procurement/PurchaseRequestTests.cs`

All 20 test files are authored. On commit `5c9aee2`, Release build and all tests passed (Central Domain 93, Branch Domain 189, Central SQL integration 2), Architecture tests passed, and the NuGet license audit passed. The separate SQL Server 2025 physical-schema integration job is still running; current-head completion is required before merge.

## Important semantic corrections to the initial coverage pass

The initial report's name-based crosswalk is not sufficient and contains classification errors that must be corrected in the full table-by-table matrix:

1. `catalog.ProductCategories`, `catalog.Brands`, `catalog.Countries`, `catalog.Products` and `catalog.ProductUnits` are Central-authoritative business concepts; Branch copies are read-only projections. They must not be classified as projection-only concepts in Central.
2. `inventory.Warehouses` and `inventory.WarehouseLocations` are Branch-authoritative reference data; Central holds synchronized reference/projection data.
3. `inventory.InventoryBalances` is an operational projection/read model, not an independent ledger aggregate.
4. `inventory.InventoryMovements` is the authoritative Branch movement ledger; Central keeps synchronized history.

The corrections above are examples identified from TD-16/TD-18. They must be propagated to every applicable row and cited to exact source sections. No blanket classification is inferred from table names.

## Phase 8 continuation — PR #337

The continuation maps the 82 previously pending TD-13 rows to implemented Domain aggregates/owned records or documented source-backed dispositions. It covers procurement reviews and supplier payments; inventory stock requests, disposal and stocktake evidence; sales cancellation, invoice operations and return inspections; online payment/provider/reconciliation and refund exception review; order reservation and fulfillment cases; promotion redemption; loyalty rules; expenses, deposits, maintenance and alerts. Aggregate ownership follows the approved boundaries, including Product children under Product and supplier-product records under Supplier.

The coverage matrix now has 228 rows and zero `Pending` classifications. Domain changes include invariant tests for procurement, operational alerts, sales return disposition and invoice operations. Implementation does not authorize persistence/schema work; cross-use-case concurrency constraints remain at the Application/database boundary as stated in the design documents.

**Verification status:** Full Release build and relevant tests must be recorded from the current working tree/PR checks before Phase 8 can be closed. The prior local focused test invocation stalled before reporting a result; it is not counted as passing. SQL Server integration verification is likewise pending the isolated test service/check result.

## Explicit boundaries

- Phase 7 remains **owner-skipped / technically incomplete**; the sequencing bypass is not approval of Central or Branch schemas.
- No EF Core, DbContexts, Configurations, Infrastructure mappings, production DDL or Migrations are authorized by this batch.
- Phases 9 and 10 remain blocked until their separate schema approval gate is satisfied or the owner issues a separate explicit waiver after risk review.


## Historical implementation expansion — PR #336

The implementation now contains **26 Aggregate Roots** (not only the initial 10 listed above), and **23 focused unit-test files**:

- Organization: `Branch`, `Employee`, `Role`, `Permission`, `RegisteredDevice`, `EmployeeSession`, `RuntimePolicy`.
- Procurement: `Supplier`, `PurchaseOrder`, Branch `PurchaseRequest`, Branch `PurchaseReceipt`, Branch `SupplierInvoice`, Central `SupplierReturn`.
- Product/Pricing: Branch and Central `ProductRequest`, `PriceVersion`, `Promotion`.
- Customer/Commerce: `Customer`, `CustomerComplaint`, `LoyaltyAccount`, `OnlineOrder`.
- Inventory: `Stocktake`, `StockTransfer`.
- POS/Fulfillment: Branch `Refund`, `PickingSession`, `DeliveryAttempt`.

Additional owned records include promotion conditions/rewards, receipt and invoice lines, supplier-return lines/events/settlement, refund lines/tender allocations, stock-transfer lines/events/receipt installments, and picking lines/barcode scans.

The additional lifecycle invariants include:
- TD-34 code values were checked for the registered families used here: PurchaseReceiptStatus, SupplierInvoiceStatus, PromotionStatus, PaymentRefundStatus, StocktakeStatus, TransferStatus/StockTransferEventType, PickingSessionStatus, FulfillmentLineStatus, BarcodeScanResult, LoyaltyAccountStatus, LoyaltyTransactionType, LoyaltySourceType, LoyaltyLotStatus, LoyaltyAllocationType, ComplaintCategory/Status/ActionType. Other workflow status families (including PurchaseRequest, SupplierReturn, ProductRequest and DeliveryAttempt) are sourced from their owning TD-15–TD-23 table contracts and remain part of the final semantic code audit; they are not claimed as TD-34 entries.
- PurchaseRequest and SupplierInvoice remain transient draft objects until a registered/submitted state is assigned; no synthetic numeric status outside the approved registry is persisted.
- PurchaseReceipt exceptional intent requires Central approval before Branch records physical acceptance.
- Promotion approval is distinct from scheduling and activation.
- Supplier return cannot be prepared or handed over before Central approval; settlement follows physical handover.
- POS refund remains cash-only; electronic original tenders require Central approval before payout. Tender cumulative caps across multiple refunds remain an atomic Application/transaction invariant.
- Picking records every scan attempt, but mismatch/unknown barcodes never alter the ordered product or picked quantity.
- Stock transfer has separate dispatch and receipt authorization events, permits multiple receipt installments, and prevents cumulative receipt above dispatched quantity.
- DeliveryAttempt enforces the first-release single-attempt rule and requires a reason on failure.

**Current-head verification:** code commit `5c9aee2` passed Release build and all tests (Central Domain 93, Branch Domain 189, Central SQL integration 2), Architecture tests, and NuGet license audit. The separate SQL Server 2025 physical-schema integration job remains in progress at the time of this update. The evidence correction itself will create a documentation-only commit and retrigger CI; merge remains blocked until every required check on the final PR head is green.

## Final Phase 8 closure — 2026-12-17

The continuation completed the 82 formerly pending dispositions; the coverage matrix has 228/228 rows and zero Pending classifications. PR #337 passed its four GitHub checks (solution build/tests, SQL Server 2025 physical-schema integration, architecture tests, and NuGet license audit), then merged into `master` as `08fa96cf63178445933201740532bbdba98212dd`.

Phase 8 is closed for Domain coverage. Phase 7 remains technically incomplete and its physical-schema approval gate remains open. Phase 9 is the next roadmap stage, but EF Core work remains blocked until that gate is explicitly closed. This record authorizes no schema changes or migrations.
