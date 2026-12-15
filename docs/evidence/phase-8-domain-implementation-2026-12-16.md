# Phase 8 — Domain implementation batch evidence

**Date:** 2026-12-16  
**Repository:** `hayajnehali/SupermarketSystem`  
**Branch:** `phase-8-domain-implementation-batch-2026-12-16`  
**Pull request:** [#336](https://github.com/hayajnehali/SupermarketSystem/pull/336)  
**Status:** Implementation batch submitted for CI/review; Phase 8 remains open.

## Implemented Aggregate Roots

| Domain type | Authority | Responsibility |
|---|---|---|
| `Central.Domain.Organization.Branch` | Central | Branch master lifecycle; suspension blocks operational changes without deleting history. |
| `Central.Domain.Organization.Employee` | Central | Employee profile separate from Identity; manages effective-dated multi-branch assignments. |
| `Central.Domain.Procurement.Supplier` | Central | Supplier approval/suspension and supplier-owned contacts; at most one active primary contact. |
| `Central.Domain.Procurement.PurchaseOrder` | Central | Purchase-order lines and price snapshots; approval requires an approved supplier and at least one line. |
| `Branch.Domain.Procurement.PurchaseRequest` | Branch origin | Branch-originated purchase need; Central decision is received as a status, not decided locally. |
| `Central.Domain.ProductCatalog.ProductRequest` | Central workflow copy | Receives branch proposal lines and appends Central decisions; approval does not create a Product. |
| `Central.Domain.Pricing.PriceVersion` | Central | Versioned price publication; approved/published price rows are immutable. |
| `Central.Domain.Crm.Customer` | Central | Business profile separate from Identity; activation requires verification of the same normalized phone. |
| `Central.Domain.Online.OnlineOrder` | Central | Order-line price/product snapshots and fulfillment lifecycle; payment status remains separate. |
| `Central.Domain.Inventory.Stocktake` | Central | Stocktake workflow; counting requires a complete Branch freeze acknowledgement and immutable expected quantities. |

## Owned types added

- `EmployeeBranchAssignment`: employee's effective-dated branch assignment; supports multiple branches as TD-15 requires.
- `SupplierContact`: supplier contact; owned by Supplier.
- `PurchaseOrderLine`: product/unit/quantity/price snapshot; owned by PurchaseOrder.
- `PurchaseRequestLine`: requested product/unit/quantity; owned by Branch PurchaseRequest.
- `ProductRequestLine` and `ProductRequestDecision`: proposed bilingual product data and append-only Central decision history.
- `ProductPrice`: product/unit/branch price snapshot; owned by PriceVersion.
- `OnlineOrderLine` and `OrderStatusHistory`: immutable order snapshot and append-only status transition evidence.
- `StocktakeScopeLine`: stocktake scope and expected-quantity snapshot.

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

These tests are authored but **not yet reported as passing**. PR #336 must complete the repository's Release build, unit tests, SQL Server 2025 contract tests, Architecture tests and license audit.

## Important semantic corrections to the initial coverage pass

The initial report's name-based crosswalk is not sufficient and contains classification errors that must be corrected in the full table-by-table matrix:

1. `catalog.ProductCategories`, `catalog.Brands`, `catalog.Countries`, `catalog.Products` and `catalog.ProductUnits` are Central-authoritative business concepts; Branch copies are read-only projections. They must not be classified as projection-only concepts in Central.
2. `inventory.Warehouses` and `inventory.WarehouseLocations` are Branch-authoritative reference data; Central holds synchronized reference/projection data.
3. `inventory.InventoryBalances` is an operational projection/read model, not an independent ledger aggregate.
4. `inventory.InventoryMovements` is the authoritative Branch movement ledger; Central keeps synchronized history.

The corrections above are examples identified from TD-16/TD-18. They must be propagated to every applicable row and cited to exact source sections. No blanket classification is inferred from table names.

## Remaining work — Phase 8 is not closed

The following domain areas still require source-backed classification, justified aggregate boundaries, implementation where required, and invariant tests:

- Organization/access beyond Branch and Employee: assignments, roles/permissions, devices, sessions, access snapshots and runtime policies.
- Product catalog extensions: attributes, media, unit conversions, composite products, barcode/availability, Branch-originated product requests.
- Procurement: supplier terms/prices/identifiers, receipt workflows, invoice registration and three-way matching, supplier returns and settlements.
- Pricing/promotion: promotion publication, conditions/rewards, coupons, quotas and redemption events.
- Inventory: stock transfers, stocktake assignments/counts/recounts/variance decisions, quarantine, disposal and reorder/expiry policies.
- POS/Payments: remaining POS auxiliary workflows, refunds, refund allocations/execution, reconciliation and cash workflows.
- CRM/Loyalty: customer verification history, duplicate resolution, carts, loyalty accounts/ledger/lots/allocations and complaints.
- Fulfillment: picking, delivery assignments/attempts, pickup handover, failed-delivery returns and disputes.
- Operations/Maintenance/Alerts/Audit: expense requests/approvals/execution, assets/maintenance lifecycle, alert actions and domain-owned audit behavior.
- Semantic review of all existing Domain types, not only name matches.
- Complete corrected 228-entry coverage matrix with evidence and explicit Pending verification where Phase 7 physical detail is unaudited.

## Explicit boundaries

- Phase 7 remains **owner-skipped / technically incomplete**; the sequencing bypass is not approval of Central or Branch schemas.
- No EF Core, DbContexts, Configurations, Infrastructure mappings, production DDL or Migrations are authorized by this batch.
- Phases 9 and 10 remain blocked until their separate schema approval gate is satisfied or the owner issues a separate explicit waiver after risk review.


## Implementation expansion — same PR #336

The implementation now contains **20 Aggregate Roots** (not only the initial 10 listed above), and **17 focused unit-test files**:

- Organization: `Branch`, `Employee`, `Role`, `Permission`.
- Procurement: `Supplier`, `PurchaseOrder`, Branch `PurchaseRequest`, Branch `PurchaseReceipt`, Branch `SupplierInvoice`, Central `SupplierReturn`.
- Product/Pricing: Central `ProductRequest`, `PriceVersion`, `Promotion`.
- Customer/Commerce: `Customer`, `OnlineOrder`.
- Inventory: `Stocktake`, `StockTransfer`.
- POS/Fulfillment: Branch `Refund`, `PickingSession`, `DeliveryAttempt`.

Additional owned records include promotion conditions/rewards, receipt and invoice lines, supplier-return lines/events/settlement, refund lines/tender allocations, stock-transfer lines/events/receipt installments, and picking lines/barcode scans.

The additional lifecycle invariants include:
- TD-34 stable code alignment for PurchaseRequestStatus, PurchaseReceiptStatus, SupplierInvoiceStatus, PromotionStatus, PaymentRefundStatus, StocktakeStatus, PickingSessionStatus, FulfillmentLineStatus, BarcodeScanResult and StockTransferStatus.
- PurchaseRequest and SupplierInvoice remain transient draft objects until a registered/submitted state is assigned; no synthetic numeric status outside the approved registry is persisted.
- PurchaseReceipt exceptional intent requires Central approval before Branch records physical acceptance.
- Promotion approval is distinct from scheduling and activation.
- Supplier return cannot be prepared or handed over before Central approval; settlement follows physical handover.
- POS refund remains cash-only; electronic original tenders require Central approval before payout. Tender cumulative caps across multiple refunds remain an atomic Application/transaction invariant.
- Picking records every scan attempt, but mismatch/unknown barcodes never alter the ordered product or picked quantity.
- Stock transfer has separate dispatch and receipt authorization events, permits multiple receipt installments, and prevents cumulative receipt above dispatched quantity.
- DeliveryAttempt enforces the first-release single-attempt rule and requires a reason on failure.

**Current-head verification is pending.** The last completed full Release build/test + Architecture result was on commit `5dbe806`; the subsequent SupplierReturn and DeliveryAttempt additions require the new CI run to finish. SQL Server 2025 integration checks also must pass. Do not treat the prior commit's green checks as proof for the current head.
