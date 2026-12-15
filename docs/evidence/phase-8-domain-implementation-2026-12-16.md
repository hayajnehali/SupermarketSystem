# Phase 8 — Domain implementation batch evidence

**Date:** 2026-12-16  
**Repository:** `hayajnehali/SupermarketSystem`  
**Branch:** `phase-8-domain-implementation-batch-2026-12-16`  
**Pull request:** [#336](https://github.com/hayajnehali/SupermarketSystem/pull/336)  
**Status:** Implementation batch submitted for CI/review; Phase 8 remains open.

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

## Remaining work — Phase 8 is not closed

The following domain areas still require source-backed classification, justified aggregate boundaries, implementation where required, and invariant tests:

- Organization/access beyond Branch, Employee, Role, Permission, RegisteredDevice, EmployeeSession and RuntimePolicy: Branch access snapshots, snapshot employees/permissions/devices, Branch-local employee sessions and Branch runtime-policy projections.
- Product catalog extensions: attributes, media, unit conversions, composite products, barcodes and availability; Branch/Central ProductRequest roots are present.
- Procurement: supplier terms/prices/identifiers, receipt approval decisions, invoice three-way matching/discrepancies/due dates/payments; supplier-return workflow is present.
- Pricing/promotion: price publication and promotion conditions/rewards are present; coupons, quotas and redemption events remain.
- Inventory: stock transfer and stocktake header are present; stocktake assignments/counts/recounts/variance decisions, quarantine, disposal and reorder/expiry policies remain.
- POS/Payments: POS refund and tender-allocation model is present; online refund/cancellation workflow, refund execution, payment reconciliation and remaining cash workflows remain.
- CRM/Loyalty: customer, complaint and loyalty-account ledger/lot model are present; phone-verification history, duplicate resolution, carts, loyalty rule governance and Offline pending-event reconciliation remain.
- Fulfillment: picking and single delivery-attempt models are present; delivery assignments/shift coordination, pickup handover, failed-delivery returns and disputes remain.
- Operations/Maintenance/Alerts/Audit: expense requests/approvals/execution, assets/maintenance lifecycle, alert actions and domain-owned audit behavior.
- Semantic review of all existing Domain types, not only name matches.
- Complete corrected 228-entry coverage matrix with evidence and explicit Pending verification where Phase 7 physical detail is unaudited.

## Explicit boundaries

- Phase 7 remains **owner-skipped / technically incomplete**; the sequencing bypass is not approval of Central or Branch schemas.
- No EF Core, DbContexts, Configurations, Infrastructure mappings, production DDL or Migrations are authorized by this batch.
- Phases 9 and 10 remain blocked until their separate schema approval gate is satisfied or the owner issues a separate explicit waiver after risk review.


## Implementation expansion — same PR #336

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
