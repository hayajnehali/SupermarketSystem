# Phase 8 — Domain Entity Coverage Report

**Repository:** `hayajnehali/SupermarketSystem`  
**Branch:** `phase-7-final-physical-closure-2026-12-15`  
**Date:** 2026-12-16  
**Status:** **Assessment completed; implementation/closure blocked by unmapped domain candidates and unresolved Phase 7 physical evidence.**  
**Authority:** TD-13, TD-14, TD-27, TD-28/solution blueprint, module design documents TD-15–TD-23, AGENTS.md, and owner-directed Phase 7 bypass recorded in ROADMAP-TO-API.md and TD-52 §20.

## 1. Executive result

The TD-13 inventory contains **228 logical table entries**. TD-52 §18 defines **226 active physical tables**; two inventory entries are excluded/deferred in the first-release physical count and are retained below as explicit exclusions. The source tree currently contains **49 Central/Branch Domain source files including project files and enums**. A name-based crosswalk finds **33 active table-name matches** to existing concrete Domain types. This is a navigation aid, not proof that the matching type implements the table's complete invariants or that every matching type is an aggregate root.

- Active inventory rows: **226**
- Active rows with an existing matching Domain type by name: **33**
- Business aggregate candidates without a matching Domain type: **137**
- Classification totals: Persistence / Technical / Audit: 14; Domain Entity / Aggregate candidate: 88; Child Entity / Owned record (provisional): 74; Association / Join: 2; Value Object / Snapshot representation (provisional): 8; Projection / Read Model: 40.
- No entity was generated from a table name alone. This avoids introducing anemic entities, false aggregate roots, duplicated Central/Branch authority, or unsupported properties while the owner has explicitly bypassed (not approved) Phase 7.

## 2. Existing Domain implementation observed

**Central Domain** currently contains the Product Catalog types: Brand, Country, Product, ProductCategory, ProductUnit and related enums.

**Branch Domain** currently contains Inventory/POS types: Warehouse, WarehouseLocation, InventoryBalance, InventoryBatch, InventoryMovement/Line, StockReservation/Allocation, StocktakeLock, StockTransferReceiptLine, InventoryQuarantine, InventoryDisposalRequest/Line, InventoryDisposal/Line, CashierShift, CashDrawerReconciliation, CashDrawerTransaction, SuspendedSale/Line, SalesInvoice/Line/Discount/DiscountLineAllocation, SalesReturn/Line, SalePaymentAllocation and PaymentTransaction, plus related enums.

The source tree does not currently expose Domain types for several major business areas in TD-13, including Organization/Access, Product request/attributes/media, Procurement/Supplier lifecycle, Pricing/Promotions, Stocktake/Transfer governance, POS auxiliary workflows, Payments/Refunds, Online/CRM/Loyalty, Fulfillment, Operations/Expenses/Cash deposits, Maintenance, Alerts and business audit workflows. Some of these records are projections, child entities, association rows or technical records and must not become independent aggregates automatically.

## 3. DDD classification policy

- **Domain Entity / Aggregate candidate:** a business concept with identity and lifecycle; aggregate-root status must be justified by a true consistency boundary.
- **Child Entity / Owned record:** identity-bearing detail accessed and mutated only through its owning aggregate.
- **Association / Join:** relationship representation; model through aggregate behavior or an explicit association entity only where it has its own attributes/lifecycle/invariants.
- **Value Object / Snapshot representation:** immutable value semantics owned by an aggregate; preserve historical snapshots without creating independent roots.
- **Projection / Read Model:** a copy or synchronized view of another authority; it does not become a second business authority.
- **Persistence / Technical / Audit:** Identity plumbing, synchronization infrastructure, append-only audit/technical storage and reporting execution state; keep outside the business Domain unless a specific business invariant is approved.

## 4. Complete TD-13 table crosswalk

This matrix includes every TD-13 inventory row and records a conservative first-pass classification. "Provisional" classifications require confirmation against the relevant module's aggregate/lifecycle sections. A missing type is a candidate gap, not automatic authorization to invent its fields or invariants. A matching name is not a completeness certification.

