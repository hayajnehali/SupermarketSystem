# TD-14 — Logical Database Relationships and Cardinalities

**Version:** 0.2  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Depends on:** Approved BRS, TD-03, TD-04, TD-05, TD-09, TD-12 and TD-13.  
**Purpose:** Define the first logical relationship map for the TD-13 table inventory before columns, EF Core configurations or migrations are designed.

> This document describes conceptual relationships and cardinalities. It is not SQL DDL, does not authorize cross-database foreign keys, and does not freeze every optional relationship. The owning module remains responsible for its tables.

## 1. Relationship and key rules

1. Every primary key is `Guid` in C# and SQL Server `uniqueidentifier`. No integer identity primary keys.
2. A real SQL foreign key is permitted only when both tables are in the same database. Cross-database references are GUID values validated through authenticated APIs and synchronization contracts, never SQL foreign keys.
3. A branch database is branch-scoped. It must not create a SQL FK to the Central `org.Branches` table. A branch identifier in a branch record is context/metadata, not a cross-database relationship.
4. For replicated records, the source system owns the authoritative row. A synchronized copy is a projection and must not independently mutate source-owned data.
5. Parent-to-child relationships below are normally one-to-many (1:N). Many-to-many relationships must use the named join/assignment table; do not store comma-separated IDs.
6. Historical records reference immutable transaction snapshots. They must not depend on current product/price/customer master values to reconstruct what happened.
7. Optional relationships are nullable only when the business scenario allows them (for example, an exceptional receipt may have no purchase order, or an exceptional return may have no original invoice and must be centrally referred).

## 2. Central organization and access

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `auth.Users` | `org.Employees` | 1:0..1 | Central one-to-one profile link through unique required `org.Employees.UserId`; required when `AccountType = Employee`. |
| `auth.Users` | `crm.Customers` | 1:0..1 | Central one-to-one profile link through unique required `crm.Customers.UserId`; required when `AccountType = Customer`. |
| `auth.Users` | `auth.UserRoles` | 1:N | Central FK; employee accounts only. Each membership references one user and one existing `org.Roles` row; unique `(UserId, RoleId)` prevents duplicate membership. |
| `org.Roles` | `auth.UserRoles` | 1:N | Central FK; the existing `org.Roles` catalogue is the sole Identity role store. |
| `org.Branches` | `org.EmployeeBranchAssignments` | 1:N | Central FK. |
| `org.Employees` | `org.EmployeeBranchAssignments` | 1:N | Central FK; effective dates preserve assignment history. |
| `org.Roles` | `org.RolePermissions` | 1:N | Central FK. |
| `org.Permissions` | `org.RolePermissions` | 1:N | Central FK; Roles and Permissions are M:N through RolePermissions. |
| `org.Employees` | `org.EmployeePermissionGrants` | 1:N | Central FK. |
| `org.BranchAccessSnapshots` | `org.BranchAccessSnapshotEmployees` | 1:N | Branch-local FK within the same active snapshot. |
| `org.BranchAccessSnapshotEmployees` | `org.BranchAccessSnapshotPermissions` | 1:N | Branch-local FK; effective permission snapshot for one employee. |
| `org.RegisteredDevices` | Branch local device-validation snapshot | 1:0..N | Cross-database projection/reference only; no FK. |
| Central employee/role/permission records | `org.BranchAccessSnapshots` | 1:N per branch snapshot | Projection built from approved central state; local snapshot rows relate only within the Branch DB. |
| `org.BranchAccessSnapshots` | `org.BranchEmployeeSessions` | 1:N | Branch-local FK within the same active snapshot; a session is issued only against the approved snapshot. |
| `org.BranchAccessSnapshotEmployees` | `org.BranchEmployeeSessions` | 1:N | Branch-local composite FK `(BranchAccessSnapshotId, EmployeeId)`; the session employee must be a member of the same snapshot (F-41-01). |
| `org.BranchAccessSnapshotDevices` | `org.BranchEmployeeSessions` | 1:N | Branch-local composite FK `(BranchAccessSnapshotId, DeviceId)`; the session device must be a member of the same snapshot (F-41-01). |
| `org.RuntimePolicies` | `org.BranchRuntimePolicies` | 1:N logical publication | Centrally owned versioned policy; branch applies the authenticated local projection with no cross-database FK. |

`auth.Users` is the unified ASP.NET Core Identity store defined by TD-29. The Employee and Customer profile links are mutually exclusive: `AccountType = Employee` requires exactly one `org.Employees` row and no `crm.Customers` row; `AccountType = Customer` requires exactly one `crm.Customers` row and no `org.Employees` row. Each profile's `UserId` is unique and references `auth.Users.UserId`. `auth.UserRoles` links Employee users to the existing `org.Roles` catalogue only. Each row has FKs to `auth.Users` and `org.Roles`, and `(UserId, RoleId)` is unique. Customer accounts must not receive employee roles. Identity claim/login/token relationship tables are excluded from the first release because no approved flow requires them; they are not a second user store. Per TD-29 and TD-32, AccountType plus Application Layer validation is the approved profile-exclusivity rule. Do not introduce a cross-table XOR CHECK, trigger or shared registry.

## 3. Product catalog

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `catalog.ProductCategories` | `catalog.Products` | 1:N | A product may have one assigned category unless the approved catalog rules later require multiple categorization. |
| `catalog.Products` | `catalog.ProductBranchAvailability` | 1:N | Central FK; each row defines availability for one branch. |
| `procurement.Suppliers` | `procurement.SupplierProductIdentifiers` | 1:N | Central FK. |
| `catalog.Products` | `procurement.SupplierProductIdentifiers` | 1:N | Central FK; unique supplier + product + identifier value as applicable. |
| `org.Branches` | `catalog.ProductBranchAvailability` | 1:N | Central FK; unique ProductId + BranchId. Branch consumes approved projection only. |
| `catalog.ProductCategories` | `catalog.ProductCategories` | 1:N | Optional parent category to child category self-reference. |
| `catalog.Brands` | `catalog.Products` | 1:N | A brand may be absent where not applicable. |
| `catalog.Countries` | `catalog.Products` | 1:N | Country of origin is an optional reference. |
| `catalog.Products` | `catalog.ProductBarcodes` | 1:N | Barcode uniqueness enforced against active product assignments. |
| `catalog.Products` | `catalog.ProductUnits` | 1:N | Product-specific approved selling/base units. |
| `catalog.Products` | `catalog.CompositeProductComponents` | 1:N as composite parent | Component rows also reference a component Product; this is a product-to-product self relationship through the component table. |
| `catalog.ProductCategories` | `catalog.ProductAttributeDefinitions` | 1:N optional scope | Attribute definitions may be global or applicable to a category. |
| `catalog.ProductAttributeDefinitions` | `catalog.ProductAttributes` | 1:N | Typed attribute definition to product values. |
| `catalog.Products` | `catalog.ProductAttributes` | 1:N | Product-specific additional information, measurements and warnings. |
| `catalog.Products` | `catalog.ProductMedia` | 1:N | Media metadata; binary content remains in managed file/object storage. |
| `catalog.ProductRequests` | `catalog.ProductRequestLines` | 1:N | Branch request origin, Central approval authority; branch-to-central relationship uses request GUID, not FK. |
| `catalog.ProductRequests` | `catalog.ProductRequestDecisions` | 1:N | Central decision history: approve, reject or return for correction. |
| `catalog.Products` | `catalog.ProductUnitConversions` | 1:N | Central FK through ProductId; both conversion endpoints must belong to this product. |
| `catalog.ProductUnits` | `catalog.ProductUnitConversions` | 1:N as From unit | Central composite FK through FromProductUnitId and ProductId; source unit belongs to the same product. |
| `catalog.ProductUnits` | `catalog.ProductUnitConversions` | 1:N as To unit | Central composite FK through ToProductUnitId and ProductId; target unit belongs to the same product. |
| `catalog.ProductUnits` | `catalog.ProductBarcodes` | 1:0..N | Optional Central composite FK (ProductId, ProductUnitId); only unit-specific barcodes reference a unit, and the unit must belong to the same product. |
| `catalog.Products` | `catalog.CompositeProductComponents` | 1:N as component product | Central FK through ComponentProductId; distinct from the composite-parent relationship above. |
| `catalog.ProductUnits` | `catalog.CompositeProductComponents` | 1:N | Central composite FK through (ComponentProductId, ComponentProductUnitId); component unit must belong to ComponentProductId. |
| `org.Branches` | `catalog.ProductRequests` | 1:N | Central FK through SourceBranchId on the received copy; Branch-origin copy has no cross-database FK. |
| `org.Employees` | `catalog.ProductRequests` | 1:N logical | Central received copy may enforce a local FK through RequestedByEmployeeId; Branch-origin copy retains the Employee GUID without a cross-database FK. |
| `catalog.ProductCategories` | `catalog.ProductRequestLines` | 1:0..N | Optional Central FK through ProposedCategoryId on the received copy; Branch-origin proposals carry a GUID reference only. |
| `auth.Users` | Catalog actor fields (`ProductCategories.CreatedByUserId`/`UpdatedByUserId`, `Products.CreatedByUserId`/`UpdatedByUserId`/`DeactivatedByUserId`, `ProductBranchAvailability.UpdatedByUserId`, `ProductBarcodes.CreatedByUserId`, `ProductMedia.CreatedByUserId`, `ProductRequestDecisions.DecidedByUserId`) | 1:N | Central-local NO ACTION FKs on the Central authoritative rows; Branch read-only projections keep the originating Central actor GUID as correlation data with no local FK (F-42-01). |

