# Phase 7 — TD-13 Table-to-Source Crosswalk Matrix

**Baseline:** TD-13 at master during Phase 7 review (2026-12-13).
**Purpose:** Exact inventory-to-source navigation matrix. This is not a field-level approval or a claim that every physical property has passed final sign-off.

**Counts:** 228 unique named TD-13 rows = 227 active inventory entries + one excluded `payments.RefundAttempts` proposal. The 227 active entries comprise 226 in-scope physical tables + one deferred non-physical `operations.PayrollTrackingRecords` placeholder. Audit batch crosswalks TD-41–TD-51 cover all 228 named rows exactly once, including the excluded proposal.

| TD-13 table | Recorded placement / authority | Logical source | Physical mapping | Audit batch | Disposition |
|---|---|---|---|---|---|
| `auth.Users` | C | TD-15 | TD-32A | TD-41 | Physical table — row-level final approval pending |
| `auth.UserRoles` | C | TD-15 | TD-32A | TD-41 | Physical table — row-level final approval pending |
| `auth.LoginAttempts` | C | TD-15 | TD-32A | TD-41 | Physical table — row-level final approval pending |
| `auth.CustomerSessions` | C | TD-15 | TD-32A | TD-41 | Physical table — row-level final approval pending |
| `org.Branches` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.Employees` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.EmployeeBranchAssignments` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.Roles` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.Permissions` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.RolePermissions` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.EmployeePermissionGrants` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.RegisteredDevices` | C authoritative; B approved snapshot via `org.BranchAccessSnapshotDevices` | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.EmployeeSessions` | C authoritative; B local state via `org.BranchEmployeeSessions` | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshots` | B | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotEmployees` | B | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotPermissions` | B | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.RuntimePolicies` | C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.BranchRuntimePolicies` | B projection of C | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `catalog.ProductCategories` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductBranchAvailability` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.Brands` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.Countries` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductRequests` | B request origin; C approval authority | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductRequestLines` | Same as parent | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductRequestDecisions` | C | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.Products` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductBarcodes` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductUnits` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductUnitConversions` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.CompositeProductComponents` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductAttributeDefinitions` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductAttributes` | C; B read-only projection | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `catalog.ProductMedia` | C; B read-only projection or media reference | TD-16 | TD-32B / TD-32K | TD-42 | Physical table — row-level final approval pending |
| `procurement.Suppliers` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierContacts` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductTerms` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnTerms` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductPrices` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierProductIdentifiers` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequests` | C authoritative workflow; B request origin/projection | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestLines` | Same as parent | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestDecisions` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseRequestDecisionLines` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrders` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrderLines` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceipts` | B execution record; C synchronized projection | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptLines` | Same as parent | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptDecisions` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseReceiptDecisionLines` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoices` | B registration; C approval authority | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceMatchLines` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceDiscrepancies` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierInvoiceDueDates` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierPayments` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.PurchaseOrderRevisions` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnLines` | Same as parent | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `procurement.SupplierReturnSettlements` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `inventory.Warehouses` | B; C synchronized reference/projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.WarehouseLocations` | B; C required synchronized reference projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryBatches` | B authoritative; C projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryBalances` | B authoritative; C read-only projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryMovementLines` | Same as parent | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockReservationAllocations` | B | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.Stocktakes` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeScopeLines` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeLocks` | B | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeAssignments` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeLines` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeRecounts` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceCases` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceDecisions` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeVarianceDecisionAllocations` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StocktakeSessionEvents` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockTransfers` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockTransferLines` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockTransferReceiptLines` | B authoritative; C synchronized projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockTransferEvents` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryQuarantines` | B authoritative; C projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalRequestLines` | Same as parent | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalDecisions` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalDecisionLines` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.InventoryDisposalLines` | Same as parent | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.ReorderPolicies` | C policy; B approved local projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `inventory.StockIncreaseRequestDecisions` | C | TD-18 | TD-32E / TD-32L / TD-32M | TD-44 | Physical table — row-level final approval pending |
| `pricing.PriceVersions` | C; B approved version projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.BranchPricingSnapshots` | B | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.ProductPrices` | C; B approved price projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.PromotionVersions` | C; B approved version projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.Promotions` | C; B approved promotion projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.PromotionConditions` | C; B projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.PromotionRewards` | C; B projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.Coupons` | C; B projection only if required for local validation | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `sales.CashierShifts` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SuspendedSales` | B | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SuspendedSaleLines` | B | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceDiscountLineAllocations` | B authoritative; C immutable synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.InvoiceCancellationDecisions` | C | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturns` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturnLines` | Same as parent | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturnExceptionDecisions` | C | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.InvoiceSequences` | B authoritative | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `sales.InvoicePrintRecords` | B | TD-20 | TD-32G | TD-46 | Physical table — row-level final approval pending |
| `payments.PaymentProviders` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderAccounts` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderConfigurations` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentMethods` | C; B approved configuration projection | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentAttempts` | C for online provider attempts | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentProviderEvents` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.RefundExecutions` | B | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.RefundLines` | Same as parent | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.RefundTenderAllocations` | Same authority as Refunds | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.RefundAttempts` | Excluded from first release; reserved proposal only | TD-21 | TD-32H | TD-47 | Excluded first-release proposal — do not create without new decision |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.RefundMethodExceptionDecisions` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentReconciliations` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `payments.PaymentReconciliationLines` | C | TD-21 | TD-32H | TD-47 | Physical table — row-level final approval pending |
| `online.Carts` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.CartLines` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.Orders` | C authoritative; assigned B operational projection | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderLines` | C authoritative; assigned B projection | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderStatusHistory` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.DeliveryCities` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.DeliveryAreas` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.DeliveryFeeRules` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.FreeDeliveryRules` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.StorePolicies` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderCancellationRequests` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderCancellationDecisions` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderCancellationDecisionLines` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.OrderNotifications` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `online.NotificationDeliveryAttempts` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptionDecisions` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickingSessions` | B | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickingLines` | B | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickingLineScans` | B | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryShiftCoordinators` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.FailedDeliveryReturnLines` | Same as parent | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickupRetentionPolicies` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickupNonCollectionCases` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.PickupNonCollectionDecisions` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryDisputes` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `fulfillment.DeliveryDisputeDecisions` | C | TD-22 | TD-32I | TD-48 | Physical table — row-level final approval pending |
| `crm.Customers` | C authoritative; B restricted local projection | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.CustomerPhoneVerifications` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.CustomerDuplicateResolutions` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.LoyaltyProgramRules` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointLots` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.LoyaltyPointLotAllocations` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.CustomerComplaints` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.ComplaintActions` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `crm.ComplaintAssignments` | C | TD-22 | TD-32I | TD-49 | Physical table — row-level final approval pending |
| `operations.ExpenseCategories` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.ExpenseRequests` | B request origin; C approval authority | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.ExpenseRequestDocuments` | B source metadata; C synchronized reference projection | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.ExpenseApprovals` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.PayrollTrackingRecords` | C | TD-23 | TD-32J | TD-50 | Deferred non-physical placeholder — no table definition |
| `operations.CashDeposits` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `operations.CashDepositLines` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintainableAssets` | C master; B local reference | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceAssignments` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `maintenance.MaintenanceRequestEvents` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertDefinitions` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertRecipients` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertDeliveries` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertAcknowledgements` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `alerts.AlertActions` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `audit.AuditEntries` | C and B local | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `audit.AuditChangeDetails` | C and B local | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `audit.SecurityEvents` | C; B security events synchronized | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `audit.SecurityEventReviews` | C | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `reporting.ReportRunRecords` | C, optional | TD-23 | TD-32J | TD-50 | Physical table — row-level final approval pending |
| `sync.OutboxMessages` | C+B | TD-12 | TD-12 | TD-51 | Physical table — row-level final approval pending |
| `sync.InboxMessages` | C+B | TD-12 | TD-12 | TD-51 | Physical table — row-level final approval pending |
| `sync.ProcessedOperations` | C+B | TD-12 | TD-12 | TD-51 | Physical table — row-level final approval pending |
| `sync.BranchCommands` | C only | TD-12 | TD-12 | TD-51 | Physical table — row-level final approval pending |
| `sync.SyncCheckpoints` | C+B | TD-12 | TD-12 | TD-51 | Physical table — row-level final approval pending |
| `procurement.SupplierPaymentAllocations` | C | TD-17 | TD-32C | TD-43 | Physical table — row-level final approval pending |
| `org.BranchAccessSnapshotDevices` | B | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `org.BranchEmployeeSessions` | B | TD-15 | TD-32A / TD-32D | TD-41 | Physical table — row-level final approval pending |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | TD-19 | TD-32F | TD-45 | Physical table — row-level final approval pending |

## Review boundary

- This matrix proves exact inventory-to-source crosswalk coverage and points reviewers to the authoritative module documents.
- It does not replace inspection of every column, nullability, PK/alternate key, ordered FK tuple, unique/filtered index, CHECK predicate, SQL precision/scale, default, rowversion, delete action, source/projection key or transaction/concurrency invariant.
- The final Central and Branch approval records must be separate and must reference this matrix plus the detailed review evidence.
- No EF Core, DbContexts, DDL or migrations are authorized until those approvals are recorded.