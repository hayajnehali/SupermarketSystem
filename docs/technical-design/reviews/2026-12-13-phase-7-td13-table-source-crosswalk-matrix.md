# Phase 7 — TD-13 Table-to-Source Crosswalk Matrix

**Baseline:** TD-13 and TD-41–TD-51 at master during Phase 7 review (2026-12-13).
**Purpose:** Exact inventory-to-source navigation matrix, with each table's original batch-level logical/physical source reference. This is not a field-level approval or a claim that every physical property has passed final sign-off.

**Counts:** 228 unique named TD-13 rows = 227 active inventory entries + one excluded `payments.RefundAttempts` proposal. The 227 active entries comprise 226 in-scope physical tables + one deferred non-physical `operations.PayrollTrackingRecords` placeholder. The eleven audit-batch crosswalks cover all 228 named rows exactly once, including the excluded proposal.

| TD-13 table | Recorded placement / authority | Logical source | Batch physical source / ownership note | Audit batch | Disposition |
|---|---|---|---|---|---|
| `auth.Users` | C | TD-15 | TD-32A §3.1; Central Identity authority | TD41 | Physical table — row-level final approval pending |
| `auth.UserRoles` | C | TD-15 | TD-32A §3.2; Central; references the existing `org.Roles` catalogue | TD41 | Physical table — row-level final approval pending |
| `auth.LoginAttempts` | C | TD-15 | TD-32A §3.3; Central append-only authentication history | TD41 | Physical table — row-level final approval pending |
| `auth.CustomerSessions` | C | TD-15 | TD-32A §8.1; Central customer-session persistence; separate from employee sessions | TD41 | Physical table — row-level final approval pending |
| `org.Branches` | C | TD-15 | TD-15 §3.1; TD-32A §14.6; Central branch master | TD41 | Physical table — row-level final approval pending |
| `org.Employees` | C | TD-15 | TD-15 §3.2; TD-32A §§14.4, 14.6; Central employee profile; unique required Identity UserId | TD41 | Physical table — row-level final approval pending |
| `org.EmployeeBranchAssignments` | C | TD-15 | TD-15 §3.3; TD-32A §14.6; Central effective-dated assignment history | TD41 | Physical table — row-level final approval pending |
| `org.Roles` | C | TD-15 | TD-15 §3.4; TD-32A §§14.3, 14.6; Central RBAC catalogue and the single IdentityRole<Guid> store | TD41 | Physical table — row-level final approval pending |
| `org.Permissions` | C | TD-15 | TD-15 §3.4; TD-32A §14.6; Central permission catalogue | TD41 | Physical table — row-level final approval pending |
| `org.RolePermissions` | C | TD-15 | TD-15 §3.5; TD-32A §14.6; Central role-permission relationship | TD41 | Physical table — row-level final approval pending |
| `org.EmployeePermissionGrants` | C | TD-15 | TD-15 §3.6; TD-32A §14.6; Central employee-specific permission changes | TD41 | Physical table — row-level final approval pending |
| `org.RegisteredDevices` | C authoritative; B approved snapshot via `org.BranchAccessSnapshotDevices` | TD-15 | TD-15 §3.7; TD-32A §§14.2, 14.4, 14.6; Central device authority; Branch receives a separate approved snapshot | TD41 | Physical table — row-level final approval pending |
| `org.EmployeeSessions` | C authoritative; B local state via `org.BranchEmployeeSessions` | TD-15 | TD-15 §3.8; TD-32A §§14.1, 14.2, 14.4, 14.6; Central employee-session authority | TD41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshots` | B | TD-15 | TD-15 §3.9; TD-32D §2.1; Branch-local approved snapshot header | TD41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotEmployees` | B | TD-15 | TD-15 §3.10; TD-32D §2.2; Branch-local employee authorization snapshot | TD41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotPermissions` | B | TD-15 | TD-15 §3.10; TD-32D §§2.3, 9; Branch-local final permission results | TD41 | Physical table — row-level final approval pending |
| `org.RuntimePolicies` | C | TD-15 | TD-15 §3.11; TD-32A §§14.4, 14.6; Central runtime-policy authority | TD41 | Physical table — row-level final approval pending |
| `org.BranchRuntimePolicies` | B projection of C | TD-15 | TD-15 §3.12; TD-32D §4; Branch-local projection of Central policies | TD41 | Physical table — row-level final approval pending |
| `catalog.ProductCategories` | C; B read-only projection | TD-16 §3.1 | TD-32B §§2.8, 10, 14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductBranchAvailability` | C; B read-only projection | TD-16 §3.4 | TD-32B §§11.1, 14 | TD42 | Physical table — row-level final approval pending |
| `catalog.Brands` | C; B read-only projection | TD-16 §3.2 | TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.Countries` | C; B read-only projection | TD-16 §3.2 | TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductRequests` | B request origin; C approval authority | TD-16 §3.11 | TD-32B §2.6 and §14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductRequestLines` | B request origin; C approval authority (same as ProductRequests) | TD-16 §3.11 | TD-32B §14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductRequestDecisions` | C | TD-16 §3.11 | TD-32B §§11.1, 14 | TD42 | Physical table — row-level final approval pending |
| `catalog.Products` | C; B read-only projection | TD-16 §3.3 | TD-32B §§2.1, 14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductBarcodes` | C; B read-only projection | TD-16 §3.5 | TD-32B §§2.2, 11.1, 14 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductUnits` | C; B read-only projection | TD-16 §3.6 | TD-32B §§2.3, 2.3.1, 14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductUnitConversions` | C; B read-only projection | TD-16 §3.7 | TD-32B §§13.1, 14 | TD42 | Physical table — row-level final approval pending |
| `catalog.CompositeProductComponents` | C; B read-only projection | TD-16 §3.8 | TD-32B §§13.2, 14 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductAttributeDefinitions` | C; B read-only projection | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §3 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductAttributes` | C; B read-only projection | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §§3, 4, 8 | TD42 | Physical table — row-level final approval pending |
| `catalog.ProductMedia` | C; B read-only projection or media reference | TD-16 §3.10 | TD-32B §§2.5, 11.1, 12, 14; TD-32K §§3, 8 | TD42 | Physical table — row-level final approval pending |
| `procurement.Suppliers` | C | TD-17 §3.1 | TD-32C §17.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierContacts` | C | TD-17 §3.2 | TD-32C §15.6 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductTerms` | C | TD-17 §3.3 | TD-32C §15.7 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnTerms` | C | TD-17 §3.4 | TD-32C §17.2 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductPrices` | C | TD-13 §3.3 (inventory entry); TD-17 §3.3 | TD-32C §15.2 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductIdentifiers` | C | TD-13 §3.3 (inventory entry); TD-17 §3.3 | TD-32C §15.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequests` | C authoritative workflow; B request origin/projection | TD-17 §4.1 | TD-32C §18.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestLines` | C authoritative workflow; B request origin/projection (same as PurchaseRequests) | TD-13 §3.3 (inventory entry); TD-17 §4.1 | TD-32C §15.3 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestDecisions` | C | TD-17 §4.2 | TD-32C §18.2 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestDecisionLines` | C | TD-13 §3.3 (inventory entry); TD-17 §4.2 | TD-32C §18.3 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrders` | C | TD-17 §5.1 | TD-32C §18.4 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrderLines` | C | TD-17 §5.2 | TD-32C §15.8 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceipts` | B execution record; C synchronized projection | TD-17 §6.1 | TD-32C §18.5 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptLines` | B execution record; C synchronized projection (same as PurchaseReceipts) | TD-17 §6.2 | TD-32C §18.6 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptDecisions` | C | TD-17 §6.3 | TD-32C §18.7 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptDecisionLines` | C | TD-13 §3.3 (inventory entry); TD-17 §6.3 | TD-32C §18.8 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoices` | B registration; C approval authority | TD-17 §7.1 | TD-32C §19.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | TD-13 §3.3 (inventory entry); TD-17 §7.1 | TD-32C §15.4 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceMatchLines` | C | TD-17 §7.2 | TD-32C §19.2 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceDiscrepancies` | C | TD-17 §7.3 | TD-32C §19.3 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceDueDates` | C | TD-17 §7.4 | TD-32C §15.9 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierPayments` | C | TD-13 §3.3 (inventory entry); TD-17 §7.4 | TD-32C §6.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrderRevisions` | C | TD-13 §3.3 inventory addition | TD-32C §10.3 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | TD-17 §8.1 | TD-32C §20.1 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnLines` | C approval workflow; B execution record/projection (same as SupplierReturns) | TD-13 §3.3 (inventory entry); TD-17 §8.1 | TD-32C §20.2 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | TD-17 §8.2 | TD-32C §20.3 | TD43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnSettlements` | C | TD-17 §8.3 | TD-32C §20.4 | TD43 | Physical table — row-level final approval pending |
| `inventory.Warehouses` | B; C synchronized reference/projection | TD-18 §3.1 | TD-32L §3.5 | TD44 | Physical table — row-level final approval pending |
| `inventory.WarehouseLocations` | B; C required synchronized reference projection | TD-18 §3.2 | TD-32L §3.5 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryBatches` | B authoritative; C projection | TD-18 §4.1 | TD-32E §§2, 7, 13; TD-32L §§3.1, 10.5, 19, 20 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryBalances` | B authoritative; C read-only projection | TD-18 §4.2 | TD-32E §3; TD-32L §3.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | TD-18 §5.1 | TD-32E §3; TD-32L §3.2 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryMovementLines` | B authoritative; C synchronized history (same as InventoryMovements) | TD-18 §5.2 | TD-32E §3; TD-32L §3.2 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | TD-18 §6.1 | TD-32E §4; TD-32M §§2, 2.1; TD-32L §3.4 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockReservationAllocations` | B | TD-18 §6.2 | TD-32E §4 | TD44 | Physical table — row-level final approval pending |
| `inventory.Stocktakes` | C | TD-18 §7.1 | TD-32L §4.1 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeScopeLines` | C | TD-18 §7.2 | TD-32L §4.2 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | TD-18 §7.6 | TD-32M §3.2; TD-32L §4.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | TD-13 §3.4 (inventory entry); TD-18 §7.5 | TD-32L §4.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeLocks` | B | TD-13 §3.4 (inventory entry); TD-18 §7.5 | TD-32E §5 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeAssignments` | C | TD-18 §7.3 | TD-32L §4.4 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeLines` | C | TD-13 §3.4 (inventory entry); TD-18 §7.3 | TD-32L §4.5 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeRecounts` | C | TD-18 §7.4 | TD-32L §4.5 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceCases` | C | TD-13 §3.4 (inventory entry); TD-18 §7.4 | TD-32L §4.6 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceDecisions` | C | TD-13 §3.4 (inventory entry); TD-18 §7.4 | TD-32L §4.6 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceDecisionAllocations` | C | TD-18 §7.7 | TD-32M §4.1; TD-32L §4.6 | TD44 | Physical table — row-level final approval pending |
| `inventory.StocktakeSessionEvents` | C | TD-18 §7.5 | TD-32L §4.6 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockTransfers` | C | TD-18 §8.1 | TD-32L §5.1 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockTransferLines` | C | TD-13 §3.4 (inventory entry); TD-18 §8.1 | TD-32L §5.2; TD-32M §5.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockTransferReceiptLines` | B authoritative; C synchronized projection | TD-18 §8.3 | TD-32M §§5.1, 5.2; TD-32L §5.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | TD-18 §8.2 | TD-32L §5.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockTransferEvents` | C | TD-13 §3.4 (inventory entry); TD-18 §8.1 | TD-32L §5.3 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryQuarantines` | B authoritative; C projection | TD-18 §9.1 | TD-32E §6; TD-32L §§3.4, 18 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | TD-18 §9.2 | TD-32L §§3.4, 18 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalRequestLines` | B request origin; C approval authority (same as InventoryDisposalRequests) | TD-13 §3.4 (inventory entry); TD-18 §9.2 | TD-32L §3.4 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalDecisions` | C | TD-18 §9.3 | TD-32L §§3.4, 18 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalDecisionLines` | C | TD-13 §3.4 (inventory entry); TD-18 §9.3 | TD-32L §§3.4, 13 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | TD-18 §9.4 | TD-32E §6; TD-32L §§3.4, 13 | TD44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalLines` | B execution fact; C synchronized record (same as InventoryDisposals) | TD-13 §3.4 (inventory entry); TD-18 §9.4 | TD-32L §§3.4, 13 | TD44 | Physical table — row-level final approval pending |
| `inventory.ReorderPolicies` | C policy; B approved local projection | TD-18 §9.5 | TD-32L §§6.1, 13 | TD44 | Physical table — row-level final approval pending |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | TD-13 §3.4 (inventory entry); TD-18 §9.5 | TD-32L §§6.2, 13, 18 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | TD-18 §9.6 | TD-32L §§6.3, 13, 18 | TD44 | Physical table — row-level final approval pending |
| `inventory.StockIncreaseRequestDecisions` | C | TD-13 §3.4 (inventory entry); TD-18 §9.6 | TD-32L §§6.3, 13, 18 | TD44 | Physical table — row-level final approval pending |
| `pricing.PriceVersions` | C; B approved version projection | TD-19 §3.1 | TD-32F §§1, 2, 8, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.BranchPricingSnapshots` | B | TD-19 §3.3 | TD-32F §§1, 8, 13, 15 | TD45 | Physical table — row-level final approval pending |
| `pricing.ProductPrices` | C; B approved price projection | TD-19 §3.2 | TD-32F §§2, 8, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.PromotionVersions` | C; B approved version projection | TD-19 §4.1 | TD-32F §§1, 8, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.Promotions` | C; B approved promotion projection | TD-19 §4.2 | TD-32F §§3, 4, 5, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.PromotionConditions` | C; B projection | TD-19 §4.3 | TD-32F §§3, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.PromotionRewards` | C; B projection | TD-19 §4.4 | TD-32F §§4, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.Coupons` | C; B projection only if required for local validation | TD-19 §5.1 | TD-32F §§5, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | TD-19 §5.3 | TD-32F §§7, 8, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | TD-19 §5.2 | TD-32F §§7, 8, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `sales.CashierShifts` | B authoritative; C synchronized history | TD-20 §3.1 | TD-32G §§4, 8, 13, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | TD-20 §3.3 | TD-32G §§4, 8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SuspendedSales` | B | TD-20 §4.1 | TD-32G §§8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SuspendedSaleLines` | B | TD-13 §3.6 (inventory entry); TD-20 §4.1 | TD-32G §18 | TD46 | Physical table — row-level final approval pending |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | TD-20 §3.2 | TD-32G §§4, 8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | TD-20 §5.2 | TD-32G §§2, 3, 5, 8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | TD-20 §5.3 | TD-32G §§5, 8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | TD-20 §5.4 | TD-32G §§5, 8, 14, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | TD-20 §5.5 | TD-32G §§8, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceDiscountLineAllocations` | B authoritative; C immutable synchronized history | TD-20 §5.5.1; added to TD-13 in this audit | TD-32G §17 | TD46 | Physical table — row-level final approval pending |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | TD-20 §6.1 | TD-32G §§7, 16, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.InvoiceCancellationDecisions` | C | TD-20 §6.2 | TD-32G §§7, 16, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | TD-20 §5.6 | TD-32G §§8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | TD-13 §3.6 (inventory entry); TD-20 §5.6 | TD-32G §§8, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturns` | B authoritative; C synchronized history | TD-20 §7.1 | TD-32G §§6, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturnLines` | B authoritative; C synchronized history (same as SalesReturns) | TD-20 §7.1 | TD-32G §§6, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | TD-20 §7.2 | TD-32G §§6, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturnExceptionDecisions` | C | TD-20 §7.5 | TD-32G §§6, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | TD-20 §7.3 | TD-32G §§6.2, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | TD-20 §7.4 | TD-32G §§6.2, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | TD-20 §7.6 | TD-32G §§6, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.InvoiceSequences` | B authoritative | TD-20 §5.1 | TD-32G §§2, 8 | TD46 | Physical table — row-level final approval pending |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | TD-20 §5.7 | TD-32G §§8, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `sales.InvoicePrintRecords` | B | TD-20 §5.8 | TD-32G §§8, 15, 18 | TD46 | Physical table — row-level final approval pending |
| `payments.PaymentProviders` | C | TD-21 §3.1 | TD-32H §§2.1, 11, 13 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderAccounts` | C | TD-21 §3.1.1 | TD-32H §§2.1, 11, 13 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderConfigurations` | C | TD-21 §3.2 | TD-32H §§2.2, 11, 13 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentMethods` | C; B approved configuration projection | TD-21 §3.3 | TD-32H §§2.1, 11, 13, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | TD-21 §4.1 | TD-32H §§2.2, 4, 12, 13, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentAttempts` | C for online provider attempts | TD-21 §4.2 | TD-32H §§2.2, 3, 11, 13 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderEvents` | C | TD-21 §4.3 | TD-32H §§2.1, 3, 11, 13, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | TD-21 §5.1 | TD-32H §§5, 6, 13, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.RefundExecutions` | B | TD-21 §5.5 | TD-32H §§10, 13, 16; TD-32G §18 | TD47 | Physical table — row-level final approval pending |
| `payments.RefundLines` | C authority for Online; B authority for POS with read-only Central synchronized copy (same as Refunds) | TD-21 §5.2 | TD-32H §§8, 15.1, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.RefundTenderAllocations` | C authority for Online; B authority for POS with read-only Central synchronized copy (same as Refunds) | TD-21 §5.2A | TD-32H §17.3; Central composite and Branch local FK mappings specified | TD47 | Physical table — row-level final approval pending |
| `payments.RefundAttempts` | Excluded from first release; reserved proposal only | TD-21 §5.3 proposal | TD-32H §15.2 — explicitly excluded from first-release physical schema | TD47 | Excluded first-release proposal — do not create without new decision |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | TD-21 §5.4 | TD-32H §§9, 13, 16; physical method-column adjustment pending | TD47 | Physical table — row-level final approval pending |
| `payments.RefundMethodExceptionDecisions` | C | TD-13 §3.7 (inventory entry); TD-21 §5.4 | TD-32H §§9, 13, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentReconciliations` | C | TD-21 §6.1 | TD-32H §§7, 11, 16 | TD47 | Physical table — row-level final approval pending |
| `payments.PaymentReconciliationLines` | C | TD-21 §6.2 | TD-32H §§7, 16 | TD47 | Physical table — row-level final approval pending |
| `online.Carts` | C | TD-22 §3.1 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.CartLines` | C | TD-22 §3.1 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.Orders` | C authoritative; assigned B operational projection | TD-22 §3.2 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.OrderLines` | C authoritative; assigned B projection | TD-22 §3.2 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.OrderStatusHistory` | C | TD-22 §3.3 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | TD-22 §4.1 | TD-32I §§2.2, 5, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | TD-22 §4.2 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.DeliveryCities` | C | TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.DeliveryAreas` | C | TD-13 §3.8 (inventory entry); TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.DeliveryFeeRules` | C | TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.FreeDeliveryRules` | C | TD-13 §3.8 (inventory entry); TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.StorePolicies` | C | TD-22 §4.4 | TD-32I §§2.2, 8.1 | TD48 | Physical table — row-level final approval pending |
| `online.OrderCancellationRequests` | C | TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | Physical table — row-level final approval pending |
| `online.OrderCancellationDecisions` | C | TD-13 §3.8 (inventory entry); TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | Physical table — row-level final approval pending |
| `online.OrderCancellationDecisionLines` | C | TD-13 §3.8 (inventory entry); TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | Physical table — row-level final approval pending |
| `online.OrderNotifications` | C | TD-22 §6.1 | TD-32I §8.2 | TD48 | Physical table — row-level final approval pending |
| `online.NotificationDeliveryAttempts` | C | TD-13 §3.8 (inventory entry); TD-22 §6.1 | TD-32I §8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§3.2, 8 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptionDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickingSessions` | B | TD-22 §9.1 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickingLines` | B | TD-13 §3.9 (inventory entry); TD-22 §9.1 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickingLineScans` | B | TD-22 §9.2 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryShiftCoordinators` | C | TD-22 §10.1 | TD-32I §§2.4, 8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | TD-22 §10.2 | TD-32I §§2.4, 8.2 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | TD-22 §10.3 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | TD-22 §11.2 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.FailedDeliveryReturnLines` | B execution fact; C synchronized record (same as FailedDeliveryReturns) | TD-13 §3.9 (inventory entry); TD-22 §11.2 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | TD-13 §3.9 (inventory entry); TD-22 §11.2 | TD-32I §§3.2, 8.4, 8.5 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | TD-22 §11.1 | TD-32I §§3.2, 8.4 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickupRetentionPolicies` | C | TD-22 §12.1 | TD-32I §§2.4, 8.3 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickupNonCollectionCases` | C | TD-22 §12.2 | TD-32I §§2.4, 8.3 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.PickupNonCollectionDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §12.2 | TD-32I §§2.4, 8.3 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryDisputes` | C | TD-22 §11.3 | TD-32I §§2.4, 8.3 | TD48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryDisputeDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §11.3 | TD-32I §§2.4, 8.3 | TD48 | Physical table — row-level final approval pending |
| `crm.Customers` | C authoritative; B restricted local projection | TD-22 §2.1 | TD-32I §§2.1, 8.1 | TD49 | Physical table — row-level final approval pending |
| `crm.CustomerPhoneVerifications` | C | TD-22 §2.2 | TD-32I §§2.1, 8.1, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.CustomerDuplicateResolutions` | C | TD-22 §2.3 | TD-32I §§2.1, 8.1, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.LoyaltyProgramRules` | C | TD-22 §7.1 | TD-32I §§2.3, 7, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | TD-22 §7.2 | TD-32I §§2.3, 8.3, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | TD-22 §7.3 | TD-32I §§2.3, 4, 8.3, 8.5, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointLots` | C | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointLotAllocations` | C | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.CustomerComplaints` | C | TD-22 §8.1 | TD-32I §§2.3, 7, 8.3, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.ComplaintActions` | C | TD-13 §3.10 (inventory entry); TD-22 §8.2 | TD-32I §§2.3, 8.3, 8.5, 15 | TD49 | Physical table — row-level final approval pending |
| `crm.ComplaintAssignments` | C | TD-22 §8.2 | TD-32I §§2.3, 4, 8.3, 8.5 | TD49 | Physical table — row-level final approval pending |
| `operations.ExpenseCategories` | C | TD-23 §3.1 | TD-32J §§2, 10, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.ExpenseRequests` | B request origin; C approval authority | TD-23 §3.2 | TD-32J §§2, 10, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.ExpenseRequestDocuments` | B source metadata; C synchronized reference projection | TD-23 §3.3 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.ExpenseApprovals` | C | TD-23 §3.4 | TD-32J §§2, 10, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | TD-23 §3.5 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.PayrollTrackingRecords` | C | TD-23 §4.1 | **Deferred placeholder only** — no approved columns, supporting tables, DDL or migration | TD50 | Deferred non-physical placeholder — no table definition |
| `operations.CashDeposits` | C | TD-23 §5.1 | TD-32J §§2, 10, 13.1 | TD50 | Physical table — row-level final approval pending |
| `operations.CashDepositLines` | C | TD-23 §5.2 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintainableAssets` | C master; B local reference | TD-23 §6.1 | TD-32J §§3, 12, 13.2 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | TD-23 §6.2 | TD-32J §§3, 10, 13.2 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceAssignments` | C | TD-23 §6.3 | TD-32J §§3, 10, 12, 13.2 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | TD-23 §6.4 | TD-32J §§3, 10, 12, 13.2, 14.1–14.2 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | TD-23 §6.5 | TD-32J §§3, 10, 12.1, 13.2 | TD50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceRequestEvents` | C | TD-13 §3.11 (inventory entry); TD-23 §6.5 | TD-32J §§3, 10, 13.2 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertDefinitions` | C | TD-23 §7.1 | TD-32J §§4, 10, 13.3 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | TD-23 §7.2 | TD-32J §§4, 10, 12, 13.3 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertRecipients` | C | TD-23 §7.3 | TD-32J §§4, 10, 13.3 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertDeliveries` | C | TD-23 §7.4 | TD-32J §§4, 10, 12, 13.3 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertAcknowledgements` | C | TD-23 §7.5 | TD-32J §§4, 10, 12, 13.3 | TD50 | Physical table — row-level final approval pending |
| `alerts.AlertActions` | C | TD-13 §3.12 (inventory entry); TD-23 §7.5 | TD-32J §§4, 10, 13.3 | TD50 | Physical table — row-level final approval pending |
| `audit.AuditEntries` | C and B local | TD-23 §8.1 | TD-32J §§5, 9, 13.4 | TD50 | Physical table — row-level final approval pending |
| `audit.AuditChangeDetails` | C and B local | TD-23 §8.1 | TD-32J §§5, 9, 13.4 | TD50 | Physical table — row-level final approval pending |
| `audit.SecurityEvents` | C; B security events synchronized | TD-23 §8.2 | TD-32J §§5, 9, 13.4 | TD50 | Physical table — row-level final approval pending |
| `audit.SecurityEventReviews` | C | TD-23 §8.2 | TD-32J §§5, 9, 13.4 | TD50 | Physical table — row-level final approval pending |
| `reporting.ReportRunRecords` | C, optional | TD-23 §9 | TD-32J §6 | TD50 | Physical table — row-level final approval pending |
| `sync.OutboxMessages` | C+B | TD-10 §3 | TD-12 §3.1; Central + each Branch | TD51 | Physical table — row-level final approval pending |
| `sync.InboxMessages` | C+B | TD-10 §4 | TD-12 §3.2; Central + each Branch | TD51 | Physical table — row-level final approval pending |
| `sync.ProcessedOperations` | C+B | TD-10 §5 | TD-12 §3.3; Central + each Branch | TD51 | Physical table — row-level final approval pending |
| `sync.BranchCommands` | C only | TD-10 §6 | TD-12 §3.4; Central only | TD51 | Physical table — row-level final approval pending |
| `sync.SyncCheckpoints` | C+B | TD-10 §7 | TD-12 §3.5; Central + each Branch | TD51 | Physical table — row-level final approval pending |
| `procurement.SupplierPaymentAllocations` | C | TD-13 §3.3 inventory addition; TD-17 §7.4 payment model | TD-32C §6.2 | TD43 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotDevices` | B | TD-15 | TD-32D §§2.4, 8; Branch-local device-validation projection | TD41 | Physical table — row-level final approval pending |
| `org.BranchEmployeeSessions` | B | TD-15 | TD-32D §3.1; Branch-local offline session state | TD41 | Physical table — row-level final approval pending |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | TD-19 §5.4; TD-13 inventory addition | TD-32F §§6.1, 11, 12, 13 | TD45 | Physical table — row-level final approval pending |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | TD-19 §5.5; TD-13 inventory addition | TD-32F §§6.2, 11, 12, 13 | TD45 | Physical table — row-level final approval pending |

## Review boundary

- The 228/228 exact match proves inventory-to-audit source coverage with no missing, extra or duplicate table names.
- Each row preserves the logical/physical section reference recorded by its bounded audit batch; the module-level physical supplement family is identifiable from the schema prefix.
- It does not replace inspection of every column, nullability, PK/alternate key, ordered FK tuple, unique/filtered index, CHECK predicate, SQL precision/scale, default, rowversion, delete action, source/projection key or transaction/concurrency invariant.
- The final Central and Branch approval records must be separate and must reference this matrix plus detailed review evidence.
- No EF Core, DbContexts, DDL or migrations are authorized until those approvals are recorded.