## 4. Suppliers and procurement

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `procurement.Suppliers` | `procurement.SupplierProductIdentifiers` | 1:N | Central FK; supplier product codes/barcodes are unique within the supplier. |
| `catalog.Products` | `procurement.SupplierProductIdentifiers` | 1:N | Central FK; identifies a supplier's representation of a centrally managed product. |
| `catalog.ProductUnits` | `procurement.SupplierProductIdentifiers` | 1:0..N | Optional Central composite FK `(ProductId, ProductUnitId)`; a selected unit must belong to the same product. |
| `procurement.Suppliers` | `procurement.SupplierContacts` | 1:N | Central FK. |
| `procurement.Suppliers` | `procurement.SupplierProductTerms` | 1:N | Central FK. |
| `procurement.Suppliers` | `procurement.SupplierReturnTerms` | 1:N | Versioned central supplier-specific return terms. |
| `procurement.Suppliers` | `procurement.SupplierProductPrices` | 1:N | Central FK; product reference is central catalog identity. |
| `catalog.Products` | `procurement.SupplierProductPrices` | 1:N | Central FK; price history/effective period. |
| `procurement.PurchaseRequests` | `procurement.PurchaseRequestLines` | 1:N | Request header and requested products. |
| `procurement.PurchaseRequests` | `procurement.PurchaseRequestDecisions` | 1:N | Central decision history: approve, reject, adjust or return for correction. |
| `procurement.PurchaseRequestDecisions` | `procurement.PurchaseRequestDecisionLines` | 1:N | Approved/adjusted quantities for individual request lines. |
| `procurement.Suppliers` | `procurement.PurchaseOrders` | 1:N | Central FK. |
| `procurement.PurchaseOrders` | `procurement.PurchaseOrderLines` | 1:N | Central FK. |
| `procurement.PurchaseRequests` | `procurement.PurchaseOrders` | 0..1:N | A purchase order may reference the approved need request; do not force a request link if the approved workflow permits direct central purchase. |
| `procurement.PurchaseOrders` | `procurement.PurchaseReceipts` | 1:N or 0..N | Receipt can be partial; exceptional receipt without PO is permitted only with central approval and recorded reason. |
| `procurement.PurchaseReceipts` | `procurement.PurchaseReceiptLines` | 1:N | Receipt execution is Branch-owned; Central receives synchronized projection. |
| `procurement.PurchaseReceipts` (Branch authoritative; Central synchronized copy) | `procurement.SupplierReturns` (Branch origin; Central synchronized workflow copy) | 1:N | `SupplierReturns.PurchaseReceiptId` preserves the original Branch receipt GUID and has a local NO ACTION FK to `PurchaseReceipts` in Branch; the synchronized Central copy has the corresponding Central-local NO ACTION FK to its local `PurchaseReceipts` projection. No cross-database FK is created. |
| `procurement.PurchaseOrderLines` | `procurement.PurchaseReceiptLines` | 1:N or 0..N | Optional on exceptional receipt; a receipt line may map to an approved PO line. |
| `procurement.PurchaseReceiptLines` (Branch authoritative) | `inventory.InventoryBatches` (Branch authoritative) | 1:0..1 | Each receipt line represents one physical supplier batch and creates at most one batch. `InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` has a composite FK to the receipt-line alternate key and a filtered unique index on non-null SourcePurchaseReceiptLineId. Distinct supplier batches require distinct receipt lines, even when linked to the same PO line. Central receipt projections preserve the source GUID; no cross-database FK to Branch inventory is created. The separate Central-local FK to the synchronized Central receipt-line copy is listed in the following row. |
| `procurement.PurchaseReceiptLines` (Central synchronized projection) | `inventory.InventoryBatches` (Central projection) | 1:0..1 | Central-local composite FK through `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` targets the Central receipt-line alternate key. Filtered unique `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL` enforces at most one batch projection per source receipt line per Branch. This is a same-database projection relationship, not a cross-database FK. |
| `inventory.StockTransferLines` (Central) | `inventory.StockTransferReceiptLines` (Branch source; Central projection) | 1:N | Central FK exists only on the synchronized Central projection. The Branch receipt source retains `StockTransferLineId` as a Central GUID correlation and has no Branch FK. One transfer line may have multiple separately authorized receipt installments. |
| `inventory.StockTransferReceiptLines` (Branch source; Central projection) | `inventory.InventoryBatches` (Branch source; Central projection) | 1:1 per receipt installment | Each accepted receipt line creates exactly one destination batch whose immutable OriginalQuantity equals that installment's accepted quantity. A StockTransferLine may therefore create multiple batches through multiple receipt lines. |
| `inventory.StockTransferReceiptLines` (Branch source; Central projection) | `inventory.InventoryMovementLines` (Branch source; Central projection) | 1:1 per receipt installment | Each receipt line references the exact BranchTransferIn movement line that posts its batch and quantity. |
| `inventory.InventoryBatches` (Central projection) | `inventory.StockTransferLines` (Central) | 1:N | TD-32L specifies a Central-local composite FK through `CentralSourceInventoryBatchId`; same-Branch validation is against the parent StockTransfers.SourceBranchId. The referenced alternate key `(CentralInventoryBatchId, ProductId, ProductUnitId)` is declared in TD-32L §10.5; TD-32L §3.1 is aligned to list the same key. |
| `inventory.StockTransferLines` (Central) | `inventory.InventoryBatches` (Central projection) | 1:N | TD-32L specifies a non-unique Central-local composite FK through `SourceStockTransferLineId` to the Central StockTransferLines alternate key `(StockTransferLineId, ProductId, ProductUnitId)`. This is batch transfer-in lineage, distinct from `CentralSourceInventoryBatchId` on StockTransferLines; the Branch value remains a GUID correlation only. |
| `procurement.PurchaseReceiptLines` | `procurement.PurchaseReceiptDecisions` | 1:N | Central decisions for excess/difference handling. |
| `procurement.PurchaseReceiptDecisions` | `procurement.PurchaseReceiptDecisionLines` | 1:N | Line-level approved excess quantity and stock eligibility outcome. |
| `procurement.SupplierInvoices` | `procurement.SupplierInvoiceLines` | 1:N | Invoice header and supplier-stated line items; Branch registration and Central approval copy. |
| `procurement.SupplierInvoiceLines` | `procurement.SupplierInvoiceMatchLines` | 1:N | Each invoice line may be matched across one or more approved PO/receipt lines. |
| `procurement.PurchaseOrderLines` | `procurement.SupplierInvoiceMatchLines` | 1:N | Three-way match reference. |
| `procurement.PurchaseReceiptLines` | `procurement.SupplierInvoiceMatchLines` | 1:N | Actual received quantity reference. Match is evaluated centrally. |
| `procurement.SupplierInvoices` | `procurement.SupplierInvoiceDiscrepancies` | 1:N | Discrepancies block invoice approval until Central decision. |
| `procurement.SupplierInvoices` | `procurement.SupplierInvoiceDueDates` | 1:N | One invoice may have one or more contractual due dates/installments. |
| `procurement.SupplierPayments` | `procurement.SupplierPaymentAllocations` | 1:N | Central payment header to invoice allocations. A payment may allocate across multiple invoices of the same supplier; each allocation references one invoice, and totals/outstanding caps are checked transactionally. |
| `procurement.SupplierReturns` | `procurement.SupplierReturnLines` | 1:N | Return request references original supplier, receiving and batch. |
| `procurement.SupplierReturns` | `procurement.SupplierReturnEvents` | 1:N | Branch preparation/handover and Central workflow events are correlated by GUID. |
| `procurement.SupplierReturns` | `procurement.SupplierReturnSettlements` | 0..N | Central records the supplier compensation outcome; this is not a general ledger. |
| `procurement.PurchaseReceiptLines` / `inventory.InventoryBatches` | `procurement.SupplierReturnLines` | 1:N | A return line must trace to received quantity/batch and cannot exceed quantity available for return. |

## 5. Inventory, stocktaking, transfers and disposal

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `inventory.Warehouses` | `inventory.WarehouseLocations` | 1:N | Branch-local FK. |
| `inventory.Warehouses` | `inventory.InventoryBatches` | 1:N | Branch-local FK; each branch owns its physical batches. |

| `catalog.Products` | `inventory.InventoryBatches` | 1:N | Required Branch-local NO ACTION FK to the read-only Product projection. |
| `catalog.ProductUnits` | `inventory.InventoryBatches` | 1:N | Required Branch-local composite NO ACTION FK `(ProductId, ProductUnitId)`; unit must belong to the same product. |
| `catalog.Products` / `catalog.ProductUnits` | `inventory.InventoryBalances` and `inventory.InventoryMovementLines` | 1:N | Required Branch-local Product FK and composite ProductUnit FK; both tables also reference the exact batch tuple `(InventoryBatchId, ProductId, ProductUnitId)`. |
| `catalog.Products` / `catalog.ProductUnits` | `inventory.StockReservations` | 1:N | Branch-local Product FK plus composite ProductUnit FKs for inventory base unit and requested commercial unit. Central order/order-line GUIDs remain correlations, not Branch FKs. |
| `catalog.Products` / `catalog.ProductUnits` | `inventory.StockReservationAllocations` | 1:N | Branch-local helper tuple `(ProductId, ProductUnitId)` proves allocation matches both its reservation and exact batch through composite FKs. |
| `catalog.Products` / `catalog.ProductUnits` | `inventory.StockTransferReceiptLines` and `inventory.StockIncreaseRequests` | 1:N | Required Branch-local Product FK and composite ProductUnit FK. |
| `catalog.Products` | `inventory.StocktakeLocks` | 1:N | Branch-local NO ACTION FK; lock ProductId is a local catalogue identity, while StocktakeId/ScopeLineId remain Central correlations. |
| `inventory.InventoryBatches` | `inventory.InventoryBalances` and `inventory.InventoryMovementLines` | 1:N | Composite Branch-local NO ACTION FKs `(InventoryBatchId, ProductId, ProductUnitId)` prove the exact same-batch product/unit tuple. |
| `inventory.InventoryMovements` | `inventory.InventoryMovementLines` | 1:N | Movement header and immutable stock effects. |
| `inventory.InventoryBatches` | `inventory.StockReservationAllocations` and `inventory.StockTransferReceiptLines` | 1:N | Composite Branch-local NO ACTION FKs prove allocation/receipt batch ProductId and ProductUnitId match the referenced batch. |
| `inventory.WarehouseLocations` | `inventory.InventoryMovementLines` | 1:N | Source/destination location references remain within Branch DB. |
| `online.OrderReservations` (Central) | `inventory.StockReservations` (Branch source) | 1:N logical link | Central creates one reservation per order; Branch creates one StockReservation per order line beneath it. Cross-database correlation by reservation/order/line GUIDs; no SQL FK. The Central read projection uses Central-local composite FKs to Orders, OrderLines and OrderReservations as defined in TD-32L. Branch acceptance is persisted before Central acknowledgement. |
| `online.OrderLines` (Central) | `inventory.StockReservations` (Branch source) | 1:0..1 logical cross-site link | One Branch StockReservation per order line when the Branch receives the reservation command; correlation by GUID only, no cross-database FK. |
| `inventory.StockReservations` | `inventory.InventoryBatches` | N:1 or N:M via reservation allocation | If a reservation is allocated to exact batches, use a separate allocation child table; do not assume one reservation consumes one batch. |
| `inventory.StockReservations` | `inventory.StockReservationAllocations` | 1:N | Accepted reservations require exact batch allocations; each allocation references the same reservation ProductId/ProductUnitId and matching batch tuple through composite FKs. |
| `inventory.ReorderPolicies` | `inventory.StockIncreaseRequests` | 1:N logical branch/product relationship | Central proactively monitors thresholds; branch requests are an additional input, not a prerequisite for replenishment. |
| `inventory.ExpiryAlertPolicies` | `inventory.InventoryBatches` | 1:N logical policy application | Central defines thresholds; Branch applies approved policy to expiry-tracked batches and emits alert events. |
| `inventory.StockIncreaseRequests` | `inventory.StockIncreaseRequestDecisions` | 1:0..N | Branch-originated request may have no decision while awaiting Central review; Central decision history is append-only. |
| `inventory.Stocktakes` | `inventory.StocktakeScopeLines` | 1:N | Central session and explicit full/partial scope. |
| `inventory.Stocktakes` | `inventory.StocktakeAssignments` | 1:N | Central employees assigned to session/scope. |
| `inventory.StocktakeScopeLines` | `inventory.StocktakeLines` | 1:0..1 | One immutable first-count row per frozen scope line; expected quantity is hidden from counters. |
| `inventory.StocktakeLines` | `inventory.StocktakeRecounts` | 1:N | Second count and subsequent recounts are retained. |
| `inventory.StocktakeScopeLines` | `inventory.StocktakeVarianceCases` | 0..1:1 | Create a case only when the final count for that scope differs from the frozen expected quantity. |
| `inventory.StocktakeVarianceCases` | `inventory.StocktakeVarianceDecisions` | 1:N | Central investigation and final adjustment approval/rejection. |
| `inventory.Stocktakes` | `inventory.StocktakeSessionEvents` | 1:N | Start/cancel/close/freeze-release history. |
| `inventory.Stocktakes` | `inventory.StocktakeFreezeAcknowledgements` | 1:0..1 | One current durable freeze/release acknowledgement per stocktake's single Branch; retries update the same row and session events preserve history. |
| `inventory.Stocktakes` (via central freeze command) | `inventory.StocktakeLocks` (Branch) | 1:N logical link | Branch persists the active scoped lock locally; Central releases it only after authorized session closure/cancellation. |
| `inventory.StockTransfers` | `inventory.StockTransferLines` | 1:N | Central request, approval and execution workflow. |
| `inventory.StockTransfers` | `inventory.StockTransferEvents` | 1:N | Central lifecycle and command history. |
| `inventory.StockTransfers` | `inventory.StockTransferBranchEvents` | 1:N logical link | Branch source/destination acknowledgements correlated by transfer/line GUID; no cross-database FK. |
| `inventory.InventoryQuarantines` | `inventory.InventoryDisposalRequestLines` | 1:N | Each request line identifies the exact quarantined batch/quantity; only approved quantities can be disposed. |
| `inventory.InventoryDisposalRequests` | `inventory.InventoryDisposalRequestLines` | 1:N | Branch request to Central. |
| `inventory.InventoryMovements` | `sales.SalesReturnDispositions.InventoryMovementId` | 1:N logical local link | Optional Branch-local movement reference when a disposition posts a stock effect; Central projection tuple is audited separately under F-46-02. |
| `inventory.InventoryQuarantines` | `sales.SalesReturnDispositions.InventoryQuarantineId` | 1:N logical local link | Optional Branch-local quarantine reference; Central projection tuple is audited separately under F-46-02. |
| `inventory.InventoryDisposalRequests` | `sales.SalesReturnDispositions.InventoryDisposalRequestId` | 1:N | Optional Branch-origin request header reference, preserved as SourceRecordId in Central. |
| `inventory.InventoryDisposalRequestLines` | `inventory.InventoryDisposalDecisionLines` | 1:0..1 | A final Central decision includes one line per requested quarantine line. |
| `inventory.InventoryDisposalRequests` | `inventory.InventoryDisposalDecisions` | 1:0..1 | One final append-only Central approval/rejection decision per request; rejected requests require a new request for resubmission. |
| `inventory.InventoryDisposalDecisions` | `inventory.InventoryDisposalDecisionLines` | 1:N | Approved quantity per requested quarantine line. |
| `inventory.InventoryDisposalRequests` | `inventory.InventoryDisposals` | 1:0..N | Physical disposal follows approval and is recorded in Branch DB. |
| `inventory.InventoryDisposalRequestLines` | `inventory.InventoryDisposalLines` | 1:0..N | Each execution line references the exact approved request line and its quarantine/batch. |
| `inventory.InventoryDisposalDecisionLines` | `inventory.InventoryDisposalLines` | 1:0..N | Actual disposal quantities are capped by the approved decision-line quantity across executions. |
| `inventory.InventoryDisposals` | `inventory.InventoryDisposalLines` | 1:N | Actual batch/quantity disposed and evidence references. |

