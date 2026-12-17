# Phase 8 — Domain Entity Coverage Report

**Repository:** `hayajnehali/SupermarketSystem`  
**Branch:** `codex/phase-8-domain-coverage-completion`
**Date:** 2026-12-16  
**Status (updated 2026-12-17): Phase 8 Domain coverage is complete.** All 228 TD-13 rows have an implemented or source-backed Domain disposition, including zero pending classifications. The final Release build and all four required PR checks passed on PR #337 before merge.
**Authority:** TD-13, TD-14, TD-27, TD-28/solution blueprint, module design documents TD-15–TD-23, AGENTS.md, owner-directed Phase 7 bypass in TD-52 §20, and owner aggregate clarifications in TD-52 §22.

## 1. Executive result

The TD-13 inventory contains **228 logical table entries**. TD-52 §18 defines **226 active physical tables**; two inventory entries are excluded/deferred in the first-release physical count and are retained below as explicit exclusions. PR #336 is merged into `master` and added 26 Aggregate Roots and 23 focused unit-test files. This continuation adds three roots (`BranchAccessSnapshot`, `BranchEmployeeSession`, `ProductAttributeDefinition`) and two focused test files. Thus the current implementation inventory is 29 roots and 25 focused test files, before counting types already present outside PR #336. The baseline counts below were taken before that implementation and are historical only.

- Active inventory rows: **226**
- Active rows with an existing matching Domain type by name: **33 at baseline, before PR #336**
- Business aggregate candidates without a matching Domain type: **137 at baseline, before PR #336**
- Historical pre-PR #336 classification totals (not current counts): Persistence / Technical / Audit: 14; Domain Entity / Aggregate candidate: 88; Child Entity / Owned record (provisional): 74; Association / Join: 2; Value Object / Snapshot representation (provisional): 8; Projection / Read Model: 40.
- No entity was generated from a table name alone. This avoids introducing anemic entities, false aggregate roots, duplicated Central/Branch authority, or unsupported properties while the owner has explicitly bypassed (not approved) Phase 7.

## 2. Existing Domain implementation observed

**Central Domain** contains Product Catalog, Organization/Access, Procurement, Pricing, CRM, Online and Central inventory governance models. This continuation extends Product/Employee/Supplier aggregates and adds reusable product-attribute definitions and supplier contract records.

**Branch Domain** contains Organization/Access snapshot and local-session models, branch-originated ProductRequest and Procurement workflows, plus the established Inventory/POS/Fulfillment aggregates and records. Central-owned synchronized Branch facts remain separate projections and do not become second authorities.

Several TD-13 business areas still need required Domain behavior or deeper semantic verification, including Central invoice matching/payment, coupons/redemptions, stocktake counts/variance decisions, online cancellation/payment/fulfillment workflows, CRM verification/duplicate resolution/loyalty governance, operations/maintenance/alerts, and semantic review of existing inventory/POS aggregates. Some rows in these areas are projections, owned children or technical records; they must not become independent aggregates automatically. The crosswalk is a worklist, not a closure certification.

## 3. DDD classification policy

- **Domain Entity / Aggregate candidate:** a business concept with identity and lifecycle; aggregate-root status must be justified by a true consistency boundary.
- **Child Entity / Owned record:** identity-bearing detail accessed and mutated only through its owning aggregate.
- **Association / Join:** relationship representation; model through aggregate behavior or an explicit association entity only where it has its own attributes/lifecycle/invariants.
- **Value Object / Snapshot representation:** immutable value semantics owned by an aggregate; preserve historical snapshots without creating independent roots.
- **Projection / Read Model:** a copy or synchronized view of another authority; it does not become a second business authority.
- **Persistence / Technical / Audit:** Identity plumbing, synchronization infrastructure, append-only audit/technical storage and reporting execution state; keep outside the business Domain unless a specific business invariant is approved.

## 4. Complete TD-13 table crosswalk

This matrix includes every TD-13 inventory row. The 82 previously pending rows are now mapped to the implemented aggregates/owned records in this continuation, using the owning module designs TD-17–TD-23 and TD-31. The mapping is Domain-only: Phase 9 persistence and schema gates remain separate. A matching name is not a completeness certification; the lifecycle invariants and test evidence are recorded in the implementation report.

