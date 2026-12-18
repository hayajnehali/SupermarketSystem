# Central Physical Schema Approval Package

**Package status:** Owner-approved 2026-12-18 for local Phase 9 EF Core configuration work.
**Scope:** 210 physical-table placements. Tables stored in both databases are listed in both packages.
**Decision boundary:** This closes Central/Branch schema approval for local Phase 9 only. Production readiness, Offline verifier enablement, migrations and production DDL are outside this approval.

## Table evidence register

Field-level detail: see `central-column-source-register.csv`. Audit results and the only documented field refinement are in `column-field-audit-results.md`. Cross-table relationship/findings evidence is recorded in TD-14, TD-32A–TD-32M and TD-52 §§2–18.

| Physical table | TD-13 placement | Logical source | Physical source | Batch | Extracted fields | Audit disposition |
|---|---|---|---|---|---:|---|
| `auth.Users` | C | TD-15 | TD-32A §3.1; Central Identity authority | TD41 | 21 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `auth.UserRoles` | C | TD-15 | TD-32A §3.2; Central; references the existing `org.Roles` catalogue | TD41 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `auth.LoginAttempts` | C | TD-15 | TD-32A §3.3; Central append-only authentication history | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `auth.CustomerSessions` | C | TD-15 | TD-32A §8.1; Central customer-session persistence; separate from employee sessions | TD41 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.Branches` | C | TD-15 | TD-15 §3.1; TD-32A §14.6; Central branch master | TD41 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.Employees` | C | TD-15 | TD-15 §3.2; TD-32A §§14.4, 14.6; Central employee profile; unique required Identity UserId | TD41 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.EmployeeBranchAssignments` | C | TD-15 | TD-15 §3.3; TD-32A §14.6; Central effective-dated assignment history | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.Roles` | C | TD-15 | TD-15 §3.4; TD-32A §§14.3, 14.6; Central RBAC catalogue and the single IdentityRole<Guid> store | TD41 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.Permissions` | C | TD-15 | TD-15 §3.4; TD-32A §14.6; Central permission catalogue | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.RolePermissions` | C | TD-15 | TD-15 §3.5; TD-32A §14.6; Central role-permission relationship | TD41 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.EmployeePermissionGrants` | C | TD-15 | TD-15 §3.6; TD-32A §14.6; Central employee-specific permission changes | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.RegisteredDevices` | C authoritative; B approved snapshot via `org.BranchAccessSnapshotDevices` | TD-15 | TD-15 §3.7; TD-32A §§14.2, 14.4, 14.6; Central device authority; Branch receives a separate approved snapshot | TD41 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.EmployeeSessions` | C authoritative; B local state via `org.BranchEmployeeSessions` | TD-15 | TD-15 §3.8; TD-32A §§14.1, 14.2, 14.4, 14.6; Central employee-session authority | TD41 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.RuntimePolicies` | C | TD-15 | TD-15 §3.11; TD-32A §§14.4, 14.6; Central runtime-policy authority | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `org.BranchRuntimePolicies` | B projection of C | TD-15 | TD-15 §3.12; TD-32D §4; Branch-local projection of Central policies | TD41 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductCategories` | C; B read-only projection | TD-16 §3.1 | TD-32B §§2.8, 10, 14; TD-32K §3 | TD42 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductBranchAvailability` | C; B read-only projection | TD-16 §3.4 | TD-32B §§11.1, 14 | TD42 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.Brands` | C; B read-only projection | TD-16 §3.2 | TD-32K §3 | TD42 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.Countries` | C; B read-only projection | TD-16 §3.2 | TD-32K §3 | TD42 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductRequests` | B request origin; C approval authority | TD-16 §3.11 | TD-32B §2.6 and §14; TD-32K §3 | TD42 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductRequestLines` | B request origin; C approval authority (same as ProductRequests) | TD-16 §3.11 | TD-32B §14; TD-32K §3 | TD42 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductRequestDecisions` | C | TD-16 §3.11 | TD-32B §§11.1, 14 | TD42 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.Products` | C; B read-only projection | TD-16 §3.3 | TD-32B §§2.1, 14; TD-32K §3 | TD42 | 18 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductBarcodes` | C; B read-only projection | TD-16 §3.5 | TD-32B §§2.2, 11.1, 14 | TD42 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductUnits` | C; B read-only projection | TD-16 §3.6 | TD-32B §§2.3, 2.3.1, 14; TD-32K §3 | TD42 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductUnitConversions` | C; B read-only projection | TD-16 §3.7 | TD-32B §§13.1, 14 | TD42 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.CompositeProductComponents` | C; B read-only projection | TD-16 §3.8 | TD-32B §§13.2, 14 | TD42 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductAttributeDefinitions` | C; B read-only projection | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §3 | TD42 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductAttributes` | C; B read-only projection | TD-16 §3.9 | TD-32B §§2.4, 5, 14; TD-32K §§3, 4, 8 | TD42 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `catalog.ProductMedia` | C; B read-only projection or media reference | TD-16 §3.10 | TD-32B §§2.5, 11.1, 12, 14; TD-32K §§3, 8 | TD42 | 16 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.Suppliers` | C | TD-17 §3.1 | TD-32C §17.1 | TD43 | 17 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierContacts` | C | TD-17 §3.2 | TD-32C §15.6 | TD43 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierProductTerms` | C | TD-17 §3.3 | TD-32C §15.7 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierReturnTerms` | C | TD-17 §3.4 | TD-32C §17.2 | TD43 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierProductPrices` | C | TD-13 §3.3 (inventory entry); TD-17 §3.3 | TD-32C §15.2 | TD43 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierProductIdentifiers` | C | TD-13 §3.3 (inventory entry); TD-17 §3.3 | TD-32C §15.1 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseRequests` | C authoritative workflow; B request origin/projection | TD-17 §4.1 | TD-32C §18.1 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseRequestLines` | C authoritative workflow; B request origin/projection (same as PurchaseRequests) | TD-13 §3.3 (inventory entry); TD-17 §4.1 | TD-32C §15.3 | TD43 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseRequestDecisions` | C | TD-17 §4.2 | TD-32C §18.2 | TD43 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseRequestDecisionLines` | C | TD-13 §3.3 (inventory entry); TD-17 §4.2 | TD-32C §18.3 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseOrders` | C | TD-17 §5.1 | TD-32C §18.4 | TD43 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseOrderLines` | C | TD-17 §5.2 | TD-32C §15.8 | TD43 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseReceipts` | B execution record; C synchronized projection | TD-17 §6.1 | TD-32C §18.5 | TD43 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseReceiptLines` | B execution record; C synchronized projection (same as PurchaseReceipts) | TD-17 §6.2 | TD-32C §18.6 | TD43 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseReceiptDecisions` | C | TD-17 §6.3 | TD-32C §18.7 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseReceiptDecisionLines` | C | TD-13 §3.3 (inventory entry); TD-17 §6.3 | TD-32C §18.8 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierInvoices` | B registration; C approval authority | TD-17 §7.1 | TD-32C §19.1 | TD43 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | TD-13 §3.3 (inventory entry); TD-17 §7.1 | TD-32C §15.4 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierInvoiceMatchLines` | C | TD-17 §7.2 | TD-32C §19.2 | TD43 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierInvoiceDiscrepancies` | C | TD-17 §7.3 | TD-32C §19.3 | TD43 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierInvoiceDueDates` | C | TD-17 §7.4 | TD-32C §15.9 | TD43 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierPayments` | C | TD-13 §3.3 (inventory entry); TD-17 §7.4 | TD-32C §6.1 | TD43 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.PurchaseOrderRevisions` | C | TD-13 §3.3 inventory addition | TD-32C §10.3 | TD43 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | TD-17 §8.1 | TD-32C §20.1 | TD43 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierReturnLines` | C approval workflow; B execution record/projection (same as SupplierReturns) | TD-13 §3.3 (inventory entry); TD-17 §8.1 | TD-32C §20.2 | TD43 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | TD-17 §8.2 | TD-32C §20.3 | TD43 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierReturnSettlements` | C | TD-17 §8.3 | TD-32C §20.4 | TD43 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.Warehouses` | B; C synchronized reference/projection | TD-18 §3.1 | TD-32L §3.5 | TD44 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.WarehouseLocations` | B; C required synchronized reference projection | TD-18 §3.2 | TD-32L §3.5 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryBatches` | B authoritative; C projection | TD-18 §4.1 | TD-32E §§2, 7, 13; TD-32L §§3.1, 10.5, 19, 20 | TD44 | 23 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryBalances` | B authoritative; C read-only projection | TD-18 §4.2 | TD-32E §3; TD-32L §3.3 | TD44 | 19 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | TD-18 §5.1 | TD-32E §3; TD-32L §3.2 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryMovementLines` | B authoritative; C synchronized history (same as InventoryMovements) | TD-18 §5.2 | TD-32E §3; TD-32L §3.2 | TD44 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | TD-18 §6.1 | TD-32E §4; TD-32M §§2, 2.1; TD-32L §3.4 | TD44 | 18 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.Stocktakes` | C | TD-18 §7.1 | TD-32L §4.1 | TD44 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeScopeLines` | C | TD-18 §7.2 | TD-32L §4.2 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | TD-18 §7.6 | TD-32M §3.2; TD-32L §4.3 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | TD-13 §3.4 (inventory entry); TD-18 §7.5 | TD-32L §4.3 | TD44 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeAssignments` | C | TD-18 §7.3 | TD-32L §4.4 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeLines` | C | TD-13 §3.4 (inventory entry); TD-18 §7.3 | TD-32L §4.5 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeRecounts` | C | TD-18 §7.4 | TD-32L §4.5 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeVarianceCases` | C | TD-13 §3.4 (inventory entry); TD-18 §7.4 | TD-32L §4.6 | TD44 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeVarianceDecisions` | C | TD-13 §3.4 (inventory entry); TD-18 §7.4 | TD-32L §4.6 | TD44 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeVarianceDecisionAllocations` | C | TD-18 §7.7 | TD-32M §4.1; TD-32L §4.6 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StocktakeSessionEvents` | C | TD-18 §7.5 | TD-32L §4.6 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockTransfers` | C | TD-18 §8.1 | TD-32L §5.1 | TD44 | 17 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockTransferLines` | C | TD-13 §3.4 (inventory entry); TD-18 §8.1 | TD-32L §5.2; TD-32M §5.3 | TD44 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockTransferReceiptLines` | B authoritative; C synchronized projection | TD-18 §8.3 | TD-32M §§5.1, 5.2; TD-32L §5.3 | TD44 | 23 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | TD-18 §8.2 | TD-32L §5.3 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockTransferEvents` | C | TD-13 §3.4 (inventory entry); TD-18 §8.1 | TD-32L §5.3 | TD44 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryQuarantines` | B authoritative; C projection | TD-18 §9.1 | TD-32E §6; TD-32L §§3.4, 18 | TD44 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | TD-18 §9.2 | TD-32L §§3.4, 18 | TD44 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposalRequestLines` | B request origin; C approval authority (same as InventoryDisposalRequests) | TD-13 §3.4 (inventory entry); TD-18 §9.2 | TD-32L §3.4 | TD44 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposalDecisions` | C | TD-18 §9.3 | TD-32L §§3.4, 18 | TD44 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposalDecisionLines` | C | TD-13 §3.4 (inventory entry); TD-18 §9.3 | TD-32L §§3.4, 13 | TD44 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | TD-18 §9.4 | TD-32E §6; TD-32L §§3.4, 13 | TD44 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.InventoryDisposalLines` | B execution fact; C synchronized record (same as InventoryDisposals) | TD-13 §3.4 (inventory entry); TD-18 §9.4 | TD-32L §§3.4, 13 | TD44 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.ReorderPolicies` | C policy; B approved local projection | TD-18 §9.5 | TD-32L §§6.1, 13 | TD44 | 16 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | TD-13 §3.4 (inventory entry); TD-18 §9.5 | TD-32L §§6.2, 13, 18 | TD44 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | TD-18 §9.6 | TD-32L §§6.3, 13, 18 | TD44 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `inventory.StockIncreaseRequestDecisions` | C | TD-13 §3.4 (inventory entry); TD-18 §9.6 | TD-32L §§6.3, 13, 18 | TD44 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PriceVersions` | C; B approved version projection | TD-19 §3.1 | TD-32F §§1, 2, 8, 12, 13 | TD45 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.ProductPrices` | C; B approved price projection | TD-19 §3.2 | TD-32F §§2, 8, 13 | TD45 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PromotionVersions` | C; B approved version projection | TD-19 §4.1 | TD-32F §§1, 8, 12, 13 | TD45 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.Promotions` | C; B approved promotion projection | TD-19 §4.2 | TD-32F §§3, 4, 5, 12, 13 | TD45 | 23 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PromotionConditions` | C; B projection | TD-19 §4.3 | TD-32F §§3, 12, 13 | TD45 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PromotionRewards` | C; B projection | TD-19 §4.4 | TD-32F §§4, 12, 13 | TD45 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.Coupons` | C; B projection only if required for local validation | TD-19 §5.1 | TD-32F §§5, 12, 13 | TD45 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | TD-19 §5.3 | TD-32F §§7, 8, 12, 13 | TD45 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | TD-19 §5.2 | TD-32F §§7, 8, 12, 13 | TD45 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.CashierShifts` | B authoritative; C synchronized history | TD-20 §3.1 | TD-32G §§4, 8, 13, 18 | TD46 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | TD-20 §3.3 | TD-32G §§4, 8, 18 | TD46 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | TD-20 §3.2 | TD-32G §§4, 8, 18 | TD46 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | TD-20 §5.2 | TD-32G §§2, 3, 5, 8, 18 | TD46 | 20 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | TD-20 §5.3 | TD-32G §§5, 8, 18 | TD46 | 21 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | TD-20 §5.4 | TD-32G §§5, 8, 14, 18 | TD46 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | TD-20 §5.5 | TD-32G §§8, 15, 18 | TD46 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoiceDiscountLineAllocations` | B authoritative; C immutable synchronized history | TD-20 §5.5.1; added to TD-13 in this audit | TD-32G §17 | TD46 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | TD-20 §6.1 | TD-32G §§7, 16, 18 | TD46 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.InvoiceCancellationDecisions` | C | TD-20 §6.2 | TD-32G §§7, 16, 18 | TD46 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | TD-20 §5.6 | TD-32G §§8, 18 | TD46 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | TD-13 §3.6 (inventory entry); TD-20 §5.6 | TD-32G §§8, 18 | TD46 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturns` | B authoritative; C synchronized history | TD-20 §7.1 | TD-32G §§6, 15, 18 | TD46 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturnLines` | B authoritative; C synchronized history (same as SalesReturns) | TD-20 §7.1 | TD-32G §§6, 15, 18 | TD46 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | TD-20 §7.2 | TD-32G §§6, 18 | TD46 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturnExceptionDecisions` | C | TD-20 §7.5 | TD-32G §§6, 15, 18 | TD46 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | TD-20 §7.3 | TD-32G §§6.2, 15, 18 | TD46 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | TD-20 §7.4 | TD-32G §§6.2, 15, 18 | TD46 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | TD-20 §7.6 | TD-32G §§6, 18 | TD46 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | TD-20 §5.7 | TD-32G §§8, 15, 18 | TD46 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentProviders` | C | TD-21 §3.1 | TD-32H §§2.1, 11, 13 | TD47 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentProviderAccounts` | C | TD-21 §3.1.1 | TD-32H §§2.1, 11, 13 | TD47 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentProviderConfigurations` | C | TD-21 §3.2 | TD-32H §§2.2, 11, 13 | TD47 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentMethods` | C; B approved configuration projection | TD-21 §3.3 | TD-32H §§2.1, 11, 13, 16 | TD47 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | TD-21 §4.1 | TD-32H §§2.2, 4, 12, 13, 16 | TD47 | 20 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentAttempts` | C for online provider attempts | TD-21 §4.2 | TD-32H §§2.2, 3, 11, 13 | TD47 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentProviderEvents` | C | TD-21 §4.3 | TD-32H §§2.1, 3, 11, 13, 16 | TD47 | 16 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | TD-21 §5.1 | TD-32H §§5, 6, 13, 16 | TD47 | 22 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.RefundLines` | C authority for Online; B authority for POS with read-only Central synchronized copy (same as Refunds) | TD-21 §5.2 | TD-32H §§8, 15.1, 16 | TD47 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.RefundTenderAllocations` | C authority for Online; B authority for POS with read-only Central synchronized copy (same as Refunds) | TD-21 §5.2A | TD-32H §17.3; Central composite and Branch local FK mappings specified | TD47 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | TD-21 §5.4 | TD-32H §§9, 13, 16; physical method-column adjustment pending | TD47 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.RefundMethodExceptionDecisions` | C | TD-13 §3.7 (inventory entry); TD-21 §5.4 | TD-32H §§9, 13, 16 | TD47 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentReconciliations` | C | TD-21 §6.1 | TD-32H §§7, 11, 16 | TD47 | 19 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `payments.PaymentReconciliationLines` | C | TD-21 §6.2 | TD-32H §§7, 16 | TD47 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.Carts` | C | TD-22 §3.1 | TD-32I §§2.2, 8.1 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.CartLines` | C | TD-22 §3.1 | TD-32I §§2.2, 8.1 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.Orders` | C authoritative; assigned B operational projection | TD-22 §3.2 | TD-32I §§2.2, 8.1 | TD48 | 16 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderLines` | C authoritative; assigned B projection | TD-22 §3.2 | TD-32I §§2.2, 8.1 | TD48 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderStatusHistory` | C | TD-22 §3.3 | TD-32I §§2.2, 8.1 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | TD-22 §4.1 | TD-32I §§2.2, 5, 8.1 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | TD-22 §4.2 | TD-32I §§2.2, 8.1 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.DeliveryCities` | C | TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.DeliveryAreas` | C | TD-13 §3.8 (inventory entry); TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.DeliveryFeeRules` | C | TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.FreeDeliveryRules` | C | TD-13 §3.8 (inventory entry); TD-22 §4.3 | TD-32I §§2.2, 8.1 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.StorePolicies` | C | TD-22 §4.4 | TD-32I §§2.2, 8.1 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderCancellationRequests` | C | TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderCancellationDecisions` | C | TD-13 §3.8 (inventory entry); TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderCancellationDecisionLines` | C | TD-13 §3.8 (inventory entry); TD-22 §5.1 | TD-32I §§2.2, 8.2 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.OrderNotifications` | C | TD-22 §6.1 | TD-32I §8.2 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `online.NotificationDeliveryAttempts` | C | TD-13 §3.8 (inventory entry); TD-22 §6.1 | TD-32I §8.2 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§3.2, 8 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FulfillmentExceptionDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | TD-13 §3.9 (inventory entry); TD-22 §5.2 | TD-32I §§2.4, 8.2 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryShiftCoordinators` | C | TD-22 §10.1 | TD-32I §§2.4, 8.2 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | TD-22 §10.2 | TD-32I §§2.4, 8.2 | TD48 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | TD-22 §10.3 | TD-32I §§3.2, 8.4 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | TD-22 §11.2 | TD-32I §§3.2, 8.4 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.FailedDeliveryReturnLines` | B execution fact; C synchronized record (same as FailedDeliveryReturns) | TD-13 §3.9 (inventory entry); TD-22 §11.2 | TD-32I §§3.2, 8.4 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | TD-13 §3.9 (inventory entry); TD-22 §11.2 | TD-32I §§3.2, 8.4, 8.5 | TD48 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | TD-22 §11.1 | TD-32I §§3.2, 8.4 | TD48 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.PickupRetentionPolicies` | C | TD-22 §12.1 | TD-32I §§2.4, 8.3 | TD48 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.PickupNonCollectionCases` | C | TD-22 §12.2 | TD-32I §§2.4, 8.3 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.PickupNonCollectionDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §12.2 | TD-32I §§2.4, 8.3 | TD48 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryDisputes` | C | TD-22 §11.3 | TD-32I §§2.4, 8.3 | TD48 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `fulfillment.DeliveryDisputeDecisions` | C | TD-13 §3.9 (inventory entry); TD-22 §11.3 | TD-32I §§2.4, 8.3 | TD48 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.Customers` | C authoritative; B restricted local projection | TD-22 §2.1 | TD-32I §§2.1, 8.1 | TD49 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.CustomerPhoneVerifications` | C | TD-22 §2.2 | TD-32I §§2.1, 8.1, 15 | TD49 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.CustomerDuplicateResolutions` | C | TD-22 §2.3 | TD-32I §§2.1, 8.1, 15 | TD49 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.LoyaltyProgramRules` | C | TD-22 §7.1 | TD-32I §§2.3, 7, 15 | TD49 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | TD-22 §7.2 | TD-32I §§2.3, 8.3, 15 | TD49 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | TD-22 §7.3 | TD-32I §§2.3, 4, 8.3, 8.5, 15 | TD49 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.LoyaltyPointLots` | C | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 | TD49 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.LoyaltyPointLotAllocations` | C | TD-22 §7.4 | TD-32I §§2.3, 4, 8.3, 15 | TD49 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.CustomerComplaints` | C | TD-22 §8.1 | TD-32I §§2.3, 7, 8.3, 15 | TD49 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.ComplaintActions` | C | TD-13 §3.10 (inventory entry); TD-22 §8.2 | TD-32I §§2.3, 8.3, 8.5, 15 | TD49 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `crm.ComplaintAssignments` | C | TD-22 §8.2 | TD-32I §§2.3, 4, 8.3, 8.5 | TD49 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.ExpenseCategories` | C | TD-23 §3.1 | TD-32J §§2, 10, 13.1 | TD50 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.ExpenseRequests` | B request origin; C approval authority | TD-23 §3.2 | TD-32J §§2, 10, 13.1 | TD50 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.ExpenseRequestDocuments` | B source metadata; C synchronized reference projection | TD-23 §3.3 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.ExpenseApprovals` | C | TD-23 §3.4 | TD-32J §§2, 10, 13.1 | TD50 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | TD-23 §3.5 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.CashDeposits` | C | TD-23 §5.1 | TD-32J §§2, 10, 13.1 | TD50 | 15 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `operations.CashDepositLines` | C | TD-23 §5.2 | TD-32J §§2, 10, 12.1, 13.1 | TD50 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintainableAssets` | C master; B local reference | TD-23 §6.1 | TD-32J §§3, 12, 13.2 | TD50 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | TD-23 §6.2 | TD-32J §§3, 10, 13.2 | TD50 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintenanceAssignments` | C | TD-23 §6.3 | TD-32J §§3, 10, 12, 13.2 | TD50 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | TD-23 §6.4 | TD-32J §§3, 10, 12, 13.2, 14.1–14.2 | TD50 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | TD-23 §6.5 | TD-32J §§3, 10, 12.1, 13.2 | TD50 | 9 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `maintenance.MaintenanceRequestEvents` | C | TD-13 §3.11 (inventory entry); TD-23 §6.5 | TD-32J §§3, 10, 13.2 | TD50 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertDefinitions` | C | TD-23 §7.1 | TD-32J §§4, 10, 13.3 | TD50 | 11 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | TD-23 §7.2 | TD-32J §§4, 10, 12, 13.3 | TD50 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertRecipients` | C | TD-23 §7.3 | TD-32J §§4, 10, 13.3 | TD50 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertDeliveries` | C | TD-23 §7.4 | TD-32J §§4, 10, 12, 13.3 | TD50 | 10 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertAcknowledgements` | C | TD-23 §7.5 | TD-32J §§4, 10, 12, 13.3 | TD50 | 5 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `alerts.AlertActions` | C | TD-13 §3.12 (inventory entry); TD-23 §7.5 | TD-32J §§4, 10, 13.3 | TD50 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `audit.AuditEntries` | C and B local | TD-23 §8.1 | TD-32J §§5, 9, 13.4 | TD50 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `audit.AuditChangeDetails` | C and B local | TD-23 §8.1 | TD-32J §§5, 9, 13.4 | TD50 | 6 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `audit.SecurityEvents` | C; B security events synchronized | TD-23 §8.2 | TD-32J §§5, 9, 13.4 | TD50 | 13 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `audit.SecurityEventReviews` | C | TD-23 §8.2 | TD-32J §§5, 9, 13.4 | TD50 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `reporting.ReportRunRecords` | C, optional | TD-23 §9 | TD-32J §6 | TD50 | 18 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sync.OutboxMessages` | C+B | TD-10 §3 | TD-12 §3.1; Central + each Branch | TD51 | 26 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sync.InboxMessages` | C+B | TD-10 §4 | TD-12 §3.2; Central + each Branch | TD51 | 23 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sync.ProcessedOperations` | C+B | TD-10 §5 | TD-12 §3.3; Central + each Branch | TD51 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sync.BranchCommands` | C only | TD-10 §6 | TD-12 §3.4; Central only | TD51 | 20 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `sync.SyncCheckpoints` | C+B | TD-10 §7 | TD-12 §3.5; Central + each Branch | TD51 | 8 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `procurement.SupplierPaymentAllocations` | C | TD-13 §3.3 inventory addition; TD-17 §7.4 payment model | TD-32C §6.2 | TD43 | 7 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | TD-19 §5.4; TD-13 inventory addition | TD-32F §§6.1, 11, 12, 13 | TD45 | 14 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | TD-19 §5.5; TD-13 inventory addition | TD-32F §§6.2, 11, 12, 13 | TD45 | 12 | Audited; approved physical definition; see TD-52 for runtime evidence boundaries |

## Owner approval

- Owner approval: **Approved 2026-12-18**
- Approved use: **Local Phase 9 EF Core configurations and Central/Branch DbContexts**
- Production migrations/DDL: **Not approved by this package**
- Production security gate: **Open; Offline verification remains disabled**
- No new or unapproved schema shape was introduced by this audit.