## 6. Pricing and promotions

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `pricing.PriceVersions` | `pricing.ProductPrices` | 1:N | Central version publication. |
| `pricing.PriceVersions` | `pricing.BranchPricingSnapshots` | 1:N logical publication | Branch records the last applied price/promotion version and hash; no cross-database FK. |
| `catalog.Products` | `pricing.ProductPrices` | 1:N | Central product price history; branch consumes approved versioned projection. |
| `catalog.ProductUnits` | `pricing.ProductPrices` | 1:N | Each price applies to a specific approved selling unit; price rows are versioned by effective period. |
| `pricing.PromotionVersions` | `pricing.Promotions` | 1:N | Central publication version containing approved promotion definitions. |
| `pricing.PromotionVersions` | `pricing.BranchPricingSnapshots` | 1:N logical publication | Branch records last applied promotion publication version; no cross-db FK. |
| `pricing.Promotions` | `pricing.PromotionConditions` | 1:N | Central promotion definition. |
| `pricing.Promotions` | `pricing.PromotionRewards` | 1:N | Central promotion effects. |
| `pricing.Promotions` | `pricing.PromotionRedemptions` | 1:N | Actual use records enforce promotion limits and history. |
| `pricing.PromotionRedemptions` | `pricing.CouponRedemptions` | 1:0..1 | Coupon-specific usage links to the corresponding general promotion application. |
| `pricing.Coupons` | `pricing.CouponRedemptions` | 1:N | Central coupon usage authority; branch Offline event may be pending synchronization if permitted. |
| `pricing.Promotions` | `pricing.PromotionRedemptions` | 1:N | Records actual promotion applications for usage limits and history. |
| `crm.Customers` | `pricing.PromotionRedemptions.CustomerId` / `pricing.CouponRedemptions.CustomerId` | 0..1:N | Optional Central-local Customer FK; Branch stores the Central CustomerId as a correlation. For OnlineOrder it must equal the order's CustomerId. |
| `sales.SalesInvoices` / `sales.SalesInvoiceLines` | `pricing.PromotionRedemptions` | 1:N typed source reference | `TransactionType=POSInvoice`; Branch validates the invoice/optional line locally, Central validates its synchronized immutable invoice history. No polymorphic FK. |
| `online.Orders` / `online.OrderLines` | `pricing.PromotionRedemptions` | 1:N typed source reference | `TransactionType=OnlineOrder`; Central validates the order/optional line and customer in one transaction. No polymorphic FK. |
| `sales.SalesInvoices` | `pricing.CouponRedemptions` | 1:N typed source reference | `TransactionType=POSInvoice`; Branch validates the invoice locally and Central validates its synchronized invoice history. |
| `online.Orders` | `pricing.CouponRedemptions` | 1:N typed source reference | `TransactionType=OnlineOrder`; Central validates the order and customer in one transaction. |
| `pricing.Promotions` | `pricing.PromotionUsageQuotas` | 1:N | Central quota authority; Branch quota projection has a local NO ACTION FK only to its corresponding Branch-local Promotion projection. |
| `pricing.Coupons` | `pricing.CouponUsageQuotas` | 1:N | Central quota authority; Branch quota projection has a local NO ACTION FK only to its corresponding Branch-local Coupon projection. |
| `auth.Users` | `pricing.PriceVersions.CreatedByUserId` / `ApprovedByUserId` | 1:N | Central human actor FKs; ApprovedBy is nullable until approval. Branch retains Central actor GUID provenance only. |
| `auth.Users` | `pricing.ProductPrices.CreatedByUserId` / `ApprovedByUserId` | 1:N | Both are required Central human actor FKs. Branch retains Central actor GUID provenance only. |
| `auth.Users` | `pricing.PromotionVersions.CreatedByUserId` / `ApprovedByUserId` | 1:N | Central human actor FKs; ApprovedBy is nullable until approval. Branch retains Central actor GUID provenance only. |
| `auth.Users` | `pricing.Promotions.CreatedByUserId` / `ApprovedByUserId` | 1:N | Central human actor FKs; ApprovedBy is nullable until approval. Branch retains Central actor GUID provenance only. |
| `auth.Users` | `pricing.Coupons.CreatedByUserId` / `ApprovedByUserId` | 1:N | Central human actor FKs; ApprovedBy is nullable until approval. Branch retains Central actor GUID provenance only. |
| `auth.Users` | `pricing.PromotionUsageQuotas.IssuedByUserId` / `pricing.CouponUsageQuotas.IssuedByUserId` | 1:N | Required Central human issuer FKs; Branch quota projections preserve the Central actor GUID without a local FK. |

## 7. POS sales, returns, payments and cash shifts

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `sales.CashierShifts` | `sales.SalesInvoices` | 1:N | Branch-local FK; each invoice belongs to the active shift that created it. |
| `sales.SalesInvoices` | `sales.SalesInvoiceLines` | 1:N | Branch-local FK; Central synchronized copies also enforce a Central-local NO ACTION composite FK `(SourceBranchId, SalesInvoiceId)` to the invoice projection `(SourceBranchId, SourceRecordId)`. |
| `sales.SalesInvoices` / `sales.SalesInvoiceLines` | `sales.SalesInvoiceDiscounts` | 1:N logical reference | Detailed discount components retained in the invoice snapshot. |
| `sales.SalesInvoiceDiscounts` | `sales.SalesInvoiceDiscountLineAllocations` | 1:N | Each basket discount allocates its exact amount across eligible lines; Branch and Central use invoice-scoped composite FKs so discount, allocation and line belong to the same invoice and Branch. |
| `sales.SalesInvoiceLines` | `sales.SalesInvoiceDiscountLineAllocations` | 1:N | Each allocation references an eligible line from the same invoice through the invoice-scoped composite FK in Branch and in the Central synchronized history projection. |
| `sales.SalesInvoices` | `sales.InvoiceCancellationRequests` | 0..N | Paid invoice cancellation requires a Central decision; unpaid pre-payment cancellation follows permissions. |
| `sales.InvoiceCancellationRequests` | `sales.InvoiceCancellationDecisions` | 1:0..1 | Exactly one final Central decision per request; UNIQUE on InvoiceCancellationDecisions.InvoiceCancellationRequestId. Reconsideration requires a new request. |
| `sales.SalesInvoiceLines` | `sales.SalesInvoiceBatchIssues` | 1:N | Exact batch costs and quantities issued to each sold line; composite FKs enforce same ProductId/ProductUnitId on the invoice line and InventoryBatch. |
| `sales.SalesInvoiceLines` | `sales.CompositeSaleComponentIssues` | 0..N | Only for composite products; composite FK enforces the selected batch matches ComponentProductId/ComponentProductUnitId. |
| `sales.CashierShifts` | `sales.CashDrawerTransactions` | 1:N | Branch-local FK. |
| `sales.CashierShifts` | `sales.CashDrawerReconciliations` | 1:0..1 | One closing reconciliation per shift; expected/counted difference is immutable after close. |
| `sales.SuspendedSales` | `sales.SuspendedSaleLines` | 1:N | Branch-local suspended cart; not an invoice and does not commit stock/payment. |
| `sales.SalesInvoices` | `sales.SalePaymentAllocations` | 1:N | Split tender rows; confirmed total must equal full invoice amount. Each allocation has a required Branch-local FK to its POS `payments.PaymentTransactions` row, including cash. |
| `payments.PaymentTransactions` | `payments.PaymentAttempts` | 1:N | Payment attempt history is independent from invoice/order status; attempts are Central-online only. |
| `payments.PaymentTransactions` (Branch POS) | `sales.SalePaymentAllocations` | 1:N | Every POS tender allocation, including cash, requires its Branch-local PaymentTransactionId FK. Central synchronized POS history uses `(SourceBranchId, PaymentTransactionId)` → `(SourceBranchId, SourceRecordId)` on Central PaymentTransactions; see TD-32G §19 and TD-32H §17. |
| `payments.PaymentProviders` | `payments.PaymentProviderConfigurations` | 1:N | Central provider configuration; secrets stored outside relational rows and referenced securely. |
| `payments.PaymentProviders` | `payments.PaymentMethods` | 1:N optional | Electronic methods may use a provider; cash does not require one. |
| `payments.PaymentReconciliations` | `payments.PaymentReconciliationLines` | 1:N | Central reconciliation batch to transaction-level matching outcomes. |
| `payments.PaymentMethods` | `sales.SalePaymentAllocations` | 1:N | Required local NO ACTION FK in Branch to its approved read-only PaymentMethods projection and in Central to the synchronized POS-history method row; both use the stable `PaymentMethodId`. No cross-database FK. |
| `sales.SalesInvoices` | `sales.SalesReturns` | 1:N | Normal returns require original invoice. No-invoice exception is centrally referred and approved. |
| `sales.SalesReturns` | `sales.SalesReturnLines` | 1:N | Return header and returned quantities. |
| `sales.SalesInvoiceLines` | `sales.SalesReturnLines` | 1:N | Each return line references original sold line; cumulative returned quantity/weight cannot exceed eligible sold quantity. |
| `sales.SalesInvoiceBatchIssues` | `sales.SalesReturnBatchAllocations` | 1:N | Returned quantities trace to original batch issue and cost; composite FK includes OriginalSalesInvoiceLineId to prove the issue belongs to the return line's exact original invoice line. |
| `sales.SalesReturnLines` | `sales.SalesReturnBatchAllocations` | 1:N | A return line may span multiple original batch issues. |
| `sales.SalesReturns` | `sales.SalesReturnExceptionDecisions` | 0..N | Central decision is required when no original invoice is available. |
| `sales.SalesReturnLines` | `sales.SalesReturnInspections` | 1:N | Each row records one inspected quantity portion and one outcome; total inspected quantity cannot exceed the returned line quantity. |
| `sales.SalesReturnLines` | `sales.SalesReturnDispositions` | 1:N | Return-to-stock, quarantine or other approved disposition; each disposition also references exactly one matching inspection row through composite FK (SalesReturnInspectionId, SalesReturnLineId). |
| `sales.SalesReturns` | `payments.Refunds` | 0..N | A return can have no refund, one refund, or multiple partial refund records; cumulative successful refund cannot exceed amount paid. |
| `sales.SalesReturns` | `sales.ExchangeLinks` | 0..1:N | Links the return to a separate replacement invoice; financial and stock records remain separate. |
| `sales.SalesInvoices` | `sales.InvoicePrintRecords` | 1:N | Reprint history; no new sale or stock movement. |
| `sales.InvoiceSequences` | `sales.SalesInvoices` | 1:N logical sequence scope | Branch/year sequence allocator; uniqueness is branch + SequenceYear + invoice sequence, not a PK. |

A completed POS sale, inventory movement, payment allocations and Outbox message must commit atomically inside the Branch database transaction boundary. A return/refund is not one combined status: inspection, stock disposition and monetary refund remain independently traceable.