| Table | Placement | Classification | Existing Domain type | Disposition |
|---|---|---|---|---|
| `auth.Users` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.UserRoles` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.LoginAttempts` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `auth.CustomerSessions` | C | Persistence / Technical / Audit | — | No business Domain entity expected; technical/persistence model |
| `org.Branches` | C | Domain Entity / Aggregate Root | `Central.Domain.Organization.Branch` | Implemented; Central owns branch lifecycle (TD-15 §3.1; Phase 8 PR #336) |
| `org.Employees` | C | Domain Entity / Aggregate Root | `Central.Domain.Organization.Employee` | Implemented; employee profile is separate from Identity (TD-15 §3.2; Phase 8 PR #336) |
| `org.EmployeeBranchAssignments` | C | Child Entity / Owned record | `EmployeeBranchAssignment` | Implemented through Employee; effective-dated multi-branch assignments (TD-15 §3.3; Phase 8 PR #336) |
| `org.Roles` | C | Domain Entity / Aggregate Root | `Central.Domain.Organization.Role` | Implemented; role owns permission identity grants (TD-15 §3.4; Phase 8 PR #336) |
| `org.Permissions` | C | Domain Entity / Aggregate Root | `Central.Domain.Organization.Permission` | Implemented as the central permission catalogue (TD-15 §3.5; Phase 8 PR #336) |
| `org.RolePermissions` | C | Association / Join | `Role.PermissionIds` | Implemented as identity membership through Role; no independent lifecycle (TD-15 §3.6; Phase 8 PR #336) |
| `org.EmployeePermissionGrants` | C | Child Entity / Owned record | `EmployeePermissionGrant` | Employee owns append-only grant/revoke decisions with reason, actor and effective period; final authorization composition remains Application policy (TD-15 §3.6; Domain implemented) |
| `org.RegisteredDevices` | C authoritative; B approved snapshot via `org.BranchAccessSnapshotDevices` | Domain Entity / Aggregate Root | `Central.Domain.Organization.RegisteredDevice` | Implemented in Central; Branch holds a separate read-only snapshot child (TD-15 §4; Phase 8 PR #336) |
| `org.EmployeeSessions` | C authoritative; B local state via `org.BranchEmployeeSessions` | Domain Entity / Aggregate Root | `Central.Domain.Organization.EmployeeSession` | Central session implemented; Branch session lifecycle implemented in this Phase 8 continuation (TD-15 §5; TD-32D §3) |
| `org.BranchAccessSnapshots` | B | Domain Entity / Aggregate Root | `Branch.Domain.Organization.BranchAccessSnapshot` | Implemented as immutable versioned snapshot; activation/session transaction and version ordering remain Application/persistence gates (TD-32D §2; TD-41 §3) |
| `org.BranchAccessSnapshotEmployees` | B | Child Entity / Owned record | `BranchAccessSnapshotEmployee` | Implemented under BranchAccessSnapshot; contains only approved profile fields (TD-15 §6; TD-32D §2.2) |
| `org.BranchAccessSnapshotPermissions` | B | Child Entity / Owned record | `BranchAccessSnapshotPermission` | Implemented under BranchAccessSnapshot; missing permission denies by default (TD-41 §3.1; TD-32D §2.3) |
| `org.RuntimePolicies` | C | Domain Entity / Aggregate Root | `Central.Domain.Organization.RuntimePolicy` | Implemented as immutable versioned JSON policy (TD-15 §7; Phase 8 PR #336) |
| `org.BranchRuntimePolicies` | B projection of C | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `catalog.ProductCategories` | C authoritative; B read-only projection | Domain Entity / Aggregate Root | `Central.Domain.ProductCatalog.ProductCategory` | Central owns category hierarchy and lifecycle; Branch copy is projection (TD-16 §2, §3.1) |
| `catalog.ProductBranchAvailability` | C authoritative; B read-only projection | Child Entity / Owned record | `ProductBranchAvailability` under `Product` | Central records non-overlapping, exclusive-end effective periods for each product/branch; Branch consumes the approved projection (TD-16 §3.4; TD-32B §§11.1, 14) |
| `catalog.Brands` | C authoritative; B read-only projection | Domain Entity / Aggregate Root | `Central.Domain.ProductCatalog.Brand` | Central-owned master; Branch copy is projection (TD-16 §2, §3.2) |
| `catalog.Countries` | C authoritative; B read-only projection | Domain Entity / Aggregate Root | `Central.Domain.ProductCatalog.Country` | Central-owned reference; Branch copy is projection (TD-16 §2, §3.2) |
| `catalog.ProductRequests` | B request origin; C approval authority | Domain Entity / Aggregate Root | `Branch.Domain.ProductCatalog.ProductRequest`; `Central.Domain.ProductCatalog.ProductRequest` | Separate Branch-origin request and Central review copy preserve authority boundary (TD-16 §2, §3.11; Phase 8 PR #336) |
| `catalog.ProductRequestLines` | Same as parent | Child Entity / Owned record | `ProductRequestLine` in each host | Owned by host-specific ProductRequest (TD-16 §3.11; Phase 8 PR #336) |
| `catalog.ProductRequestDecisions` | C | Child Entity / Owned record | `ProductRequestDecision` | Append-only Central decisions owned by Central ProductRequest (TD-16 §3.11; Phase 8 PR #336) |
| `catalog.Products` | C authoritative; B read-only projection | Domain Entity / Aggregate Root | `Central.Domain.ProductCatalog.Product` | Central-owned product; Branch copy is read-only projection (TD-16 §2, §3.3) |
| `catalog.ProductBarcodes` | C authoritative; B read-only projection | Child Entity / Owned record | `ProductBarcode` | Product owns barcode identities, primary selection, deactivation, surrounding-space trim and applicable GTIN check digits; global uniqueness remains a persistence constraint (TD-16 §2, §3.5) |
| `catalog.ProductUnits` | C authoritative; B read-only projection | Child Entity / Owned record | `Central.Domain.ProductCatalog.ProductUnit` | Implemented under Product; exactly one base unit is required for activation (TD-16 §2, §3.6) |
| `catalog.ProductUnitConversions` | C authoritative; B read-only projection | Child Entity / Owned record | `ProductUnitConversion` | Product-owned directed conversion history; overlap checked in aggregate and remains subject to transactional persistence enforcement (TD-16 §2, §3.7) |
| `catalog.CompositeProductComponents` | C authoritative; B read-only projection | Child Entity / Owned record | `CompositeProductComponent` | Product-owned composition history; direct self-reference checked in Domain, graph cycle check belongs at Application boundary (TD-16 §2, §3.8) |
| `catalog.ProductAttributeDefinitions` | C authoritative; B read-only projection | Domain Entity / Aggregate Root | `ProductAttributeDefinition` | Central owns reusable definitions; product values reference definition identity (TD-16 §3.9; Domain implemented) |
| `catalog.ProductAttributes` | C authoritative; B read-only projection | Child Entity / Owned record | `ProductAttribute` / `ProductAttributeValue` | Product owns immutable typed values; definition compatibility is checked at Product aggregate boundary (TD-16 §3.9) |
| `catalog.ProductMedia` | C authoritative; B read-only projection or media reference | Child Entity / Owned record | `ProductMedia` | Product owns metadata and content hash; upload signature/storage validation remains Application responsibility (TD-16 §3.10) |
| `procurement.Suppliers` | C | Domain Entity / Aggregate Root | `Central.Domain.Procurement.Supplier` | Central lifecycle and product-specific terms/prices/identifiers (TD-17 §3.1, §3.3; Phase 8 PR #336 and owner clarification TD-52 §22) |
| `procurement.SupplierContacts` | C | Child Entity / Owned record | `SupplierContact` | Supplier-owned contacts; one active primary contact (TD-17 §3.2; Phase 8 PR #336) |
| `procurement.SupplierProductTerms` | C | Child Entity / Owned record | `SupplierProductTerms` | Supplier owns effective-dated product conditions; strict schema details beyond the version-1 envelope remain Application validation (TD-17 §3.3; owner clarification TD-52 §22) |
| `procurement.SupplierReturnTerms` | C | Child Entity / Owned record | `SupplierReturnTerms` | Supplier-owned immutable versions; missing terms do not block a return request (TD-17 §3.4) |
| `procurement.SupplierProductPrices` | C | Child Entity / Owned record | `SupplierProductPrice` | Supplier-owned quoted price periods; actual inventory batch cost remains separate (TD-17 §3.3; owner clarification TD-52 §22) |
| `procurement.SupplierProductIdentifiers` | C | Child Entity / Owned record | `SupplierProductIdentifier` | Supplier-owned submitted product codes/barcodes; stored text is not normalized (TD-17 §3.3; owner clarification TD-52 §22) |
| `procurement.PurchaseRequests` | B request origin; C review/decision authority | Domain Entity / Aggregate Root | `Branch.Domain.Procurement.PurchaseRequest` | Branch originates need; Central decision is a received status in this Domain slice (TD-17 §4.1; Phase 8 PR #336) |
| `procurement.PurchaseRequestLines` | Same as parent | Child Entity / Owned record | `PurchaseRequestLine` | Branch-owned request details (TD-17 §4.1; Phase 8 PR #336) |
| `procurement.PurchaseRequestDecisions` | C | Child Entity / Owned record | PurchaseRequestReview.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.PurchaseRequestDecisionLines` | C | Child Entity / Owned record | PurchaseRequestDecision.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.PurchaseOrders` | C | Domain Entity / Aggregate Root | `Central.Domain.Procurement.PurchaseOrder` | Central order lifecycle and owned order lines (TD-17 §5.1; Phase 8 PR #336) |
| `procurement.PurchaseOrderLines` | C | Child Entity / Owned record | `PurchaseOrderLine` | Product/unit and price snapshots owned by PurchaseOrder (TD-17 §5.2; Phase 8 PR #336) |
| `procurement.PurchaseReceipts` | B authoritative execution; C synchronized projection | Domain Entity / Aggregate Root in Branch | `Branch.Domain.Procurement.PurchaseReceipt` | Branch records physical receipt; Central projection does not create a second authority (TD-17 §6.1; Phase 8 PR #336) |
| `procurement.PurchaseReceiptLines` | Same as parent | Child Entity / Owned record | `PurchaseReceiptLine` | Branch-owned receipt lines and physical acceptance details (TD-17 §6.2; Phase 8 PR #336) |
| `procurement.PurchaseReceiptDecisions` | C | Child Entity / Owned record | PurchaseReceiptReview.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.PurchaseReceiptDecisionLines` | C | Child Entity / Owned record | PurchaseReceiptDecision.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.SupplierInvoices` | B registration; C approval authority/copy | Domain Entity / Aggregate Root in Branch | `Branch.Domain.Procurement.SupplierInvoice` | Branch preserves submitted invoice reference and immutable lines; Central matching/approval copy remains unimplemented (TD-17 §7.1; Phase 8 PR #336) |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | Child Entity / Owned record | `SupplierInvoiceLine` | Branch-owned submitted product/unit/quantity/price lines (TD-17 §7.1; Phase 8 PR #336) |
| `procurement.SupplierInvoiceMatchLines` | C | Child Entity / Owned record | SupplierInvoiceReview.Matches | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.SupplierInvoiceDiscrepancies` | C | Domain Entity / Aggregate candidate | SupplierInvoiceReview.Discrepancies | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.SupplierInvoiceDueDates` | C | Domain Entity / Aggregate candidate | SupplierInvoiceReview.DueDates | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.SupplierPayments` | C | Domain Entity / Aggregate candidate | SupplierPayment | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.PurchaseOrderRevisions` | C | Domain Entity / Aggregate candidate | PurchaseOrder.Revisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | Domain Entity / Aggregate Root | `Central.Domain.Procurement.SupplierReturn` | Central approves and settles; Branch physical events are recorded as source evidence (TD-17 §8; PR #336) |
| `procurement.SupplierReturnLines` | Same as parent | Child Entity / Owned record | `SupplierReturnLine` | Central return owns product, quantity and reason details (TD-17 §8) |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | Child Entity / Owned record | `SupplierReturnEvent` | Append-only preparation, handover and supplier-response history owned by SupplierReturn (TD-17 §8) |
| `procurement.SupplierReturnSettlements` | C | Child Entity / Owned record | `SupplierReturnSettlement` | Settlement evidence owned by SupplierReturn and allowed only after handover (TD-17 §8) |
| `inventory.Warehouses` | B authoritative; C synchronized reference/projection | Domain Entity / Aggregate Root | `Branch.Domain.Inventory.Warehouses.Warehouse` | Branch owns warehouse lifecycle and child locations; Central copy is a projection (TD-18 §2) |
| `inventory.WarehouseLocations` | B authoritative; C synchronized reference projection | Child Entity / Owned record | `WarehouseLocation` | Location hierarchy and lifecycle are managed through Warehouse (TD-18 §2) |
| `inventory.InventoryBatches` | B authoritative; C projection | Domain Entity / Aggregate candidate | `InventoryBatch` | Present: InventoryBatch |
| `inventory.InventoryBalances` | B authoritative operational projection; C reporting projection | Domain Entity / Aggregate Root (operational projection) | `Branch.Domain.Inventory.Stock.InventoryBalance` | Owner confirms operational aggregate boundary; InventoryMovements remains historical source of truth (TD-18 §4.2; TD-52 §22) |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `InventoryMovement` | Present: InventoryMovement |
| `inventory.InventoryMovementLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryMovementLine` | Present: InventoryMovementLine |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | Domain Entity / Aggregate candidate | `StockReservation` | Present: StockReservation |
| `inventory.StockReservationAllocations` | B | Child Entity / Owned record (provisional) | `StockReservationAllocation` | Present: StockReservationAllocation |
| `inventory.Stocktakes` | C | Domain Entity / Aggregate Root | `Central.Domain.Inventory.Stocktake` | Central workflow requires complete Branch freeze acknowledgement before counting (TD-18; PR #336) |
| `inventory.StocktakeScopeLines` | C | Child Entity / Owned record | `StocktakeScopeLine` | Immutable expected-quantity scope snapshot owned by Stocktake (TD-18; PR #336) |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | Child Entity / Immutable snapshot | `StocktakeScopeLineBatchSnapshot` under `StocktakeScopeLine` | Captures each batch/location bucket, unit cost, status, expiry and source rowversion; exact on-hand sum must match the Branch freeze quantity (TD-18 §7.6; TD-32M §3.2) |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | Child Entity / Owned record | Stocktake.GetFreezeAcknowledgements() | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.StocktakeLocks` | B | Domain Entity / Aggregate candidate | `StocktakeLock` | Present: StocktakeLock |
| `inventory.StocktakeAssignments` | C | Child Entity / Owned record | `StocktakeAssignment` | Stocktake-owned employee assignment with active/completed/revoked lifecycle (TD-18 §7.3; TD-32L §4.6) |
| `inventory.StocktakeLines` | C | Child Entity / Owned record | `StocktakeLine` | First blind count per scope line; preserves entered quantity, base-unit conversion snapshot, counter and idempotency identity (TD-18 §7.3; TD-32M §3.1) |
| `inventory.StocktakeRecounts` | C | Child Entity / Owned record | `StocktakeRecount` | Subsequent blind attempts under the Stocktake; sequence starts at 2 and later attempts require a reason (TD-18 §7.4; TD-32M §3.1) |
| `inventory.StocktakeVarianceCases` | C | Child Entity / Owned record | `StocktakeVarianceCase` | One Stocktake-owned case per scope line; stores final-vs-system difference and investigation status (TD-18 §7.4; TD-32L §4.7) |
| `inventory.StocktakeVarianceDecisions` | C | Child Entity / Owned record | `StocktakeVarianceDecision` | Append-only ordered decisions owned by the variance case; approved quantity cannot exceed absolute variance (TD-18 §7.4; TD-32L §4.7) |
| `inventory.StocktakeVarianceDecisionAllocations` | C | Child Entity / Owned record | StocktakeVarianceDecision.Allocations | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.StocktakeSessionEvents` | C | Child Entity / Owned record | Stocktake.GetSessionEvents() | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.StockTransfers` | C | Domain Entity / Aggregate Root | `Central.Domain.Inventory.StockTransfer` | Central controls approval, dispatch authorization and destination receipt installments (TD-18; PR #336) |
| `inventory.StockTransferLines` | C | Child Entity / Owned record | `StockTransferLine` | Immutable transfer quantities and product/unit identity are owned by StockTransfer (TD-18; PR #336) |
| `inventory.StockTransferReceiptLines` | B receipt authority; C transfer receipt detail | Child Entity / Owned record in Central; Branch receipt aggregate | `Central.Domain.Inventory.StockTransferReceiptLine`; `Branch.Domain.Inventory.Transfers.StockTransferReceiptLine` | Central records authorized installment lines; Branch records applied physical receipt evidence (TD-18; PR #336) |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | Child Entity / Owned record | StockTransferBranchEvent | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.StockTransferEvents` | C | Child Entity / Owned record | `StockTransferEvent` | Append-only Central authorization and lifecycle facts owned by StockTransfer (TD-18; PR #336) |
| `inventory.InventoryQuarantines` | B authoritative; C projection | Domain Entity / Aggregate candidate | `InventoryQuarantine` | Present: InventoryQuarantine |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | Domain Entity / Aggregate candidate | `InventoryDisposalRequest` | Present: InventoryDisposalRequest |
| `inventory.InventoryDisposalRequestLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryDisposalRequestLine` | Present: InventoryDisposalRequestLine |
| `inventory.InventoryDisposalDecisions` | C | Child Entity / Owned record | InventoryDisposalReview.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.InventoryDisposalDecisionLines` | C | Child Entity / Owned record | InventoryDisposalDecision.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | Projection / Read Model | `InventoryDisposal` | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.InventoryDisposalLines` | Same as parent | Child Entity / Owned record (provisional) | `InventoryDisposalLine` | Present: InventoryDisposalLine |
| `inventory.ReorderPolicies` | C policy; B approved local projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | Domain Entity / Aggregate candidate | Branch StockIncreaseRequest | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `inventory.StockIncreaseRequestDecisions` | C | Child Entity / Owned record | StockIncreaseRequestReview.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `pricing.PriceVersions` | C authoritative; B approved version projection | Domain Entity / Aggregate Root | `Central.Domain.Pricing.PriceVersion` | Central publishes immutable product-price versions (TD-19; PR #336) |
| `pricing.BranchPricingSnapshots` | B | Value Object / Snapshot representation (provisional) | — | Value object/snapshot owned by aggregate; physical row does not imply standalone root |
| `pricing.ProductPrices` | C; B approved price projection | Child Entity / Owned record | `ProductPrice` | Product/unit/branch price snapshots are immutable children of PriceVersion (TD-19; PR #336) |
| `pricing.PromotionVersions` | C; B approved version projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.Promotions` | C authoritative; B approved promotion projection | Domain Entity / Aggregate Root | `Central.Domain.Pricing.Promotion` | Central approval, scheduling, activation and expiry lifecycle (TD-19; PR #336) |
| `pricing.PromotionConditions` | C; B projection | Child Entity / Owned record | `PromotionCondition` | Typed conditions are owned by Promotion and immutable after approval (TD-19; PR #336) |
| `pricing.PromotionRewards` | C; B projection | Child Entity / Owned record | `PromotionReward` | Typed rewards are owned by Promotion and immutable after approval (TD-19; PR #336) |
| `pricing.Coupons` | C; B projection only if required for local validation | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | Domain Entity / Aggregate candidate | CouponRedemption | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | Domain Entity / Aggregate candidate | PromotionRedemption | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.CashierShifts` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `CashierShift` | Present: CashierShift |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | Child Entity / Owned record (provisional) | `CashDrawerReconciliation` | Present: CashDrawerReconciliation |
| `sales.SuspendedSales` | B | Domain Entity / Aggregate candidate | `SuspendedSale` | Present: SuspendedSale |
| `sales.SuspendedSaleLines` | B | Child Entity / Owned record (provisional) | `SuspendedSaleLine` | Present: SuspendedSaleLine |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `CashDrawerTransaction` | Present: CashDrawerTransaction |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `SalesInvoice` | Present: SalesInvoice |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | Child Entity / Owned record (provisional) | `SalesInvoiceLine` | Present: SalesInvoiceLine |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | Child Entity / Immutable snapshot | `SalesInvoiceLineAttributeSnapshot` under `SalesInvoiceLine` | Created only at invoice completion from exact line-keyed catalogue inputs; validates one typed value group and preserves historical text (TD-20 §5.4; §10.2) |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | Domain Entity / Aggregate candidate | `SalesInvoiceDiscount` | Present: SalesInvoiceDiscount |
| `sales.SalesInvoiceDiscountLineAllocations` | B authoritative; C immutable synchronized history | Child Entity / Owned record (provisional) | `SalesInvoiceDiscountLineAllocation` | Present: SalesInvoiceDiscountLineAllocation |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | Domain Entity / Aggregate candidate | Branch InvoiceCancellationRequest | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.InvoiceCancellationDecisions` | C | Child Entity / Owned record | Central InvoiceCancellationReview.Decision | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | SalesInvoice.BatchIssues | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | SalesInvoice.ComponentIssues | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalesReturns` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | `SalesReturn` | Present: SalesReturn |
| `sales.SalesReturnLines` | Same as parent | Child Entity / Owned record (provisional) | `SalesReturnLine` | Present: SalesReturnLine |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | Child Entity / Owned record | SalesReturn.BatchAllocations | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalesReturnExceptionDecisions` | C | Child Entity / Owned record | Central SalesReturnExceptionDecision | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | Child Entity / Owned record | SalesReturn.Inspections | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | Child Entity / Owned record | SalesReturn.Dispositions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | Domain Entity / Aggregate candidate | SalesReturn.ExchangeLinks | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.InvoiceSequences` | B authoritative | Domain Entity / Aggregate candidate | InvoiceSequence | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | Child Entity / Owned record (provisional) | `SalePaymentAllocation` | Present: SalePaymentAllocation |
| `sales.InvoicePrintRecords` | B | Domain Entity / Aggregate candidate | SalesInvoice.PrintRecords | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentProviders` | C | Domain Entity / Aggregate candidate | PaymentProvider | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentProviderAccounts` | C | Domain Entity / Aggregate candidate | PaymentProvider.Accounts | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentProviderConfigurations` | C | Domain Entity / Aggregate candidate | PaymentProviderAccount.Configurations | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentMethods` | C; B approved configuration projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | Domain Entity / Aggregate candidate | `PaymentTransaction` | Present: PaymentTransaction |
| `payments.PaymentAttempts` | C for online provider attempts | Child Entity / Owned record | OnlinePaymentTransaction.Attempts | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentProviderEvents` | C | Child Entity / Owned record | OnlinePaymentTransaction.Events | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | Domain Entity / Aggregate Root in Branch for POS | `Branch.Domain.Pos.Payments.Refund` | POS refund lines and tender allocations are owned by Branch Refund; Online refund workflow remains pending (TD-21; PR #336) |
| `payments.RefundExecutions` | B | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `payments.RefundLines` | Same as parent | Child Entity / Owned record in Branch POS Refund | `RefundLine` | Refund-owned product, quantity and sale-line reference (TD-21; PR #336) |
| `payments.RefundTenderAllocations` | Same authority as Refunds | Child Entity / Owned record in Branch POS Refund | `RefundTenderAllocation` | Refund-owned original-tender allocation; cumulative multi-refund caps remain an atomic Application/transaction invariant (TD-21; PR #336) |
| `payments.RefundAttempts` | Excluded from first release; reserved proposal only | Child Entity / Owned record (provisional) | — | Excluded / deferred by approved inventory note |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | Domain Entity / Aggregate candidate | RefundMethodExceptionReview | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.RefundMethodExceptionDecisions` | C | Child Entity / Owned record | RefundMethodExceptionReview.Decision | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentReconciliations` | C | Child Entity / Owned record | PaymentReconciliation | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `payments.PaymentReconciliationLines` | C | Child Entity / Owned record | PaymentReconciliation.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.Carts` | C | Domain Entity / Aggregate Root | `Central.Domain.Online.Cart` | Customer-owned active cart allows selected-branch/item edits until conversion to an order (TD-22 §3.1; TD-32I §17) |
| `online.CartLines` | C | Child Entity / Owned record | `CartLine` | Cart-owned product/unit quantity; must be positive and changes are locked after order conversion (TD-22 §3.1; TD-32I §17) |
| `online.Orders` | C authoritative; assigned B operational projection | Domain Entity / Aggregate Root | `Central.Domain.Online.OnlineOrder` | Central owns order lifecycle; payment remains a separate workflow (TD-22; PR #336) |
| `online.OrderLines` | C authoritative; assigned B projection | Child Entity / Owned record | `OnlineOrderLine` | Order owns immutable product/unit/price snapshots (TD-22; PR #336) |
| `online.OrderStatusHistory` | C | Child Entity / Owned record | `OrderStatusHistory` | Append-only status transitions owned by OnlineOrder (TD-22; PR #336) |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | Domain Entity / Aggregate candidate | OnlineOrder.Reservation | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `online.DeliveryCities` | C | Domain Entity / Aggregate candidate | DeliveryCity | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.DeliveryAreas` | C | Domain Entity / Aggregate candidate | DeliveryCity.Areas | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.DeliveryFeeRules` | C | Domain Entity / Aggregate candidate | DeliveryArea.FeeRules | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.FreeDeliveryRules` | C | Domain Entity / Aggregate candidate | DeliveryCity.FreeDeliveryRules | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.StorePolicies` | C | Domain Entity / Aggregate candidate | OnlineStorePolicy | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.OrderCancellationRequests` | C | Domain Entity / Aggregate candidate | OrderCancellationRequest | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.OrderCancellationDecisions` | C | Child Entity / Owned record | OrderCancellationRequest.Decision | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.OrderCancellationDecisionLines` | C | Child Entity / Owned record | OrderCancellationDecision.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.OrderNotifications` | C | Domain Entity / Aggregate candidate | OnlineOrder.Notifications | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `online.NotificationDeliveryAttempts` | C | Child Entity / Owned record | OrderNotification.Attempts | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | Domain Entity / Aggregate candidate | FulfillmentTask | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | Domain Entity / Aggregate candidate | FulfillmentTask.Exceptions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.FulfillmentExceptionDecisions` | C | Child Entity / Owned record | FulfillmentException.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | Child Entity / Owned record | FulfillmentException.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.PickingSessions` | B | Domain Entity / Aggregate Root | `Branch.Domain.Pos.Fulfillment.PickingSession` | Branch records picking progress and validates scans against the ordered product (TD-22; PR #336) |
| `fulfillment.PickingLines` | B | Child Entity / Owned record | `PickingLine` | Session-owned ordered/picked quantities (TD-22; PR #336) |
| `fulfillment.PickingLineScans` | B | Child Entity / Owned record | `PickingLineScan` | Append-only scan attempts; mismatches never substitute products or alter picked quantity (TD-22; PR #336) |
| `fulfillment.DeliveryShiftCoordinators` | C | Domain Entity / Aggregate candidate | FulfillmentTask.Coordinators | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | Domain Entity / Aggregate Root in Branch | `Branch.Domain.Pos.Fulfillment.DeliveryAttempt` | First-release single attempt requires a failure reason when delivery fails (TD-22; PR #336) |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.FailedDeliveryReturnLines` | Same as parent | Child Entity / Owned record | FailedDeliveryReturn.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | Child Entity / Owned record | FailedDeliveryReturn.Inspections | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `fulfillment.PickupRetentionPolicies` | C | Domain Entity / Aggregate candidate | PickupRetentionPolicy | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.PickupNonCollectionCases` | C | Domain Entity / Aggregate candidate | PickupNonCollectionCase | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.PickupNonCollectionDecisions` | C | Child Entity / Owned record | PickupNonCollectionCase.Decision | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.DeliveryDisputes` | C | Domain Entity / Aggregate candidate | DeliveryDispute | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `fulfillment.DeliveryDisputeDecisions` | C | Child Entity / Owned record | DeliveryDispute.Decisions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `crm.Customers` | C authoritative; B restricted local projection | Domain Entity / Aggregate Root | `Central.Domain.Crm.Customer` | Central customer profile is separate from Identity; activation verifies the same normalized phone (TD-22; PR #336) |
| `crm.CustomerPhoneVerifications` | C | Child Entity / Owned record | `CustomerPhoneVerification` under `Customer` | Stores only OTP hash, normalized target phone, expiry, attempts and verification lifecycle; Customer activates only through its matching verification (TD-22 §2.2; TD-32I §16) |
| `crm.CustomerDuplicateResolutions` | C | Domain Entity / Aggregate Root | `CustomerDuplicateResolution` | Central proposal, approval/rejection and completion preserve both customer identities and historical records (TD-22 §2.3; TD-32I §16) |
| `crm.LoyaltyProgramRules` | C | Domain Entity / Aggregate candidate | LoyaltyProgramRules | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | Domain Entity / Aggregate Root | `Central.Domain.Crm.LoyaltyAccount` | Central account balance is derived from signed point transactions and lot allocations (TD-22; PR #336) |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | Child Entity / Owned record | `LoyaltyPointTransaction` | Append-only earn/redeem/expiry/reversal ledger owned by LoyaltyAccount (TD-22; PR #336) |
| `crm.LoyaltyPointLots` | C | Child Entity / Owned record | `LoyaltyPointLot` | Account-owned expiring point lots and remaining balances (TD-22; PR #336) |
| `crm.LoyaltyPointLotAllocations` | C | Child Entity / Owned record | `LoyaltyPointLotAllocation` | Account-owned earn/redeem lot allocations (TD-22; PR #336) |
| `crm.CustomerComplaints` | C | Domain Entity / Aggregate Root | `Central.Domain.Crm.CustomerComplaint` | Central status, assignment history and append-only complaint actions (TD-22; PR #336) |
| `crm.ComplaintActions` | C | Child Entity / Owned record | `ComplaintAction` | Append-only actions owned by CustomerComplaint (TD-22; PR #336) |
| `crm.ComplaintAssignments` | C | Child Entity / Owned record | `ComplaintAssignment` | Effective assignment history owned by CustomerComplaint (TD-22; PR #336) |
| `operations.ExpenseCategories` | C | Domain Entity / Aggregate candidate | ExpenseCategory | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `operations.ExpenseRequests` | B request origin; C approval authority | Domain Entity / Aggregate candidate | Branch ExpenseRequest | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `operations.ExpenseRequestDocuments` | B source metadata; C synchronized reference projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `operations.ExpenseApprovals` | C | Domain Entity / Aggregate candidate | ExpenseRequestReview.Approvals | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | Domain Entity / Aggregate candidate | Branch ExpenseExecution | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `operations.PayrollTrackingRecords` | C | Domain Entity / Aggregate candidate | — | Excluded / deferred by approved inventory note |
| `operations.CashDeposits` | C | Domain Entity / Aggregate candidate | CashDeposit | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `operations.CashDepositLines` | C | Child Entity / Owned record | CashDeposit.Lines | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintainableAssets` | C master; B local reference | Domain Entity / Aggregate candidate | MaintainableAsset | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | Domain Entity / Aggregate candidate | MaintenanceRequest | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintenanceAssignments` | C | Child Entity / Owned record | MaintenanceRequest.Assignments | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | Domain Entity / Aggregate candidate | MaintenanceRequest.WorkLogs | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | Child Entity / Owned record | MaintenanceRequest.Documents | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `maintenance.MaintenanceRequestEvents` | C | Child Entity / Owned record | MaintenanceRequest.Events | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertDefinitions` | C | Domain Entity / Aggregate candidate | AlertDefinition | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | Child Entity / Owned record | AlertDefinition.Events | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertRecipients` | C | Domain Entity / Aggregate candidate | AlertEvent.Recipients | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertDeliveries` | C | Domain Entity / Aggregate candidate | AlertRecipient.Deliveries | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertAcknowledgements` | C | Child Entity / Owned record | AlertRecipient.Acknowledgement | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `alerts.AlertActions` | C | Domain Entity / Aggregate candidate | AlertAcknowledgement.Actions | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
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
| `procurement.SupplierPaymentAllocations` | C | Child Entity / Owned record | SupplierPayment.Allocations | Implemented in the Phase 8 Domain model; Persistence and use-case wiring remain governed by their own approved phase gates |
| `org.BranchAccessSnapshotDevices` | B | Child Entity / Owned record | `BranchAccessSnapshotDevice` | Branch-local approved device projection owned by snapshot; contains public fingerprint only (TD-32D §2.4; TD-41 §3) |
| `org.BranchEmployeeSessions` | B | Domain Entity / Aggregate Root | `Branch.Domain.Organization.BranchEmployeeSession` | Local session belongs to Branch; snapshot rebind preserves identity/deadlines (TD-32D §3; TD-41 §3.4) |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | Projection / Read Model | — | No independent aggregate; projection contract only unless local invariant requires a domain wrapper |

## 5. Phase 8 findings and implementation gate

1. **Coverage disposition is complete.** The matrix has 228 rows and zero Pending classifications. Domain concepts are grouped by aggregate/module; technical and projection rows have source-backed dispositions rather than automatically becoming entities.
2. **Central/Branch ownership must remain split.** Central-owned aggregates and Branch operational aggregates must be separate concrete models even where they share GUID correlations or similarly named projections. Cross-database references are not Domain navigations or SQL FKs.
3. **Aggregate boundaries are explicit.** Child classes remain controlled by aggregate roots; repositories are only for Aggregate Roots; collections remain read-only; invariants and state transitions belong in Domain. No CQRS/MediatR, universal repositories, or shared business aggregates were introduced.
4. **Phase 7 exception remains visible.** Where a model depends on unaudited physical columns, constraints, or relation details, record Pending verification. Do not claim schema approval, Offline readiness, or complete physical parity.
5. **Schema approval remains separate.** Closing Phase 8 does not authorize EF Core configurations, DbContexts, production DDL or migrations while the Phase 7 physical-schema approval gate remains open.

## 6. Closure decision

**Phase 8 is complete as of 2026-12-17.** The matrix has 228/228 source-backed dispositions and zero pending rows. The Release solution build and all four PR #337 checks passed; GitHub merged PR #337 into `master` as merge commit `08fa96cf63178445933201740532bbdba98212dd`. This closes Domain coverage only. It does not close Phase 7 or approve the physical schema.

The next roadmap stage is Phase 9 (EF Core configurations and DbContexts), but implementation is blocked until the separate Phase 7 Central/Branch physical-schema approval gate is explicitly closed. No Phase 9 code, DDL, or migrations were started by this closure record.

## 7. Evidence limitations

- This crosswalk uses TD-13 table names/placement/purpose and the current repository source tree. It does not certify the 226-table physical field audit, exact FK/index/check contracts, or Central/Branch owner approval.
- Name matching is deliberately not treated as semantic equivalence.
- Domain dispositions are based on TD-13/TD-14 and TD-15–TD-23 module contracts; physical field, constraint, and schema approval evidence remains outside Phase 8 and is still open under Phase 7.