| Table | Placement | Classification | Existing Domain type | Disposition |
|---|---|---|---|---|
| `auth.Users` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.UserRoles` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.LoginAttempts` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.CustomerSessions` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `org.Branches` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.Employees` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.EmployeeBranchAssignments` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.Roles` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.Permissions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.RolePermissions` | C | Association / Join | — | Model through owning aggregate; independent type only if invariant/lifecycle requires it |
| `org.EmployeePermissionGrants` | C | Association / Join | — | Model through owning aggregate; independent type only if invariant/lifecycle requires it |
| `org.RegisteredDevices` | C authoritative; B approved snapshot via `org.BranchAccessSnapshotDevices` | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.EmployeeSessions` | C authoritative; B local state via `org.BranchEmployeeSessions` | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.BranchAccessSnapshots` | B | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `org.BranchAccessSnapshotEmployees` | B | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `org.BranchAccessSnapshotPermissions` | B | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `org.RuntimePolicies` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.BranchRuntimePolicies` | B projection of C | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductCategories` | C; B read-only projection | Projection / Read Model | `ProductCategory` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductBranchAvailability` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.Brands` | C; B read-only projection | Projection / Read Model | `Brand` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.Countries` | C; B read-only projection | Projection / Read Model | `Country` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductRequests` | B request origin; C approval authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `catalog.ProductRequestLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `catalog.ProductRequestDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `catalog.Products` | C; B read-only projection | Projection / Read Model | `Product` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductBarcodes` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductUnits` | C; B read-only projection | Projection / Read Model | `ProductUnit` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductUnitConversions` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.CompositeProductComponents` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductAttributeDefinitions` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductAttributes` | C; B read-only projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductMedia` | C; B read-only projection or media reference | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `procurement.Suppliers` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierContacts` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierProductTerms` | C | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `procurement.SupplierReturnTerms` | C | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `procurement.SupplierProductPrices` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierProductIdentifiers` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseRequests` | C authoritative workflow; B request origin/projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseRequestLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseRequestDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseRequestDecisionLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseOrders` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseOrderLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseReceipts` | B execution record; C synchronized projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `procurement.PurchaseReceiptLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseReceiptDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseReceiptDecisionLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierInvoices` | B registration; C approval authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierInvoiceMatchLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierInvoiceDiscrepancies` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierInvoiceDueDates` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierPayments` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.PurchaseOrderRevisions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `procurement.SupplierReturnLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `procurement.SupplierReturnSettlements` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.Warehouses` | B; C synchronized reference/projection | Projection / Read Model | `Warehouse` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.WarehouseLocations` | B; C required synchronized reference projection | Projection / Read Model | `WarehouseLocation` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.InventoryBatches` | B authoritative; C projection | Domain Entity / Aggregate candidate | `InventoryBatch` | Present: InventoryBatch |
| `inventory.InventoryBalances` | B authoritative; C read-only projection | Domain Entity / Aggregate candidate | `InventoryBalance` | Present: InventoryBalance |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `InventoryMovement` | Present: InventoryMovement |
| `inventory.InventoryMovementLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryMovementLine` | Present: InventoryMovementLine |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | Domain Entity / Aggregate candidate | `StockReservation` | Present: StockReservation |
| `inventory.StockReservationAllocations` | B | Child Entity / Owned record (provisional) | `StockReservationAllocation` | Present: StockReservationAllocation |
| `inventory.Stocktakes` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeScopeLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeLocks` | B | Domain Entity / Aggregate candidate | `StocktakeLock` | Present: StocktakeLock |
| `inventory.StocktakeAssignments` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeRecounts` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeVarianceCases` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeVarianceDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeVarianceDecisionAllocations` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StocktakeSessionEvents` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StockTransfers` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StockTransferLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StockTransferReceiptLines` | B authoritative; C synchronized projection | Child Entity / Owned record (provisional) | `StockTransferReceiptLine` | Present: StockTransferReceiptLine |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StockTransferEvents` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.InventoryQuarantines` | B authoritative; C projection | Domain Entity / Aggregate candidate | `InventoryQuarantine` | Present: InventoryQuarantine |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | Domain Entity / Aggregate candidate | `InventoryDisposalRequest` | Present: InventoryDisposalRequest |
| `inventory.InventoryDisposalRequestLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryDisposalRequestLine` | Present: InventoryDisposalRequestLine |
| `inventory.InventoryDisposalDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.InventoryDisposalDecisionLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | Projection / Read Model | `InventoryDisposal` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.InventoryDisposalLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryDisposalLine` | Present: InventoryDisposalLine |
| `inventory.ReorderPolicies` | C policy; B approved local projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `inventory.StockIncreaseRequestDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `pricing.PriceVersions` | C; B approved version projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.BranchPricingSnapshots` | B | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `pricing.ProductPrices` | C; B approved price projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.PromotionVersions` | C; B approved version projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.Promotions` | C; B approved promotion projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.PromotionConditions` | C; B projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.PromotionRewards` | C; B projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.Coupons` | C; B projection only if required for local validation | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.CashierShifts` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `CashierShift` | Present: CashierShift |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | Child Entity / Owned record (provisional) | `CashDrawerReconciliation` | Present: CashDrawerReconciliation |
| `sales.SuspendedSales` | B | Domain Entity / Aggregate candidate | `SuspendedSale` | Present: SuspendedSale |
| `sales.SuspendedSaleLines` | B | Child Entity / Owned record (provisional) | `SuspendedSaleLine` | Present: SuspendedSaleLine |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `CashDrawerTransaction` | Present: CashDrawerTransaction |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `SalesInvoice` | Present: SalesInvoice |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | Child Entity / Owned record (provisional) | `SalesInvoiceLine` | Present: SalesInvoiceLine |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `SalesInvoiceDiscount` | Present: SalesInvoiceDiscount |
| `sales.SalesInvoiceDiscountLineAllocations` | B authoritative; C immutable synchronized history | Child Entity / Owned record (provisional) | `SalesInvoiceDiscountLineAllocation` | Present: SalesInvoiceDiscountLineAllocation |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.InvoiceCancellationDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalesReturns` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `SalesReturn` | Present: SalesReturn |
| `sales.SalesReturnLines` | Same as parent | Child Entity / Owned record (provisional) | `SalesReturnLine` | Present: SalesReturnLine |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalesReturnExceptionDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.InvoiceSequences` | B authoritative | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | Child Entity / Owned record (provisional) | `SalePaymentAllocation` | Present: SalePaymentAllocation |
| `sales.InvoicePrintRecords` | B | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentProviders` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentProviderAccounts` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentProviderConfigurations` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentMethods` | C; B approved configuration projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | Domain Entity / Aggregate candidate | `PaymentTransaction` | Present: PaymentTransaction |
| `payments.PaymentAttempts` | C for online provider attempts | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentProviderEvents` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `payments.RefundExecutions` | B | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `payments.RefundLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.RefundTenderAllocations` | Same authority as Refunds | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.RefundAttempts` | Excluded from first release; reserved proposal only | Child Entity / Owned record (provisional) | — | Excluded / deferred by approved inventory note |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.RefundMethodExceptionDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentReconciliations` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `payments.PaymentReconciliationLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.Carts` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.CartLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.Orders` | C authoritative; assigned B operational projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderLines` | C authoritative; assigned B projection | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderStatusHistory` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `online.DeliveryCities` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.DeliveryAreas` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.DeliveryFeeRules` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.FreeDeliveryRules` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.StorePolicies` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderCancellationRequests` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderCancellationDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderCancellationDecisionLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.OrderNotifications` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `online.NotificationDeliveryAttempts` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.FulfillmentExceptionDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickingSessions` | B | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickingLines` | B | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickingLineScans` | B | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.DeliveryShiftCoordinators` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.FailedDeliveryReturnLines` | Same as parent | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.PickupRetentionPolicies` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickupNonCollectionCases` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.PickupNonCollectionDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.DeliveryDisputes` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `fulfillment.DeliveryDisputeDecisions` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.Customers` | C authoritative; B restricted local projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.CustomerPhoneVerifications` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.CustomerDuplicateResolutions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.LoyaltyProgramRules` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.LoyaltyPointLots` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.LoyaltyPointLotAllocations` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.CustomerComplaints` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.ComplaintActions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `crm.ComplaintAssignments` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.ExpenseCategories` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.ExpenseRequests` | B request origin; C approval authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.ExpenseRequestDocuments` | B source metadata; C synchronized reference projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `operations.ExpenseApprovals` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.PayrollTrackingRecords` | C | Domain Entity / Aggregate candidate | — | Excluded / deferred by approved inventory note |
| `operations.CashDeposits` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `operations.CashDepositLines` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintainableAssets` | C master; B local reference | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintenanceAssignments` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `maintenance.MaintenanceRequestEvents` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertDefinitions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertRecipients` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertDeliveries` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertAcknowledgements` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `alerts.AlertActions` | C | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `audit.AuditEntries` | C and B local | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `audit.AuditChangeDetails` | C and B local | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `audit.SecurityEvents` | C; B security events synchronized | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `audit.SecurityEventReviews` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `reporting.ReportRunRecords` | C, optional | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `sync.OutboxMessages` | C+B | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `sync.InboxMessages` | C+B | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `sync.ProcessedOperations` | C+B | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `sync.BranchCommands` | C only | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `sync.SyncCheckpoints` | C+B | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `procurement.SupplierPaymentAllocations` | C | Child Entity / Owned record (provisional) | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `org.BranchAccessSnapshotDevices` | B | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `org.BranchEmployeeSessions` | B | Domain Entity / Aggregate candidate | — | Unmapped candidate — requires explicit aggregate/child decision and implementation |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |

## 5. Phase 8 findings and implementation gate

1. **Coverage gap is material.** The current code does not yet represent the breadth of approved business modules. The missing candidates must be grouped by aggregate and module, not implemented as one class per table.
2. **Central/Branch ownership must remain split.** Central-owned aggregates and Branch operational aggregates must be separate concrete models even where they share GUID correlations or similarly named projections. Cross-database references are not Domain navigations or SQL FKs.
3. **Existing entities must be reviewed for aggregate correctness.** Current child classes must remain controlled by aggregate roots; repositories are only for Aggregate Roots; collections remain read-only; invariants and state transitions belong in Domain. No CQRS/MediatR, universal repositories, or shared business aggregates.
4. **Phase 7 exception remains visible.** Where a model depends on unaudited physical columns, constraints, or relation details, record Pending verification. Do not claim schema approval, Offline readiness, or complete physical parity.
5. **No EF Core work.** This report does not authorize EF Core configurations, DbContexts, production DDL or migrations. Phase 9 and 10 remain blocked.

## 6. Closure decision

**Phase 8 is not closed.** The assessment and inventory crosswalk are recorded, but the uncovered business aggregate candidates have not yet been implemented and tested. It would be inaccurate to call the phase complete or move to EF Core.

The next implementation batch must be organized by bounded aggregates in the existing Central/Branch module structure, with exact source sections, invariants, factories/state transitions, child ownership, and Domain unit tests. Only after every active inventory row has an explained disposition and every required aggregate is implemented/tested can Phase 8 be marked complete.

## 7. Evidence limitations

- This crosswalk uses TD-13 table names/placement/purpose and the current repository source tree. It does not certify the 226-table physical field audit, exact FK/index/check contracts, or Central/Branch owner approval.
- Name matching is deliberately not treated as semantic equivalence.
- Provisional child/association/value-object/projection classifications must be finalized against TD-14 and TD-15–TD-23 module-specific contracts during implementation.