## 8. Online orders, payments and fulfillment

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `crm.Customers` | `online.Carts` | 1:N | Central FK; cart may be active or historical according to lifecycle policy. |
| `online.Carts` | `online.CartLines` | 1:N | Central FK. |
| `crm.Customers` | `online.Orders` | 1:N | Central FK. |
| `online.Orders` | `online.OrderLines` | 1:N | Central FK; immutable confirmed snapshots. |
| `online.Orders` | `online.OrderStatusHistory` | 1:N | Central append-only status transitions. |
| `online.Orders` | `online.OrderReservations` | 1:1 | Exactly one Central reservation is created with each confirmed order; expiry is source-specific (15 minutes for OnlineStore, five hours for BranchCreatedUnpaidPickup). Late-payment lifecycle is retained against the original order/reservation. |

| `online.Orders` | `online.OrderDeliveryDetails` | 1:0..1 | Central FK; unique OrderId. Delivery fields are required by Application validation only for Delivery orders; pickup may omit delivery address fields. |
| `online.DeliveryCities` | `online.DeliveryAreas` | 1:N | Central FK. |
| `online.DeliveryAreas` | `online.OrderDeliveryDetails` | 1:0..N | Central composite FK `(DeliveryCityId, DeliveryAreaId)` → `DeliveryAreas(DeliveryAreaId, DeliveryCityId)` when both columns are populated — the selected area belongs to the selected city (F-48-02). |
| `online.DeliveryAreas` | `online.DeliveryFeeRules` | 1:N | Central fee history/effective periods; a free-delivery rule is represented by the approved rule/configuration. |
| `online.FreeDeliveryRules` | `online.DeliveryFeeRules` | 1:N logical scope | Central free-delivery conditions can apply to a fee rule/area; exact eligible transaction scope is validated centrally. |
| `online.Orders` | `online.OrderCancellationRequests` | 0..N | Customer requests cancellation before preparation; Central decides. |
| `online.OrderCancellationRequests` | `online.OrderCancellationDecisions` | 1:N | Central decision history. |
| `online.OrderCancellationDecisions` | `online.OrderCancellationDecisionLines` | 1:N | Central FK; each line records a disposition for one affected OrderLine. |
| `online.OrderLines` | `online.OrderCancellationDecisionLines` | 1:N | Central FK through OrderLineId; neither the decision nor the line carries an `OrderId` column, so same-order ownership (the referenced line belongs to the order identified by the parent cancellation request/decision chain) is an atomic Application validation inside the decision-creation transaction with negative/concurrency tests — not expressible as a composite FK (F-48-02, owner-approved 2026-12-09). |
| `online.Orders` | `payments.PaymentTransactions` | 1:N | Central online payment transactions/attempts; late payments remain linked to the cancelled original order. |
| `payments.PaymentTransactions` | `payments.PaymentReconciliationLines` | 1:0..N | Nullable Central-local FK to the online PaymentTransactions authority for matched provider settlement rows; unmatched settlement rows keep PaymentTransactionId NULL. Reconciliation lines remain scoped to their Central reconciliation batch. |
| `online.Orders` | `online.OrderNotifications` | 1:N | Central customer notifications (website and email); composite FK `(OrderId, CustomerId)` → `Orders(OrderId, CustomerId)` proves the notification customer is the order customer (F-48-02). |
| `online.OrderNotifications` | `online.NotificationDeliveryAttempts` | 1:N | Delivery results. |
| `online.Orders` | `fulfillment.FulfillmentTasks` | 1:2 | Central assignment; exactly one Picking task and one terminal Delivery/Pickup task per paid order, both scoped to the order's assigned Branch (composite FK `(OrderId, BranchId)` → `Orders(OrderId, BranchId)`), created atomically in one transaction when the paid order is accepted; UNIQUE `(OrderId, TaskType)` (F-48-02/F-48-03). |
| `fulfillment.FulfillmentTasks` | `fulfillment.FulfillmentExceptions` | 1:N | Branch reports shortages/unavailability to Central. |
| `fulfillment.FulfillmentExceptions` | `fulfillment.FulfillmentExceptionDecisions` | 1:N | Central alone decides the order-level outcome. |
| `fulfillment.FulfillmentTasks` | `fulfillment.PickingSessions` | 1:0..1 | Branch execution; one session for the order's Picking task. Task GUID is a cross-database correlation, not a Branch FK. |
| `fulfillment.PickingSessions` | `fulfillment.PickingLines` | 1:N | Picked quantities and barcode checks. |
| `fulfillment.PickingLines` | `fulfillment.PickingLineScans` | 1:N | Each scan attempt is retained with match/mismatch result. |
| `fulfillment.FulfillmentTasks` | `fulfillment.DeliveryAssignments` | 1:0..N | Central assignment history for Delivery tasks only; one active assignment at a time. Picking/Pickup tasks cannot be assigned to delivery employees. The assignment row carries no `BranchId`, so same-Branch ownership of task and coordinating `DeliveryShiftCoordinator` (both on the order's assigned Branch) is an atomic Application validation inside the assignment transaction with negative/concurrency tests — not expressible as a composite FK (F-48-02, owner-approved 2026-12-09). |
| `fulfillment.DeliveryAssignments` | `fulfillment.DeliveryAttempts` | 1:0..1 | The approved single customer delivery attempt belongs to the order's Delivery task; enforce one attempt per OrderId. DeliveryAttemptId in Central disputes is a Branch-originated GUID correlation, not a cross-database FK. Technical retries do not create another attempt. |
| `fulfillment.DeliveryAttempts` | `fulfillment.FailedDeliveryReturns` | 0..1:1 | A failed single delivery attempt results in goods being returned to the responsible branch. |
| `fulfillment.FailedDeliveryReturns` | `fulfillment.FailedDeliveryReturnLines` | 1:N | Returned order items and quantities. |
| `fulfillment.FailedDeliveryReturnLines` | `fulfillment.DeliveryReturnInspections` | 1:N | Returned goods are inspected before inventory disposition. |
| `inventory.InventoryMovements` | `fulfillment.DeliveryReturnInspections` | 0..N | Branch-local optional NO ACTION FK through `InventoryMovementId` when goods return to sellable stock; exact target is the Branch movement PK (F-48-01). |
| `inventory.InventoryQuarantines` | `fulfillment.DeliveryReturnInspections` | 0..N | Branch-local optional NO ACTION FK through `InventoryQuarantineId` when goods are isolated; exact target is the Branch quarantine PK (F-48-01). |
| `fulfillment.FulfillmentTasks` | `fulfillment.PickupHandovers` | 1:0..1 | Branch pickup execution for Pickup tasks only; one final handover record per Pickup task/order. Task GUID is a cross-database correlation, not a Branch FK. |
| `fulfillment.PickupRetentionPolicies` | `fulfillment.PickupNonCollectionCases` | 1:N | Central retention policy governs uncollected paid pickup cases. |
| `fulfillment.PickupNonCollectionCases` | `fulfillment.PickupNonCollectionDecisions` | 1:N | Central decision history; stock is not automatically returned. |
| `online.Orders` | `fulfillment.DeliveryDisputes` | 1:N | Central FK; composite FK `(OrderId, CustomerId)` → `Orders(OrderId, CustomerId)` proves the dispute customer is the order customer (F-48-02); no customer objection deadline is introduced. |
| `fulfillment.DeliveryAttempts` (Branch-originated GUID) | `fulfillment.DeliveryDisputes` | 1:N logical correlation | DeliveryDisputes stores DeliveryAttemptId to identify the exact Branch attempt. This is a cross-database GUID correlation only; no Central SQL FK to the Branch table. |
| `fulfillment.DeliveryDisputes` | `fulfillment.DeliveryDisputeDecisions` | 1:N | Central accept/reject decision history. |

## 9. Customer, loyalty and complaints

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `crm.Customers` | `crm.CustomerPhoneVerifications` | 1:N | Central OTP attempt history; never store plaintext OTP. |
| `crm.Customers` (DuplicateCustomerId role) | `crm.CustomerDuplicateResolutions` | 1:N | Central FK; unique DuplicateCustomerId ensures a duplicate identity is merged into at most one canonical identity. |
| `crm.Customers` (CanonicalCustomerId role) | `crm.CustomerDuplicateResolutions` | 1:N | Central FK; each resolution references exactly one canonical customer. DuplicateCustomerId must differ from CanonicalCustomerId; preserve both customer identities and history. |
| `crm.Customers` | `crm.LoyaltyAccounts` | 1:0..1 | Unique customer loyalty account unless an approved multi-program design requires otherwise. |
| `crm.LoyaltyProgramRules` | `crm.LoyaltyPointTransactions` | 1:N logical reference | Every points posting records the applicable rule/version snapshot. |
| `crm.LoyaltyAccounts` | `crm.LoyaltyPointTransactions` | 1:N | Append-only earn/redeem/reverse/expire/adjust ledger. |
| `crm.LoyaltyPointTransactions` | `crm.LoyaltyPointLots` | 1:0..N | Earn transactions create expiring point lots under the rule version applied. |
| `crm.LoyaltyPointLots` | `crm.LoyaltyPointLotAllocations` | 1:N | Redemption/reversal allocations consume or restore portions of earned lots; composite FK `(LoyaltyPointLotId, LoyaltyAccountId)` → `LoyaltyPointLots(LoyaltyPointLotId, LoyaltyAccountId)` proves the allocated lot belongs to the same loyalty account (F-49-02). |
| `crm.LoyaltyPointTransactions` | `crm.LoyaltyPointLotAllocations` | 1:N | Each redemption/reversal transaction allocates against one or more lots; composite FK `(LoyaltyPointTransactionId, LoyaltyAccountId)` → `LoyaltyPointTransactions(LoyaltyPointTransactionId, LoyaltyAccountId)` proves the consuming transaction belongs to the same loyalty account, using the required `LoyaltyPointLotAllocations.LoyaltyAccountId` helper column (F-49-02). |
| `crm.Customers` | `crm.CustomerComplaints` | 1:N | Central FK. |
| `crm.CustomerComplaints` | `crm.ComplaintActions` | 1:N | Central action/status history. |
| `crm.CustomerComplaints` | `crm.ComplaintAssignments` | 1:N | Central assignment history; current responsible employee is derived from latest active assignment; at most one active assignment per complaint is enforced by filtered unique index `(CustomerComplaintId) WHERE UnassignedAtUtc IS NULL` (F-49-03). |
| `online.Orders` | `crm.CustomerComplaints` | 1:0..N | Central composite FK `(RelatedOrderId, CustomerId)` → `Orders(OrderId, CustomerId)` when `RelatedOrderId` is populated; the referenced order belongs to the same customer (F-49-03). |
| `crm.ComplaintAssignments` | `crm.ComplaintActions` | 1:0..N | Central composite FK `(ComplaintAssignmentId, CustomerComplaintId)`; the optional assignment belongs to the same complaint (F-49-03). |
| `sales.SalesReturns` / `online.Orders` | `crm.LoyaltyPointTransactions` | 0..N logical references | Return reversal and online/POS earning/redemption trace to source transaction; cross-db POS event uses GUID correlation only. |

Points are credited only after completed sale and confirmed payment. Return-related reversals are calculated from the returned portion/value under the approved loyalty rules; the ledger is never rewritten in place.

Central authoritative `crm.LoyaltyPointTransactions` rows enforce a local NO ACTION FK `LoyaltyAccountId` → `crm.LoyaltyAccounts.LoyaltyAccountId` (F-49-01). A Branch durable pending event keeps its Central account GUID as correlation data validated at Central posting. `SourceType` follows the closed map: `POSInvoice=1` → Branch `sales.SalesInvoices`/`SalesInvoiceLines` and their Central synchronized history; `OnlineOrder=2` → Central `online.Orders`/`OrderLines`; `SalesReturn=3` → Branch `sales.SalesReturns` and its Central synchronized copy; `Expiry=4` and `CentralAdjustment=5` are internal events with no external source row. `SourceTransactionId` stays a typed correlation validated atomically in the posting transaction — no universal polymorphic FK and no new column (F-49-01).

Central CRM/Loyalty actor fields (`LoyaltyProgramRules.ApprovedByUserId`, `CustomerDuplicateResolutions.DecidedByUserId`, `CustomerComplaints.CreatedByUserId`, `ComplaintAssignments.AssignedByUserId`, `ComplaintActions.ActorUserId`) map to `auth.Users.UserId` with Central-local NO ACTION FKs; `ComplaintAssignments.AssignedEmployeeId` maps to `org.Employees.EmployeeId`. Branch rows never create FKs to Central identity tables (F-49-04).

## 10. Expenses, payroll tracking, deposits, maintenance, alerts and audit

| Parent | Child / relationship | Cardinality | Boundary and notes |
|---|---|---|---|
| `operations.ExpenseCategories` | `operations.ExpenseRequests` | 1:N | Central reference; Branch request carries category GUID. |
| `operations.ExpenseRequests` | `operations.ExpenseRequestDocuments` | 1:N | Branch-originated supporting evidence with Central review projection. |
| `operations.ExpenseRequests` | `operations.ExpenseApprovals` | 1:N | Central decision history. |
| `operations.ExpenseApprovals` | `operations.ExpenseExecutions` | 1:0..1 | Execution references the exact approved decision GUID; Branch stores a correlation GUID and the Central synchronized projection enforces the local FK plus composite FK `(ApprovedExpenseApprovalId, ExpenseRequestId)` → `ExpenseApprovals(ExpenseApprovalId, ExpenseRequestId)` so the approval belongs to the executed request (F-50-01). |
| `operations.ExpenseRequests` | `operations.ExpenseExecutions` | 1:0..1 | At most one Branch execution per request; UNIQUE ExpenseRequestId in Branch and Central synchronized copy; idempotent by source operation GUID. |
| `operations.CashDeposits` | `operations.CashDepositLines` | 1:N | Central record; composite FK `(CashDepositId, SourceBranchId)` → `CashDeposits(CashDepositId, SourceBranchId)` pins every line to its deposit's source Branch, and Central-local FKs `(SourceBranchId, CashierShiftId)` → synchronized `sales.CashierShifts(SourceBranchId, SourceRecordId)` / `(SourceBranchId, CashDrawerReconciliationId)` → synchronized `sales.CashDrawerReconciliations(SourceBranchId, SourceRecordId)` prove the referenced Branch cash facts exist in Central and belong to that Branch — never a cross-database FK; unique source keys and the idempotency key prevent double-deposit and duplicate ingestion (F-50-03). |
| `operations.PayrollTrackingRecords` | Supporting payroll tables | Deferred | Do not invent supporting tables until the approved FIN-03 tracking scope is explicitly mapped. |
| `maintenance.MaintainableAssets` | `maintenance.MaintenanceRequests` | 1:N | Central asset master; Branch request refers to asset GUID. The Branch-local projection enforces NO ACTION FK `MaintainableAssetId` when populated plus composite FK `(BranchId, MaintainableAssetId)` → `MaintainableAssets(BranchId, MaintainableAssetId)` for same-Branch ownership; unregistered equipment keeps the optional reference (F-50-02). |
| `maintenance.MaintenanceRequests` | `maintenance.MaintenanceAssignments` | 1:N | Central assignment history. |
| `maintenance.MaintenanceAssignments` | `maintenance.MaintenanceWorkLogs` | 1:N | Central composite FK `(MaintenanceRequestId, MaintenanceAssignmentId)` so the work log's assignment belongs to the same request (F-50-02). |
| `maintenance.MaintenanceRequests` | `maintenance.MaintenanceWorkLogs` | 1:N | Central: local FK from technician work log to Central MaintenanceRequests (plus the same-request assignment composite FK). Branch: local FK from the confirmation-only projection to Branch MaintenanceRequests; MaintenanceWorkLogId is a Central GUID correlation, not a cross-database FK. Branch confirmation evidence is synchronized into the corresponding Central work-log row; Central retains technician report/cost and final closure authority. |
| `maintenance.MaintenanceRequests` | `maintenance.MaintenanceDocuments` | 1:N | Photo/video/report metadata and protected storage reference. |
| `maintenance.MaintenanceRequests` | `maintenance.MaintenanceRequestEvents` | 1:N | Central chronological status, assignment, confirmation and closure history. |
| `alerts.AlertDefinitions` | `alerts.AlertEvents` | 1:N | Central configured alert types and event instances; AlertEvents also enforce a unique EventKey for source-event deduplication. |
| `alerts.AlertEvents` | `alerts.AlertRecipients` | 1:N | Recipients/responsible roles for each event. |
| `alerts.AlertRecipients` | `alerts.AlertDeliveries` | 1:N | Each child row is one append-only channel delivery attempt; UNIQUE (AlertRecipientId, Channel, AttemptNumber). |
| `alerts.AlertRecipients` | `alerts.AlertAcknowledgements` | 1:0..1 | At most one acknowledgement per recipient; UNIQUE AlertRecipientId; repeated command is idempotent. |
| `alerts.AlertAcknowledgements` | `alerts.AlertActions` | 1:N | Recipient action/note history after acknowledgement. |
| `audit.AuditEntries` | `audit.AuditChangeDetails` | 1:N | Local database boundary; before/after details only where safe and required. |
| `audit.SecurityEvents` | `alerts.AlertEvents` | 0..N | Suspicious security events may raise central alerts; preserve event and alert as distinct records. |
| `audit.SecurityEvents` | `audit.SecurityEventReviews` | 1:N | Central review/decision history; security event is preserved and not auto-deleted. |
| `reporting.ReportRunRecords` | Reporting read models | Derived | Read models are projections, not authoritative operational entities. |

Central typed actor fields in this section are disposed per field (F-50-04): UserId fields labelled Central actor/reviewer/user (`ExpenseApprovals.DecidedByUserId`, `ExpenseExecutions.ReviewedByUserId` on the Central synchronized projection only — the Branch origin row keeps the Central reviewer GUID as correlation, `CashDeposits.ReceivedByUserId`/`ReviewedByUserId`, `MaintenanceAssignments.AssignedByUserId`, `AlertDefinitions.CreatedByUserId`, `AlertAcknowledgements.AcknowledgedByUserId`, `AlertActions.RecordedByUserId`, `SecurityEventReviews.ReviewedByUserId`, `ReportRunRecords.RequestedByUserId`) get Central-local NO ACTION FKs to `auth.Users`; `alerts.AlertRecipients.EmployeeId` gets a Central-local NO ACTION FK to `org.Employees`. `audit.SecurityEvents.ActorUserId` (employee/customer/service identity), `maintenance.MaintenanceDocuments.UploadedByUserId` and `maintenance.MaintenanceRequestEvents.ActorUserId` (mixed Central and Branch-origin actors) remain typed correlations with no FK, and `audit.AuditEntries.ActorId` stays polymorphic; Branch-origin actor values on Branch rows are validated through the session/snapshot context and never FK to Central identity tables. `maintenance.MaintenanceAssignments.AssignedEmployeeId` and `maintenance.MaintenanceWorkLogs.TechnicianEmployeeId` are not present in the approved TD-23 column sets; any future addition requires explicit owner approval and the `org.Employees` policy.

## 11. Synchronization relationships — no cross-database FKs

The following are logical message/correlation relationships only:

- Central command `sync.BranchCommands` → Branch command receipt/processing through `sync.InboxMessages` and `sync.ProcessedOperations`.
- A committed Branch business operation → Branch `sync.OutboxMessages` → Central `sync.InboxMessages` → Central `sync.ProcessedOperations`.
- Central-to-Branch approved master-data publication → versioned local projections and `sync.SyncCheckpoints`.
- Branch-to-Central operational facts → immutable Central history/projection and acknowledgement/checkpoint.
- Reservation, stocktake freeze, stock transfer, inventory adjustment, disposal and offline-resume commands are correlated by stable GUID OperationIds and entity GUIDs; no direct SQL or distributed transaction crosses database boundaries.

TD-12 remains authoritative for the physical columns, uniqueness, indexes, leases and SQL atomic-claim behavior of the five synchronization tables.

## 12. Cross-domain transaction boundaries

| Workflow | Atomic local database boundary | Cross-site continuation |
|---|---|---|
| POS sale | Branch invoice + invoice lines + batch issues + inventory movements + payment allocations + Outbox | Central receives immutable sale/payment/stock facts idempotently. |
| Purchase receipt | Branch receipt + receipt lines + accepted batch/stock movement + Outbox | Central approves excess and receives evidence; approval command returns to Branch before excess becomes sellable. |
| Supplier invoice registration | Branch invoice registration and Outbox | Central three-way match, discrepancy decision, approval and supplier payment. |
| Stock reservation | Branch stock reservation and stock concurrency update in one Branch transaction | Central confirms order reservation only after durable Branch acknowledgement. |
| Stocktake freeze/release | Branch scoped stock-operation lock state and local acknowledgement | Central owns session/count/variance decision; authorized commands freeze/release branch scope. |
| Inventory disposal | Branch quarantine/request submission; later Branch disposal movement after central approval | Central approval is a command; Branch records actual disposal and sends immutable evidence. |
| Stock transfer | Each source/destination Branch records only its own authorized movement atomically with its Outbox | Central orchestrates both legs and reconciles acknowledgements; no distributed transaction. |
| POS return/refund | Branch return/inspection and any permitted stock disposition; local cash refund where applicable | Central approval/payment provider refund and loyalty effects continue independently; no premature stock release. |
| Online checkout | Central order + payment/reservation lifecycle; Branch stock reservation is a separate local transaction | Central waits for durable Branch reservation acceptance; payment callback is independently idempotent. |
| Online fulfillment | Branch picking/handover/delivery event + Outbox | Central order lifecycle, customer notifications and dispute decision. |
| Expense | Branch request/execution evidence; Central approval/review | No purchase/payment before central approval. |

## 13. Relationship risks to resolve before physical schema

1. Confirm whether `catalog.ProductUnits` contains the base unit and all selling units, and whether `ProductUnitConversions` stores directed or normalized conversion pairs. Do not duplicate conversion factors.
2. Define exact inventory balance grain and whether batch is mandatory for non-expiry products; preserve FIFO/FEFO issue lineage without forcing unnecessary expiry data.
3. Define stock reservation allocation to batches versus product-level quantity reservation; ensure POS and reservation updates serialize against the same Branch stock state.
4. Define purchase receipt handling for over-received quantity and its approval/activation transaction; do not count excess as sellable before central approval.
5. Define three-way invoice match tolerances and discrepancy representation as technical configuration only where already approved; no business tolerance is inferred here.
6. Define supplier payment allocation across invoices/installments and unique provider/bank references; do not introduce a general ledger.
7. Define return inspection/disposition cardinalities, cumulative returned quantity validation, weight precision and the link to original batch cost.
8. Define stocktake lock representation and recovery after session cancellation/failure; no scoped stock movement may pass while its freeze is active.
9. Define the central/branch projection mapping for each shared business identifier and the exact synchronization contract version.
10. Define EF Core delete behaviors explicitly. Financial, stock, audit, return, payment, synchronization and approval history must not cascade-delete.

## 14. Next design sequence

1. Review and approve/correct TD-13 and TD-14 together.
2. Resolve the relationship risks listed above using the already approved business rules.
3. Produce detailed table specifications in dependency order: Organization/Access; Catalog; Procurement; Inventory; Pricing; POS/Sales/Returns; Payments; Online/CRM/Fulfillment; Operations/Audit/Reporting; Synchronization.
4. For every table, specify columns, nullability, PK/FK, unique/check constraints, indexes, concurrency token, audit fields and deletion behavior.
5. Review all local transaction boundaries and cross-site message contracts.
6. Only after logical and physical schema approval, create EF Core entities/configurations and then migrations.

**No SQL table, EF Core entity, DDL or migration is created or authorized by this relationship model.**


## 13A. TD-32 physical reconciliation addendum (2026-11-28)

The following relationships are added/clarified by the later physical supplements. All are same-database FKs unless explicitly marked as a projection/correlation.

| Parent | Child | Cardinality | Boundary and enforcement |
|---|---|---|---|
| `procurement.SupplierPayments` | `procurement.SupplierPaymentAllocations` | 1:N | Central FK. A payment allocation references one Central supplier invoice; all allocations under a payment must belong to the same supplier and currency. Allocation sum equals payment amount at execution; cumulative invoice allocations cannot exceed its payable outstanding amount. |
| `org.BranchAccessSnapshots` | `org.BranchAccessSnapshotDevices` | 1:N | Branch-local FK. Device rows are only approved local validation metadata. |
| `org.BranchAccessSnapshots` | `org.BranchEmployeeSessions` | 1:N logical association | Branch-local session references the active snapshot/version and employee correlation; exact FK shape follows TD-32D. It stores no Central Identity secret material. |
| `pricing.Promotions` | `pricing.PromotionUsageQuotas` | 1:N | Central FK; quotas are finite and versioned by promotion/Branch/period as defined in TD-32F. Branch copies are local quota projections with no cross-database FK. |
| `pricing.Coupons` | `pricing.CouponUsageQuotas` | 1:N | Central FK; finite quota allocation for Branch offline use. Branch copies are projections; central/customer/global cap reconciliation remains authoritative. |
| `online.Orders` | `online.OrderReservations` | 1:1 | Central FK; unique OrderId. Every confirmed order is created with exactly one Central reservation; its expiry is 15 minutes for OnlineStore or five hours for BranchCreatedUnpaidPickup. Branch `inventory.StockReservations` is a separate authoritative local record correlated by GUID, not an FK; the Central read projection uses Central-local composite FKs to the assigned order and reservation. |
| `online.Orders` | `fulfillment.FulfillmentTasks` | 1:2 after payment/stock acceptance | Exactly one Picking task and one terminal Delivery/Pickup task; UNIQUE `(OrderId, TaskType)`. Task creation is deferred until valid payment and accepted Branch reservation. |
| `crm.LoyaltyAccounts` | `crm.LoyaltyPointTransactions` | 1:N | Central FK; immutable ledger. |
| `crm.LoyaltyAccounts` | `crm.LoyaltyPointLots` | 1:N | Central FK; earning lots are consumed deterministically. |
| `crm.LoyaltyPointTransactions` | `crm.LoyaltyPointLotAllocations` | 1:N | Central FK; redemption allocations link one redemption transaction to consumed point lots. |
| `crm.LoyaltyPointLots` | `crm.LoyaltyPointLotAllocations` | 1:N | Central FK; each allocation consumes a bounded amount from one lot. |
| `alerts.AlertEvents` | `alerts.AlertRecipients` | 1:N | Central FK; recipient set is materialized at event creation. |
| `alerts.AlertRecipients` | `alerts.AlertDeliveries` | 1:N | Central FK; each row is one append-only attempt, unique by recipient/channel/attempt number. |
| `alerts.AlertRecipients` | `alerts.AlertAcknowledgements` | 1:0..1 | Central FK; UNIQUE AlertRecipientId; repeated acknowledgement command is idempotent. |
| `audit.AuditEntries` | `audit.AuditChangeDetails` | 1:N | Central/Branch local FK within each database; secrets and sensitive credentials are excluded/redacted. |

Cross-database relationships in this addendum are correlation GUIDs only. In particular, Central Orders and Branch StockReservations/Fulfillment execution rows are not connected by SQL foreign keys. TD-12 Outbox/Inbox/ProcessedOperations/BranchCommands remains the sole durable messaging model.


## 15. Approved Central relationship reconciliation (2026-11-29)

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| auth.Users | auth.CustomerSessions | 1:N | Central FK; Customer account type only; employee sessions remain in org.EmployeeSessions. |
| payments.PaymentProviders | payments.PaymentProviderAccounts | 1:N | Central FK; immutable provider/merchant account identity. |
| payments.PaymentProviderAccounts | payments.PaymentProviderConfigurations | 1:N | Central FK; configuration versions and secret references are scoped to account/environment. |
| payments.PaymentProviderAccounts | payments.PaymentProviderEvents | 1:N | Central FK; unique provider event ID per account. |
| payments.PaymentProviderAccounts | payments.PaymentMethods | 1:0..N | Central FK for provider-integrated methods; Branch projections carry the account GUID only, without cross-database FK. |
| payments.PaymentProviderAccounts | payments.PaymentReconciliations | 1:N | Central FK; each settlement reconciliation belongs to exactly one provider/merchant account; unique `(PaymentProviderAccountId, SettlementReference)`. |
| procurement.PurchaseOrders | procurement.PurchaseOrderRevisions | 1:N | Central FK; immutable approved revision history. |
| procurement.Suppliers | procurement.SupplierPayments | 1:N | Central FK; one payment header per supplier. |
| procurement.SupplierPayments | procurement.SupplierPaymentAllocations | 1:N | Central FK; each allocation references one invoice of the same supplier; no invoice FK on payment header. |
| procurement.SupplierInvoices | procurement.SupplierPaymentAllocations | 1:N | Central FK; cumulative successful allocations cannot exceed invoice outstanding payable. |
| inventory.Stocktakes | inventory.StocktakeScopeLines | 1:N | Central FK; explicit product/unit/location scope. |
| inventory.Stocktakes | inventory.StocktakeAssignments | 1:N | Central FK; Central employee assignments. |
| inventory.StocktakeScopeLines | inventory.StocktakeLines | 1:0..1 | Central FK; exactly one immutable first-count row per frozen scope line. |
| inventory.StocktakeAssignments | inventory.StocktakeLines | 1:N logical | Each first count references the active assignment authorizing its employee. |
| inventory.StocktakeAssignments | inventory.StocktakeRecounts | 1:N logical | Each recount references an active assignment for the same stocktake. |
| inventory.StocktakeScopeLines | inventory.StocktakeAssignments | 1:0..N logical | Assignments may be session-wide (NULL scope line) or restricted to a scope line. |
| inventory.Stocktakes | inventory.StocktakeFreezeAcknowledgements | 1:0..1 | Central FK; one current durable Branch acknowledgement for the single Branch in the stocktake. |
| inventory.StocktakeScopeLines | inventory.StocktakeVarianceCases | 0..1:1 | Central FK; a variance case exists only when the final count differs from the frozen expected quantity. |
| inventory.StockTransfers | inventory.StockTransferLines | 1:N | Central FK; source/destination Branch, Product, Unit and requested quantity. |
| inventory.StockTransfers | inventory.StockTransferEvents | 1:N | Central FK; append-only Central lifecycle. |
| inventory.StockTransfers | inventory.StockTransferBranchEvents | 1:N logical | Cross-database correlation by stable GUID; no cross-database FK. |
| payments.Refunds | Branch refund execution record | 1:0..1 logical per responsible Branch | POS refund is Branch-originated and synchronized; Online refund is Central-approved and Branch-executed with same RefundId/OperationId. No cross-database FK. |

The first-release Online order cardinalities are normalized as follows: every confirmed online.Orders row has exactly one online.OrderReservations row (1:1, UNIQUE OrderId). The reservation is created with the order; its expiry is 15 minutes for OnlineStore or five hours for BranchCreatedUnpaidPickup. After valid payment and accepted Branch stock reservation, online.Orders to fulfillment.FulfillmentTasks is exactly 1:2 (one Picking plus one terminal Delivery/Pickup task), enforced by UNIQUE (OrderId, TaskType). Repeated command/task processing is idempotent and does not create duplicate tasks. This supersedes the earlier active-task cardinality wording.

AuditEntries uses the generic ActorId column consistently; ActorType identifies Employee, Customer, Service or System. No universal FK to auth.Users is added. Cross-database inventory projection links use SourceBranchId + SourceRecordId, never cross-database SQL FKs.


### 15.1 Additional operational relationships

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| payments.Refunds | payments.RefundExecutions | 1:0..1 | No physical FK in any database: RefundId is a correlation GUID in every row (TD-21 §5.5 and TD-32G §12.1). Branch executes Central-approved Online refunds with no local Refunds row, so a row-conditional local FK is not expressible and would reject every Online execution. |
| sales.CashDrawerTransactions | payments.RefundExecutions | 1:0..1 | Branch-local FK; the cash drawer event is the actual cash handover and cannot be reused by another refund execution. |
| org.Employees | payments.RefundExecutions | 1:N logical correlation | ExecutedByEmployeeId is a Central Employee GUID validated against the authenticated BranchEmployeeSession and active BranchAccessSnapshotEmployees entry; no Branch org.Employees table or FK exists. |
| inventory.StockIncreaseRequests (Branch source) | inventory.StockIncreaseRequestDecisions (Central) | 1:0..N logical | Branch-origin request is synchronized to Central; Central decision is authoritative and returns as a durable command/response. No cross-database FK. |
| inventory.StocktakeVarianceCases | inventory.StocktakeVarianceDecisions | 1:N | Central FK; append-only decision sequence with at most one effective final decision. |


### 15.2 Additional Identity and provider relationships

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| auth.Users | auth.LoginAttempts | 1:0..N | Central optional FK; UserId is NULL for unknown usernames, and attempts are append-only. |
| payments.PaymentProviderAccounts | payments.PaymentTransactions | 1:0..N | Central FK for provider-integrated online payments only; POS cashier-recorded tender has no provider account. |
| payments.PaymentProviderAccounts | payments.PaymentAttempts | 1:N | Central FK for online provider attempts only. |


### 15.3 Central warehouse/location projection relationships

The following are Central-local relationships to the read-only Branch reference projections defined in TD-32L. They do not change Branch authority or introduce cross-database FKs.

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| inventory.InventoryMovements (Central projection) | inventory.StockTransferBranchEvents (Central projection) | 1:N logical | A Branch movement may be referenced by synchronized transfer dispatch/receipt events; Central stores the CentralInventoryMovementId local FK after resolving the Branch source GUID. |
| inventory.Warehouses (Central projection) | inventory.WarehouseLocations (Central projection) | 1:N | Central composite FK includes SourceBranchId; parent locations must belong to the same Branch and Warehouse. |
| inventory.Warehouses (Central projection) | inventory.InventoryBatches | 1:N | Central batch projection references the CentralWarehouseId belonging to its SourceBranchId. |
| inventory.WarehouseLocations (Central projection) | inventory.InventoryBalances | 1:N | Central balance projection references a location from the same SourceBranchId. |
| inventory.WarehouseLocations (Central projection) | inventory.InventoryMovementLines | 1:N logical | Source and destination location IDs resolve to Central location projections for the same Branch. |
| inventory.WarehouseLocations (Central projection) | inventory.InventoryQuarantines | 1:N | Quarantine location belongs to the same Branch as the quarantined batch. |
| inventory.WarehouseLocations (Central projection) | inventory.StocktakeScopeLines | 0..N | Nullable location means all eligible locations for the product/unit in the stocktake Branch. |
| inventory.Warehouses (Central projection) | inventory.ReorderPolicies | 0..N | Optional warehouse-specific policy; company defaults and Branch-wide policies may have NULL warehouse. |


### 15.4 Additional relationship reconciliation — POS invoice snapshots and fulfillment coordination

The following relationships are explicit in TD-15, TD-20 and TD-22 and are included here to keep the relationship catalogue complete. They are local SQL foreign keys only where both records share the same database.

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| `org.Employees` | `org.EmployeeSessions` | 1:N | Central FK through EmployeeId. |
| `auth.Users` | `online.StorePolicies` | 1:N | Central-local FK from required `online.StorePolicies.ApprovedByUserId` to `auth.Users.UserId`, with SQL Server `ON DELETE NO ACTION` (EF Core `DeleteBehavior.NoAction`). Application Layer verifies the approver is an active Employee with policy-approval permission; no cross-database actor reference. |
| `auth.Users` | `org.EmployeeSessions` | 1:N | Central FK through IdentityUserId; the referenced user must be the Identity account linked to the same Employee profile. |
| `org.RegisteredDevices` | `org.EmployeeSessions` | 1:0..N | Central optional FK through DeviceId; device-bound sessions reference the registered device. |
| `org.Branches` | `org.EmployeeSessions` | 1:N | Central FK through ActiveBranchId; each session has one active branch context. |
| `org.Branches` | `fulfillment.DeliveryShiftCoordinators` | 1:N | Central FK; coordinator appointments are scoped to a Branch and local shift date/code. |
| `org.Employees` | `fulfillment.DeliveryShiftCoordinators` | 1:N | Central FK through CoordinatorEmployeeId; Central-appointed employee. |
| `fulfillment.DeliveryShiftCoordinators` | `fulfillment.DeliveryAssignments` | 1:N | Central FK; each assignment references the appointed coordinator for its delivery shift. |
| `fulfillment.FulfillmentExceptionDecisions` | `fulfillment.FulfillmentExceptionDecisionLines` | 1:N | Central FK; each line records the outcome for one affected order line. |
| `online.OrderLines` | `fulfillment.FulfillmentExceptionDecisionLines` | 1:N | Central FK through OrderLineId; each decision line identifies the affected order line and quantity. |
| `sales.SalesInvoiceLines` | `sales.SalesInvoiceLineAttributeSnapshots` | 1:N | Branch-local FK; each immutable snapshot belongs to one invoice line. Central synchronized copies use a local FK to the projected invoice line, never to mutable catalogue definitions. |
| `payments.Refunds` | `payments.RefundLines` | 1:N | Same authority and database as the Refund aggregate; SourceLineId is a polymorphic source GUID, not a universal FK. |
| `payments.RefundMethodExceptionRequests` | `payments.RefundMethodExceptionDecisions` | 1:0..1 | Central FK; exactly one final decision per request, enforced by UNIQUE on `RefundMethodExceptionDecisions.RefundMethodExceptionRequestId`. A reconsideration after rejection is a new request, preserving the original request/decision history. |


### 15.5 Central Identity/Organization actor and device-audit relationships

TD-32A §14.4 defines the following Central-local actor foreign keys. These rows make the approved actor references explicit in the logical relationship inventory. Required actor columns reference a real Central user; nullable revocation actor columns may use the separately constrained System/Service representation defined by TD-32A. All user FKs use SQL Server ON DELETE NO ACTION (EF Core DeleteBehavior.NoAction).

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| `auth.Users` | `org.Branches` | 1:N | Central FK through required `CreatedByUserId`; actor must be a real Central user. |
| `auth.Users` | `org.Branches` | 1:0..N | Central FK through nullable `UpdatedByUserId`; NULL means no updater is recorded. |
| `auth.Users` | `org.Employees` | 1:N | Central FK through required `CreatedByUserId`; actor must be a real Central user. |
| `auth.Users` | `org.Employees` | 1:0..N | Central FK through nullable `UpdatedByUserId`; NULL means no updater is recorded. |
| `auth.Users` | `auth.UserRoles` | 1:N | Additional Central FK through required `AssignedByUserId`; distinct from the membership's UserId relationship in §2. |
| `auth.Users` | `org.EmployeeBranchAssignments` | 1:N | Central FK through required `AssignedByUserId`. |
| `auth.Users` | `org.RolePermissions` | 1:N | Central FK through required `GrantedByUserId`. |
| `auth.Users` | `org.EmployeePermissionGrants` | 1:N | Central FK through required `GrantedByUserId`. |
| `auth.Users` | `org.RegisteredDevices` | 1:0..N | Nullable Central FK through `RevokedByUserId`; non-user actors require the explicit actor-kind/reference representation in TD-32A §14.4. |
| `auth.Users` | `org.EmployeeSessions` | 1:0..N | Nullable Central FK through `RevokedByUserId`; non-user actors require the explicit actor-kind/reference representation in TD-32A §14.4. |
| `auth.Users` | `org.RuntimePolicies` | 1:N | Central FK through required `PublishedByUserId`. |
| `org.RegisteredDevices` | `auth.LoginAttempts` | 1:0..N | Optional Central FK through `DeviceId` when the registered device is known; otherwise DeviceId is NULL. |
| `org.Branches` | `org.RegisteredDevices` | 1:N | Central FK through required `BranchId`; each registered device belongs to one Branch. |
| `org.Permissions` | `org.EmployeePermissionGrants` | 1:N | Central FK through required `PermissionId`; complements the Employee relationship in §2. |

The `org.EmployeeSessions(DeviceId, ActiveBranchId)` relationship is additionally enforced by the composite FK to `org.RegisteredDevices(DeviceId, BranchId)` and the corresponding unique alternate key; a device-bound session cannot select a device from another Branch. These actor relationships do not introduce a universal FK for generic `audit.AuditEntries.ActorId`; its polymorphic ActorType contract remains unchanged. They also do not create cross-database FKs or permit fabricated UserIds for System/Service actors.

## 12A. TD-32M inventory relationship reconciliation — 2026-11-29

TD-32M supersedes the former StockTransferLine-to-destination-InventoryBatch 1:0..1 relationship. The approved chain is StockTransferLine 1:N StockTransferReceiptLines, and each receipt line has exactly one destination InventoryBatch and one InventoryMovementLine. A batch's SourceStockTransferLineId is non-unique lineage; SourceStockTransferReceiptLineId identifies the unique receipt installment.

StocktakeScopeLines have 1:N immutable StocktakeScopeLineBatchSnapshots. StocktakeVarianceDecisions have 1:N StocktakeVarianceDecisionAllocations; each allocation maps to one adjustment movement line, and an allocation that creates a new adjustment batch also maps to that new batch. Inventory quantity relationships use the Product inventory base unit. See TD-32M for the authoritative FK and transaction contract.

## 17. Explicit TD-32M inventory and reserved payment relationships

The following rows make the TD-32M parent/child constraints explicit. Central projection rows remain local to Central; Branch execution facts remain local to the Branch database. Cross-database references are GUID correlations only.

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| `inventory.Stocktakes` | `inventory.StocktakeScopeLineBatchSnapshots` | 1:N | Central FK; immutable batch/location evidence captured for the stocktake freeze. |
| `inventory.StocktakeScopeLines` | `inventory.StocktakeScopeLineBatchSnapshots` | 1:N | Central FK; every snapshot row belongs to one scope line. |
| `org.Branches` | `inventory.StocktakeScopeLineBatchSnapshots` | 1:N | Central FK; snapshot records identify the stocktake Branch. |
| `inventory.InventoryBatches` (Central projection) | `inventory.StocktakeScopeLineBatchSnapshots` | 1:N | Central FK to the projected Branch batch; composite constraints prove same Branch/Product/base unit. |
| `inventory.WarehouseLocations` (Central projection) | `inventory.StocktakeScopeLineBatchSnapshots` | 1:N | Central FK to the projected Branch location; composite constraints prove same Branch/Warehouse. |
| `inventory.StocktakeVarianceDecisions` | `inventory.StocktakeVarianceDecisionAllocations` | 1:N | Central FK; allocation rows are immutable targets of one decision. |
| `inventory.StocktakeVarianceCases` | `inventory.StocktakeVarianceDecisionAllocations` | 1:N | Central composite FK; the allocation must belong to the same case and scope line as its decision. |
| `inventory.StocktakeScopeLines` | `inventory.StocktakeVarianceDecisionAllocations` | 1:N | Central FK; all allocations use the scope line's Product inventory base unit. |
| `inventory.StocktakeScopeLineBatchSnapshots` | `inventory.StocktakeVarianceDecisionAllocations` | 1:0..N | Optional Central composite FK; required for allocations to an existing batch and NULL for a new adjustment batch. |
| `inventory.InventoryBatches` (Central projection) | `inventory.StocktakeVarianceDecisionAllocations` | 1:0..N | Optional Central FK for decrease/increase of an existing batch; NULL for a new adjustment batch. |
| `inventory.WarehouseLocations` (Central projection) | `inventory.StocktakeVarianceDecisionAllocations` | 1:N | Central FK; every allocation targets a location in the stocktake Branch. |
| `inventory.StockTransferLines` (Central) | `inventory.StockTransferReceiptLines` (Central projection) | 1:N | Central-local FK through the approved transfer/line composite key. The Branch source receipt row keeps StockTransferId/StockTransferLineId as GUID correlations only; no Branch FK to Central transfer tables. |
| `inventory.StockTransferReceiptLines` (Branch source; Central projection) | `inventory.InventoryBatches` (Branch source; Central projection) | 1:1 | Branch-local FK to the destination Branch batch and Central-local FK to the projected Central batch; each accepted installment creates exactly one batch. |
| `inventory.StockTransferReceiptLines` (Branch source; Central projection) | `inventory.InventoryMovementLines` (Branch source; Central projection) | 1:1 | Branch-local FK to the exact BranchTransferIn movement line and Central-local FK to its synchronized movement-line projection; each installment and movement commit atomically at source. |
| `inventory.StocktakeVarianceDecisionAllocations` | `inventory.InventoryMovementLines` | 1:1 logical | Central decision allocation maps to one Branch adjustment movement line by stable source-allocation GUID; no cross-database FK. |
| `inventory.StocktakeVarianceDecisionAllocations` | `inventory.InventoryBatches` | 1:0..1 logical | A new adjustment batch records unique SourceStocktakeVarianceDecisionAllocationId; existing-batch allocations do not create a new batch. |
| `payments.Refunds` | `payments.RefundAttempts` | Reserved proposal only | No initial physical table or FK. TD-21 §5.3 / TD-32H §15.2 explicitly exclude it from the approved cash-only customer refund workflow until a separate provider-initiated reversal use case is approved. |



## 18. TD-23 / TD-32J Operations, Maintenance, Alerts and Reporting reconciliation — 2026-12-03

- ExpenseRequests → ExpenseExecutions is 1:0..1, with UNIQUE ExpenseRequestId. Expense approvals remain one-to-many immutable decisions; request/execution synchronization uses stable Branch operation identity.
- Maintenance work logs and costs originate in Central; operational-ready confirmation originates in Branch and is synchronized as evidence. Central alone closes the maintenance request.
- AlertRecipients → AlertDeliveries is 1:N where each row is one append-only attempt, uniquely sequenced by recipient and channel. AlertRecipients → AlertAcknowledgements is 1:0..1.
- AlertEvents are deduplicated by unique EventKey. ReportRunRecords are versioned execution records with correlation and protected output lifecycle metadata.

Cross-database references remain GUID correlations only. No new table or cross-database FK is introduced.

## 19. TD-32B / TD-32C / TD-32G / TD-32H physical relationship parity — 2026-12-03

The following local relationships make the newly completed physical table mappings explicit. Branch-originated records use same-database FKs in each database copy; no cross-database FK is created.

| Parent | Child | Cardinality | Boundary and enforcement |
|---|---|---|---|
| `catalog.Products` | `procurement.SupplierProductTerms` | 1:N | Central FK through ProductId; supplier/product terms remain separate from supplier-level return terms. |
| `catalog.ProductUnits` | `procurement.SupplierProductPrices` | 1:N | Central composite FK (ProductId, ProductUnitId); price quote must reference a unit belonging to the same product. |
| `catalog.ProductUnits` | `procurement.SupplierProductIdentifiers` | 1:0..N | Optional Central composite FK (ProductId, ProductUnitId); identifiers may be product-wide or specific to a selling/package unit. |
| `catalog.Products` | `procurement.PurchaseRequestLines` | 1:N | Local FK in Branch origin and Central copy. |
| `catalog.ProductUnits` | `procurement.PurchaseRequestLines` | 1:N | Local composite FK (ProductId, ProductUnitId) in Branch origin and Central copy. |
| `catalog.Products` | `procurement.PurchaseOrderLines` | 1:N | Central FK through ProductId. |
| `catalog.ProductUnits` | `procurement.PurchaseOrderLines` | 1:N | Central composite FK (ProductId, ProductUnitId). |
| `catalog.Products` | `procurement.SupplierInvoiceLines` | 1:N | Local FK in Branch registration and Central approval copy. |
| `catalog.ProductUnits` | `procurement.SupplierInvoiceLines` | 1:N | Local composite FK (ProductId, ProductUnitId) in Branch registration and Central approval copy. |
| `procurement.PurchaseOrders` | `procurement.PurchaseOrderRevisions` | 1:N | Central FK; unique (PurchaseOrderId, RevisionNumber). PurchaseOrders.CurrentRevisionNumber uses composite FK (PurchaseOrderId, CurrentRevisionNumber) to the revision alternate key. |
| `payments.Refunds` | `payments.RefundLines` | 1:N | Same database and authority as Refunds; SourceLineId is a polymorphic correlation GUID, not a universal FK. |
| `sales.SalesInvoiceDiscounts` | `sales.SalesInvoiceDiscountLineAllocations` | 1:N | Branch-local composite FK (SalesInvoiceDiscountId, SalesInvoiceId); Central projection uses the corresponding Central-local composite FK. |
| `sales.SalesInvoiceLines` | `sales.SalesInvoiceDiscountLineAllocations` | 1:N | Branch-local composite FK (SalesInvoiceLineId, SalesInvoiceId); Central projection uses the corresponding Central-local composite FK. Both FKs ensure the discount and allocated invoice line belong to the same invoice. |

| `procurement.PurchaseRequests` | `procurement.PurchaseRequestLines` | 1:N | Branch authority and Central workflow copy; each database has local header/line FK and composite alternate key (PurchaseRequestId, PurchaseRequestLineId) for same-request decision integrity. |
| `procurement.PurchaseRequests` | `procurement.PurchaseRequestDecisions` | 1:N | Central-local FK; decisions are append-only history. |
| `procurement.PurchaseRequestDecisions` / `procurement.PurchaseRequestLines` | `procurement.PurchaseRequestDecisionLines` | 1:N from each parent | Central composite FKs include PurchaseRequestId on both relationships, proving the decision and request line belong to the same request. |
| `procurement.Suppliers` / `procurement.PurchaseRequests` | `procurement.PurchaseOrders` | 1:N | Central-local Supplier FK and optional PurchaseRequest FK; a request may be fulfilled by multiple POs, and an authorized PO may have no request. |
| `procurement.PurchaseOrderRevisions` | `procurement.PurchaseOrders` | 1:0..1 current pointer | Central composite FK (PurchaseOrderId, CurrentRevisionNumber) to the revision alternate key; NULL only while Draft. |
| `procurement.PurchaseOrders` | `procurement.PurchaseReceipts` | 1:N | Central PO FK on synchronized copy; Branch PurchaseOrderId is a GUID correlation only. Exceptional Draft receipt intent may exist before approval; submission/physical acceptance is blocked until Central approval is applied. |
| `procurement.PurchaseReceipts` | `procurement.PurchaseReceiptLines` | 1:N | Branch authority and Central synchronized copy; each database has a local header/line FK and same-receipt alternate key. |
| `procurement.PurchaseReceiptDecisions` / `procurement.PurchaseReceiptLines` | `procurement.PurchaseReceiptDecisionLines` | 1:N from each parent | Central composite FKs include PurchaseReceiptId on both relationships, proving the decision and receipt line belong to the same receipt. |

The Procurement request/order/receiving relationships above were reconciled against TD-32C §18 on 2026-12-04. Branch-to-Central request/receipt identifiers remain correlations; every SQL FK listed is local to the database containing both rows. Composite helper-key FKs prevent decision lines from pointing across different request/receipt aggregates.

### 19.1 Status of historical relationship risks in §13

The older §13 list is retained as historical context. Its current disposition is:

1. **Product units/conversions — resolved:** TD-16 §3.7 and TD-32B §13.1 define one inventory base unit, effective-dated directed conversions, decimal(18,6) factors and composite From/To unit FKs. No inverse row is inferred.
2. **Inventory balance grain — resolved:** TD-18 and TD-32E §2 define Product + ProductUnit + WarehouseLocation + InventoryBatch as the operational grain, including non-expiry products.
3. **Reservation allocation — resolved:** TD-18 and TD-32E §4 require accepted reservations to allocate to exact Branch batch/location rows and serialize against POS stock issues.
4. **Excess receipt — resolved:** TD-17 and TD-32C define quarantine and Central approval before excess quantity can enter sellable Branch inventory.
5. **Invoice match tolerances — still open:** no numeric tolerance has been approved. Do not invent an automatic tolerance; discrepancies require the explicit Central resolution workflow in TD-17/TD-32C.
6. **Supplier payment allocations — resolved:** TD-17 and TD-32C §6 define same-supplier multi-invoice allocation, exact payment reconciliation and transactional outstanding-payable caps.
7. **Return inspection/disposition — resolved at design level:** TD-18, TD-20 and TD-32G define return inspection, disposition, batch cost lineage and cumulative quantity controls; SQL Server concurrency tests remain required.
8. **Stocktake freeze/recovery — resolved at design level:** TD-18 and TD-32E/32L/32M define scoped durable Branch locks, Central acknowledgements and recovery without timeout-based release.
9. **Projection identity — defined, final audit open:** TD-12 and TD-32A–TD-32M define source GUID identity, Central projection keys and local child FKs. The exact row-by-row verification of every projection field/key/version remains open.
10. **EF Core delete behavior — final audit open:** every FK must be checked for explicit restrict/no-action/cascade behavior. Financial, stock, audit, return, payment, synchronization and approval history must never be silently cascade-deleted.

### 19.2 Current next design sequence

1. Complete the row-by-row physical audit across all in-scope Central and Branch tables: columns/nullability, PK/alternate keys, local FK tuples, unique/filtered indexes, CHECK predicates, precision, rowversion, delete behavior, projection identity and transaction boundaries.
2. Reconcile all findings into TD-24 and the implementation register.
3. Obtain explicit final approval of the complete Central and Branch physical packages.
4. Only then implement the isolated persistence contexts/configurations, separate initial migrations and SQL Server 2025 integration tests.

The reserved `RefundAttempts` proposal remains excluded from the initial physical schema. None of these relationship reconciliations authorizes EF Core mappings, DbContexts, DDL or migrations.


## 14A. Supplier-return source identity and integrity relationships

The logical SupplierReturns → SupplierReturnLines relationship remains 1:N; SupplierReturns → SupplierReturnEvents remains 1:N; SupplierReturns → SupplierReturnSettlements remains 0..N. Each return line now has an enforced local provenance tuple: (InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) must identify one exact original Branch batch and its source receipt line. The Central synchronized copy uses (SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) against the Central InventoryBatches projection's source identity tuple. Both are same-database FKs only.

The Branch return quantity cap is transactional and batch-scoped. Active request quantities reserve stock until rejection/cancellation or physical handover; handover movement and status transition are atomic. Settlement confirmation requires supplier reference, confirmation timestamp and Central actor, with method-dependent amount nullability/positivity.

The Branch and Central `SupplierReturnLines` copies also enforce database-local composite ProductUnit FKs `(ProductId, ProductUnitId)` to their own ProductUnits catalogue. The batch-provenance tuple and named FK/index contracts are specified in TD-32C §20.2, TD-32E and TD-32L §§3.1/20; no cross-database FK is used.

## 20. Payments and Refunds relationship reconciliation — 2026-12-05

The following logical relationships make the payment/refund source graph explicit. Their notes preserve channel-specific ownership; a logical relationship does not by itself authorize a cross-database FK. The exact local FK/correlation matrix is enumerated in TD-32H §§16–17 and TD-32G §§18–19; all listed local method FKs use NO ACTION.

| Parent | Child | Cardinality | Boundary and notes |
|---|---|---|---|
| `payments.PaymentMethods` | `payments.PaymentTransactions` | 1:N | Required local NO ACTION FK in Central and Branch to each database's PaymentMethods authority/projection, using the stable `PaymentMethodId`; never use a cross-database FK. |
| `payments.PaymentTransactions` | `payments.RefundTenderAllocations` | 1:0..N | Each allocation identifies one original successful tender. Branch uses a local single-column FK; Central uses `(SourceBranchId, OriginalPaymentTransactionId)` → `(SourceBranchId, SourceRecordId)` on PaymentTransactions, covering Central authority and synchronized POS history without cross-database FKs. Per-tender cumulative caps apply. |
| `payments.Refunds` | `payments.RefundTenderAllocations` | 1:N | Each refund has one or more tender-allocation rows; the sum of allocated amounts equals RefundAmount. Branch uses RefundId FK; Central uses `(SourceBranchId, RefundId)` → `(SourceBranchId, SourceRecordId)` to bind the allocation to the correct Branch-scoped refund authority/projection. |
| `payments.PaymentMethods` | `payments.Refunds` | 1:N | `RefundPaymentMethodId` has a required local NO ACTION FK to the PaymentMethods authority/projection in the database owning the Refunds row. Original tender methods are derived from the PaymentTransactions referenced by RefundTenderAllocations; no singular OriginalPaymentMethodId is stored on Refunds. |
| `payments.Refunds` | `payments.RefundMethodExceptionRequests` | 1:0..N | Branch-origin request for Central approval of a cash refund when the original tender was electronic. RefundId is a local relationship only where the Refund aggregate exists in that same database; otherwise it is a correlation GUID. |
| `payments.PaymentMethods` | `payments.RefundMethodExceptionRequests` | 1:N | `RequestedRefundMethodId` has a required local NO ACTION FK in Branch and in the Central review copy to each database's PaymentMethods authority/projection. The request evaluates all original methods through its RefundTenderAllocations; it does not persist one OriginalPaymentMethodId. |
| `payments.RefundMethodExceptionDecisions` | `payments.Refunds` | 1:0..N logical | Refunds.ExceptionDecisionId identifies the Central approval decision. Central-owned Refunds may reference the local decision; Branch POS Refunds retain the Central decision GUID as correlation only. |
| `payments.PaymentMethods` | `payments.RefundMethodExceptionDecisions` | 1:0..N | Nullable Central-local NO ACTION FK on `ApprovedRefundMethodId`; populated only when the decision approves a specific refund method. |
| `payments.PaymentTransactions` | `payments.PaymentReconciliationLines` | 1:0..N logical | PaymentReconciliationLines.PaymentTransactionId identifies a Central online transaction when matched; unmatched provider rows may leave it NULL. A nullable Central-local NO ACTION FK is specified in TD-32H §16.1. |
| `auth.Users` | `payments.PaymentProviders` | 1:N | Central PaymentProviders.CreatedByUserId is a required Central user FK with NO ACTION. |
| `auth.Users` | `payments.PaymentReconciliations` | 1:0..N | Central ReviewedByUserId is nullable and references the Central reviewer when present. |
| `auth.Users` | `payments.RefundMethodExceptionDecisions` | 1:N | Central DecidedByUserId is a required human decision actor FK. |
| `auth.Users` | `payments.Refunds` | 1:0..N | Central-owned OnlineOrderCancellation refunds use RequestedByUserId; Branch POS history uses a separate RequestedByEmployeeId field. |
| `org.Employees` | Central `payments.PaymentTransactions` | 1:0..N | ConfirmedByEmployeeId is populated only for synchronized POS history; Central online rows leave it NULL. |
| `org.Employees` | Central `payments.Refunds` | 1:0..N | RequestedByEmployeeId identifies Branch POS refund provenance in the Central history copy; online cancellation refunds use RequestedByUserId. |
| `org.Employees` | Central `payments.RefundMethodExceptionRequests` | 1:N | RequestedByEmployeeId preserves the Branch-origin employee actor in the Central review copy. |
| `payments.Refunds` | `payments.RefundLines` | 1:N | Same authority/database as the Refund aggregate; SourceLineId is resolved from the parent refund's SourceType and remains polymorphic correlation data, not a universal FK. |
| `online.Orders` | `payments.Refunds` | 1:0..N | Central `OnlineOrderCancellation=4` refunds retain the OrderId as the typed source; require the approved OrderCancellationRequests/Decisions workflow and same Branch scope. This is a logical typed relationship, not a universal FK on Refunds.SourceTransactionId. |
| `online.OrderLines` | `payments.RefundLines` | 1:0..N | For OnlineOrderCancellation=4 only, SourceLineId resolves to an OrderLine included in the approved OrderCancellationDecisionLines for the same order; other Refunds.SourceType values use their own typed source resolver. |

Split-tender refund representation is approved as one Refund aggregate plus `RefundTenderAllocations` child rows. `RefundLines` remain source-line allocations and must never be treated as payment-tender allocations. Central payment and refund history uses Branch-scoped `(SourceBranchId, SourceRecordId)` alternate keys; exact physical FKs are enumerated in TD-32H §17 and TD-32G §§18–19. OnlineOrderReturn remains a reserved, unsupported first-release source until its OrderReturns header/line model is approved.

All local FKs, once approved, use NO ACTION. Cross-database source IDs, Central approval commands and Branch-origin copies remain stable GUID correlations only.
