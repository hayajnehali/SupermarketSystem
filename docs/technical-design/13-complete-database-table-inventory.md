# TD-13 — Complete Database Table Inventory and Ownership Blueprint

**Version:** 0.2  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Depends on:** Approved BRS decisions, TD-01, TD-03, TD-04, TD-05, TD-09, TD-11 and approved physical messaging design TD-12.  
**Purpose:** Establish a complete first-pass inventory of the relational data areas and candidate tables before detailed entity/column design.  
**Important:** This is a logical inventory, not executable DDL, EF Core entities, or migrations. Names and boundaries are proposed for review and may be refined during detailed modeling. No business rule is changed here.

## 1. Database topology and ownership notation

The system has one Central database and one independently operated database per Branch. There is no shared cross-site database and no cross-database foreign key.

| Mark | Meaning |
|---|---|
| **C** | Authoritative record is stored in the Central database. |
| **B** | Authoritative operational record is stored in each applicable Branch database. |
| **C+B projection** | Central and Branch databases each hold their own local copy/projection for the stated purpose. This is not a shared table or shared transaction. |
| **C+B distinct** | Separate records may be created at both sides, with ownership and synchronization direction explicitly defined. |

A projection is a locally stored representation of centrally owned data or synchronized branch facts. It must not become a second authority. Branch copies of central master data are read-only and versioned.

## 2. System-wide database rules

1. Every table primary key is `Guid` in C# and `uniqueidentifier` in SQL Server. No integer identity primary keys.
2. Foreign keys use the same `Guid` type as the referenced primary key.
3. Integer and `bigint` columns remain valid for quantities, counters, sequence numbers, and ordering; they are not primary keys.
4. A foreign key may exist only when both rows live in the same database boundary. Cross-database relationships use stable GUID references and application contracts, not SQL foreign keys.
5. Each module owns its tables. Another module must not query or update those tables directly; use application contracts or integration events.
6. Branch physical stock, POS invoices, and local cash-shift activity are authoritative in the relevant Branch database. Central stores synchronized history/projections.
7. Centrally governed master data (branches, employees, roles, product catalog, suppliers, prices, promotions, policies and customer/loyalty master) is authoritative in Central. Branches store only the approved local projections required for permitted operation.
8. Financial and historical transaction values are snapshots. Later product, price, promotion, employee, or supplier edits must not rewrite completed records.
9. Soft deletion/deactivation is used for master data where history depends on it. Financial, stock, audit, and synchronization history is not physically deleted through ordinary workflows.
10. Status history may be represented by append-only history/event tables where business traceability requires it; do not create duplicate history tables where the authoritative audit/event record already provides the required history.

## 3. Candidate table inventory by module

The following is the complete first-pass inventory derived from the BRS units 01–12 and the approved TD-03 module map. It deliberately separates authoritative records from branch projections. A table marked C+B projection must be modeled separately in each database and synchronized through the approved boundary.

### 3.1 Identity, organization and access

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `auth.Users` | C | Single ASP.NET Core Identity user store for Employee and Customer accounts; stores shared credentials/security fields and required `AccountType` (Employee or Customer). Each account has exactly one matching business profile. |
| `auth.UserRoles` | C | Employee role-membership join for the Identity role store; custom Guid PK, unique UserId/RoleId pair, and maps to the existing `org.Roles` catalogue. Employee accounts only. |
| `auth.LoginAttempts` | C | Append-only successful/failed/locked-out login attempts; UserId nullable for unknown usernames. |
| `auth.CustomerSessions` | C | Customer session/refresh-token hash and revocation persistence; separate from employee sessions. |
| `org.Branches` | C | Branch master, branch code, activation/suspension and configuration identity. |
| `org.Employees` | C | Employee business profile with a unique required UserId FK to auth.Users; no credentials are stored here. |
| `org.EmployeeBranchAssignments` | C | Effective-dated employee-to-branch assignments and history. |
| `org.Roles` | C | Centrally managed roles. |
| `org.Permissions` | C | Permission catalogue. |
| `org.RolePermissions` | C | Role-to-permission mapping. |
| `org.EmployeePermissionGrants` | C | Additional employee grants/revocations independent of role. |
| `org.RegisteredDevices` | C; B local validation projection | Device registration, status, ownership and revocation metadata. |
| `org.EmployeeSessions` | C; B local offline-session state | Session/revocation records needed for centrally managed sessions and bounded local validation. |
| `org.BranchAccessSnapshots` | B | Approved branch-local employee/role/permission snapshot required for Offline authorization; not an authority. |
| `org.BranchAccessSnapshotEmployees` | B | Effective employee authorization entries within the active local snapshot. |
| `org.BranchAccessSnapshotPermissions` | B | Permission rows attached to a snapshot employee entry; local snapshot data only. |
| `org.RuntimePolicies` | C | Centrally governed runtime/Offline policy definitions and version history. |
| `org.BranchRuntimePolicies` | B projection of C | Last centrally approved Offline/runtime policy and version. |

**Identity implementation note:** `auth.Users` is the sole Central Identity user store for Employee and Customer accounts. `org.Employees` and `crm.Customers` remain separate business-profile tables, each with a unique required `UserId` FK to `auth.Users`; the `AccountType` values are mutually exclusive, so one user cannot have both profiles. `auth.UserRoles` maps employee role membership to the existing `org.Roles` catalogue. Other Identity relationship tables are included only when required, use Guid PKs, and must be explicitly inventoried. Per TD-29 and TD-32, AccountType plus Application Layer validation is the approved profile-exclusivity rule; no cross-table XOR CHECK, trigger or shared registry is introduced. Local Offline authentication material must follow TD-06 and TD-29 security constraints.

### 3.2 Product catalog

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `catalog.ProductCategories` | C; B read-only projection | Hierarchical categories/subcategories. |
| `catalog.ProductBranchAvailability` | C; B read-only projection | Central selection of branches where a product is permitted for sale. |
| `procurement.SupplierProductIdentifiers` | C | Supplier-specific product code/barcode for a product when supplied. |
| `catalog.Brands` | C; B read-only projection | Centrally managed product brands displayed in the catalogue. |
| `catalog.Countries` | C; B read-only projection | Country-of-origin reference values used by product details. |
| `catalog.ProductRequests` | B request origin; C approval authority | Branch requests for a new product or product change; central approval precedes activation. |
| `catalog.ProductRequestLines` | Same as parent | Requested product attributes, units, barcodes and supporting details. |
| `catalog.ProductRequestDecisions` | C | Central approve/reject/return-for-correction decisions with actor, reason and time. |
| `catalog.Products` | C; B read-only projection | Product/SKU master and centrally managed attributes. Distinct SKU for each distinct size/type. |
| `catalog.ProductBarcodes` | C; B read-only projection | One or more barcodes per product; uniqueness enforced at the correct scope. |
| `catalog.ProductUnits` | C; B read-only projection | Selling/base units and open-pack capability. |
| `catalog.ProductUnitConversions` | C; B read-only projection | Approved conversion factors and precision. |
| `catalog.CompositeProductComponents` | C; B read-only projection | Component definitions for composite products. |
| `catalog.ProductAttributeDefinitions` | C; B read-only projection | Centrally managed attribute definitions by product/category, such as ingredients, nutrition, warnings and measurements. |
| `catalog.ProductAttributes` | C; B read-only projection | Product-specific values for the applicable attribute definitions. |
| `catalog.ProductMedia` | C; B read-only projection or media reference | Product image/media metadata; binary files should use managed file/object storage, not database blobs by default. |

### 3.3 Suppliers and procurement

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `procurement.Suppliers` | C | Supplier master, activation and terms. |
| `procurement.SupplierContacts` | C | Supplier contact details. |
| `procurement.SupplierProductTerms` | C | Supplier/product-specific supply terms where recorded. |
| `procurement.SupplierReturnTerms` | C | Versioned supplier-specific return conditions, deadlines, accepted reasons, packaging/condition, expiry, transport and compensation terms. |
| `procurement.SupplierProductPrices` | C | Supplier-specific purchase price history/effective values; actual received batch cost remains on the inventory batch. |
| `procurement.PurchaseRequests` | C authoritative workflow; B request origin/projection | Branch needs request and central review/decision. |
| `procurement.PurchaseRequestLines` | Same as parent | Requested products and quantities. |
| `procurement.PurchaseRequestDecisions` | C | Central approve/reject/adjust/return-for-correction decisions with actor, reason and time. |
| `procurement.PurchaseRequestDecisionLines` | C | Per-request-line approved/adjusted quantity outcomes for central decisions. |
| `procurement.PurchaseOrders` | C | Centrally created/approved supplier purchase orders. |
| `procurement.PurchaseOrderLines` | C | Ordered products, quantities, prices and terms. |
| `procurement.PurchaseReceipts` | B execution record; C synchronized projection | Full/partial receiving and exceptional receiving evidence. |
| `procurement.PurchaseReceiptLines` | Same as parent | Actual, ordered, accepted and excess quantities, with batch/cost/expiry references. |
| `procurement.PurchaseReceiptDecisions` | C | Central approval/rejection of excess quantities and exceptional receiving differences before stock availability. |
| `procurement.PurchaseReceiptDecisionLines` | C | Per-receipt-line excess quantity approval and resulting accepted quantity. |
| `procurement.SupplierInvoices` | B registration; C approval authority | Branch records supplier invoice; Central performs three-way match and approval. |
| `procurement.SupplierInvoiceLines` | B registration; C approval copy | Supplier invoice line items, quantities, prices and totals used for three-way matching. |
| `procurement.SupplierInvoiceMatchLines` | C | Match invoice lines to approved purchase-order lines and actual receipt lines. |
| `procurement.SupplierInvoiceDiscrepancies` | C | Quantity/price/terms mismatch requiring central review before invoice approval. |
| `procurement.SupplierInvoiceDueDates` | C | Contractual due date/installment schedule used for central reminders. |
| `procurement.SupplierPayments` | C | Central-approved payment header; multiple same-supplier invoices are settled through child SupplierPaymentAllocations. |
| `procurement.PurchaseOrderRevisions` | C | Immutable revision history for approved PurchaseOrder amendments. |
| `procurement.SupplierReturns` | C approval workflow; B execution record/projection | Supplier return request, approval and outcome. |
| `procurement.SupplierReturnLines` | Same as parent | Product, batch, quantity, reason and compensation linkage. |
| `procurement.SupplierReturnEvents` | B execution facts; C synchronized history | Preparation, handover, supplier response and completion evidence. |
| `procurement.SupplierReturnSettlements` | C | Central record of supplier compensation outcome: refund, replacement or credit note reference. |

### 3.4 Inventory and stock

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `inventory.Warehouses` | B; C synchronized reference/projection | Branch warehouses. |
| `inventory.WarehouseLocations` | B; C required synchronized reference projection | Sales floor, backroom, fridges and other storage locations; Central uses the projection for stock facts and stocktake scope FKs. |
| `inventory.InventoryBatches` | B authoritative; C projection | Batch-level remaining quantity, cost, source and expiry when applicable. |
| `inventory.InventoryBalances` | B authoritative; C read-only projection | Current quantity by product/unit/location/batch and stock state; derived from posted movements. |
| `inventory.InventoryMovements` | B authoritative; C immutable synchronized history | Receipts, issues, sales, returns, transfers, quarantine, adjustments and other stock events. |
| `inventory.InventoryMovementLines` | Same as parent | Product/unit/batch/quantity/cost detail. |
| `inventory.StockReservations` | B authoritative for physical reservation; C coordination record/projection | Website order reservations and other explicitly approved reserved quantities. The branch's atomic stock state remains final for acceptance and POS exclusion. |
| `inventory.StockReservationAllocations` | B | Optional exact batch allocations for a reservation when batch-level reservation is required; one reservation may span multiple batches. |
| `inventory.Stocktakes` | C | Central-created and controlled stocktake session; central employees perform the physical count at the branch. |
| `inventory.StocktakeScopeLines` | C | Explicit Product inventory-base-unit/location scope for full-branch or partial stocktake. |
| `inventory.StocktakeScopeLineBatchSnapshots` | C | Immutable Branch freeze snapshot by batch/location, including OnHand and unavailable buckets plus cost. |
| `inventory.StocktakeFreezeAcknowledgements` | C record of B acknowledgement | Confirms the branch has frozen stock-changing operations for the session scope before counting. |
| `inventory.StocktakeLocks` | B | Durable local enforcement of active stocktake freeze by product/location scope; released only by an authorized central command after session closure/cancellation. |
| `inventory.StocktakeAssignments` | C | Assigned counters and scoped responsibility. |
| `inventory.StocktakeLines` | C | Blind count entries by central counters; expected stock is hidden during entry. |
| `inventory.StocktakeRecounts` | C | Second count and any further controlled recount attempts. |
| `inventory.StocktakeVarianceCases` | C | Individually tracked variance case per product/scope, reason and investigation. |
| `inventory.StocktakeVarianceDecisions` | C | Central investigation result and approval/rejection of adjustment. |
| `inventory.StocktakeVarianceDecisionAllocations` | C | Exact batch/location allocations and approved cost basis for each adjustment decision. |
| `inventory.StocktakeSessionEvents` | C | Start, cancel, close and freeze-release history; cancellation requires reason. |
| `inventory.StockTransfers` | C | Branch-originated transfer request; central review, approval and execution control. |
| `inventory.StockTransferLines` | C | Products, source/destination branches, approved/dispatched quantities and source batch/cost lineage; received totals are derived. |
| `inventory.StockTransferReceiptLines` | B authoritative; C synchronized projection | One immutable receipt fact per authorized installment, each linked to one destination batch and one movement line. |
| `inventory.StockTransferBranchEvents` | B source/destination event facts; C synchronized | Branch-side execution acknowledgements and stock-ledger posting references generated from central commands. |
| `inventory.StockTransferEvents` | C | Central transfer lifecycle and command history; branch physical stock effects remain in each branch ledger. |
| `inventory.InventoryQuarantines` | B authoritative; C projection | Quarantined/damaged/expired stock, reason, batch, quantity, actor and timestamp. |
| `inventory.InventoryDisposalRequests` | B request origin; C approval authority | Branch submits isolated damaged/expired stock for central disposal approval. |
| `inventory.InventoryDisposalRequestLines` | Same as parent | Product, batch, quantity, reason and quarantine linkage. |
| `inventory.InventoryDisposalDecisions` | C | Central approval/rejection before physical disposal. |
| `inventory.InventoryDisposalDecisionLines` | C | Per-quarantine-line approved disposal quantities and conditions. |
| `inventory.InventoryDisposals` | B execution fact; C synchronized record | Actual disposal only after approval, including executor, date/time and evidence. |
| `inventory.InventoryDisposalLines` | Same as parent | Actual disposed quantities and batch/cost references. |
| `inventory.ReorderPolicies` | C policy; B approved local projection | Centrally approved branch/product reorder thresholds. |
| `inventory.ExpiryAlertPolicies` | C policy; B approved local projection | Centrally defined near-expiry alert thresholds for products/batches requiring expiry tracking. |
| `inventory.StockIncreaseRequests` | B request origin; C review/decision authority | Branch may submit a stock-increase request; Central also monitors thresholds proactively and does not depend on branch requests. |
| `inventory.StockIncreaseRequestDecisions` | C | Central approval/rejection history for branch-submitted stock-increase requests. |

**Inventory modeling constraints:** FIFO applies to non-expiry-tracked products and FEFO to expiry-tracked products according to product policy. Batch issue details must be retained against sales and returns. A balance is a controlled projection, not a replacement for the stock movement ledger. Do not use weighted-average costing. Central employees conduct stock counts at branches; Central defines the full/partial scope, freezes the relevant stock-changing operations, controls recounts and investigates each variance. Branch stock effects from approved adjustments, transfers and disposal are applied only through authorized commands and recorded in the branch stock ledger.

### 3.5 Pricing, promotions and coupons

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `pricing.PriceVersions` | C; B approved version projection | Versioned price publication/effective periods. |
| `pricing.BranchPricingSnapshots` | B | Last successfully applied approved price/promotion publication version and payload hash. |
| `pricing.ProductPrices` | C; B approved price projection | Centrally approved prices by product and selling unit, with effective dates. |
| `pricing.PromotionVersions` | C; B approved version projection | Centrally published promotion/coupon configuration versions. |
| `pricing.Promotions` | C; B approved promotion projection | Promotion definitions, validity and status. |
| `pricing.PromotionConditions` | C; B projection | Eligibility/condition rules. |
| `pricing.PromotionRewards` | C; B projection | Discount/reward effects and calculation inputs. |
| `pricing.Coupons` | C; B projection only if required for local validation | Centrally managed coupon codes/rules. |
| `pricing.CouponRedemptions` | C authoritative; B durable local event only when Offline redemption is permitted | Coupon redemption use and idempotency linkage. |
| `pricing.PromotionRedemptions` | C authoritative; B durable local event/projection | Tracks promotion use and customer/order limits across POS and online orders. |

Branch pricing data is an approved versioned snapshot. Expired promotions stop applying; the last approved base price remains the fallback under the approved Offline rule. Historical invoice snapshots are immutable.

### 3.6 POS, sales, shifts and cash drawers

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `sales.CashierShifts` | B authoritative; C synchronized history | Opening/closing, cashier, device, branch and shift state. |
| `sales.CashDrawerReconciliations` | B authoritative; C synchronized history | Expected vs counted cash at shift close, difference and reason. |
| `sales.SuspendedSales` | B | Suspended POS cart before invoice completion. |
| `sales.SuspendedSaleLines` | B | Product/unit/quantity state for a suspended cart; repriced on resume. |
| `sales.CashDrawerTransactions` | B authoritative; C synchronized history | Opening float, cash in/out and recorded drawer movements. |
| `sales.SalesInvoices` | B authoritative; C immutable synchronized history | Completed/cancelled invoice header and historical totals; includes `SequenceYear` and branch/year invoice number. |
| `sales.SalesInvoiceLines` | B authoritative; C immutable synchronized history | Product/unit/quantity/price/discount snapshots. |
| `sales.SalesInvoiceLineAttributeSnapshots` | B authoritative; C immutable synchronized history | Actual bilingual typed product-attribute values captured at invoice completion; immutable and independent of later catalogue-definition changes. |
| `sales.SalesInvoiceDiscounts` | B authoritative; C immutable synchronized history | Detailed product, basket, promotion and coupon discount components applied to an invoice. |
| `sales.InvoiceCancellationRequests` | B request origin; C approval authority for paid invoice cancellation | Auditable cancellation request and reason. |
| `sales.InvoiceCancellationDecisions` | C | Central approve/reject decision for paid invoice cancellation. |
| `sales.SalesInvoiceBatchIssues` | B authoritative; C synchronized history | Exact inventory batches and costs issued to each invoice line. |
| `sales.CompositeSaleComponentIssues` | B authoritative; C synchronized history | Component quantities and batch costs consumed by a composite-product sale, linked to the invoice line. |
| `sales.SalesReturns` | B authoritative; C synchronized history | Return header linked to original invoice; no-invoice exceptions require central referral. |
| `sales.SalesReturnLines` | Same as parent | Returned product, unit, quantity/weight, original sale price/discount and original batch-cost references. |
| `sales.SalesReturnBatchAllocations` | B authoritative; C synchronized history | Returned quantities allocated to the exact original invoice batch issues and costs. |
| `sales.SalesReturnExceptionDecisions` | C | Central decision for exceptional return without an original invoice. |
| `sales.SalesReturnInspections` | B execution fact; C synchronized | Inspection outcome per returned item: sellable, quarantine/review, or damaged/expired. |
| `sales.SalesReturnDispositions` | B execution fact; C synchronized | Authorized return-to-stock or quarantine/disposal disposition; disposal remains subject to central approval. |
| `sales.ExchangeLinks` | B authoritative; C synchronized history | Links a return to its replacement sale without merging their financial/stock records. |
| `sales.InvoiceSequences` | B authoritative | Branch/year sequential number allocator; sequence value is not a primary key. |
| `sales.SalePaymentAllocations` | B authoritative; C synchronized financial history | Split tender allocation against an invoice; only confirmed full payment completes a sale. |
| `sales.InvoicePrintRecords` | B | Optional print/reprint audit; reprint never creates another invoice or stock movement. |

### 3.7 Payments and refunds

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `payments.PaymentProviders` | C | Approved electronic payment provider definitions. |
| `payments.PaymentProviderAccounts` | C | Stable provider/merchant account identity; scopes configuration, webhook event IDs, idempotency keys and external references. |
| `payments.PaymentProviderConfigurations` | C | Provider-account-scoped configuration metadata and protected secret references; never plaintext credentials. |
| `payments.PaymentMethods` | C; B approved configuration projection | Centrally enabled cash/electronic tender types. |
| `payments.PaymentTransactions` | B for POS tender; C for online payment | Financial transaction identity and final result by channel. |
| `payments.PaymentAttempts` | C for online provider attempts | Branch does not use this table for independent POS bank-terminal outcomes; cashier records the observed terminal result on the POS tender transaction. |
| `payments.PaymentProviderEvents` | C | Durable provider callbacks/webhook events and deduplication evidence. |
| `payments.Refunds` | C authority for Online; B authority for POS with read-only Central synchronized copy | Refund aggregate linked to original payment/sale; cash payout only. |
| `payments.RefundExecutions` | B | Immutable cash handover record linked to local CashDrawerTransaction; same RefundId correlates to Central Online approval or POS synchronized history. |
| `payments.RefundLines` | Same as parent | Returned invoice lines/quantities/amounts where line allocation is required. |
| `payments.RefundAttempts` | Excluded from first release; reserved proposal only | No customer cash refund invokes a provider refund attempt. Revisit only if a separately approved provider reversal use case is introduced. |
| `payments.RefundMethodExceptionRequests` | B request origin; C review copy | Request to refund through a method other than the original payment method. |
| `payments.RefundMethodExceptionDecisions` | C | Central approval/rejection and reason for refund-method exception. |
| `payments.PaymentReconciliations` | C | Reconciliation batch header and provider settlement summary. |
| `payments.PaymentReconciliationLines` | C | Per-transaction/provider-settlement match, mismatch and resolution references. |

Do not introduce accounts receivable, customer debt, credit balances or a general ledger. Payment, refund and return states remain separately traceable.

### 3.8 Online store and customer orders

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `online.Carts` | C | Authenticated customer's active cart. |
| `online.CartLines` | C | Cart products/units/quantities before confirmation. |
| `online.Orders` | C authoritative; assigned B operational projection | One order belongs to one selected branch; no split fulfillment. |
| `online.OrderLines` | C authoritative; assigned B projection | Immutable confirmed product/price/discount/quantity snapshots. |
| `online.OrderStatusHistory` | C | Order lifecycle transitions; payment/refund state is not collapsed into order status. |
| `online.OrderReservations` | C coordination; linked to B authoritative `inventory.StockReservations` | Central 15-minute reservation/payment lifecycle and branch acknowledgement references. |
| `online.OrderDeliveryDetails` | C; assigned B minimal projection | Per-order selected city/area and free-text address details. No reusable saved-address book is introduced. |
| `online.DeliveryCities` | C | Centrally managed city reference data. |
| `online.DeliveryAreas` | C | Areas/regions belonging to a city. |
| `online.DeliveryFeeRules` | C | Central delivery fee by area and approved free-delivery conditions. |
| `online.FreeDeliveryRules` | C | Centrally managed free-delivery offers/conditions and effective periods. |
| `online.StorePolicies` | C | Central website policies such as minimum order amount and effective configuration version. |
| `online.OrderCancellationRequests` | C | Customer cancellation request before preparation, routed for central approval. |
| `online.OrderCancellationDecisions` | C | Central approve/reject decision with actor, time and reason. |
| `online.OrderCancellationDecisionLines` | C | Per-order-line decision and product disposition after cancellation, especially after preparation starts. |

| `online.OrderNotifications` | C | Website/email customer notification records. |
| `online.NotificationDeliveryAttempts` | C | Delivery attempt/result history; notification failure does not change order/payment state. |

The 15-minute window, late-payment handling, central cancellation approval before preparation, no customer content edits after confirmation, area-based delivery fees, minimum order amount and central decision on fulfillment unavailability remain governed by the approved BRS and TD-05/TD-09 contracts. Customer selects a city and area and enters free-text address details per order; no saved address book or delivery-time selection is introduced.

### 3.9 Fulfillment, picking, pickup and delivery

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `fulfillment.FulfillmentTasks` | C authoritative assignment; B assigned-work projection | Work item for the selected branch/order. |
| `fulfillment.FulfillmentExceptions` | B execution fact; C decision authority | Picking shortages/unavailability and related evidence reported to Central. |
| `fulfillment.FulfillmentExceptionDecisions` | C | Central decision for order exception/cancellation; branch cannot independently cancel the confirmed website order. |
| `fulfillment.FulfillmentExceptionDecisionLines` | C | Per-order-line central outcome for unavailable items; no substitute is proposed or applied. |
| `fulfillment.PickingSessions` | B | Picking execution session and responsible employee. |
| `fulfillment.PickingLines` | B | Picked quantities and barcode verification results. |
| `fulfillment.PickingLineScans` | B | Each scanned barcode attempt, match/mismatch result, employee and timestamp. |
| `fulfillment.DeliveryShiftCoordinators` | C | Central appointment of coordinator by shift. |
| `fulfillment.DeliveryAssignments` | C assignment authority; B assigned-task projection | Assigned delivery employee, coordinator and timestamps. |
| `fulfillment.DeliveryAttempts` | B execution fact; C synchronized record | Exactly one permitted customer delivery attempt; preserve outcome. |
| `fulfillment.FailedDeliveryReturns` | B execution fact; C synchronized record | Returned failed-delivery order goods received back at the responsible branch. |
| `fulfillment.FailedDeliveryReturnLines` | Same as parent | Item quantities returned to the branch after the single failed attempt. |
| `fulfillment.DeliveryReturnInspections` | B execution fact; C synchronized | Inspection of failed-delivery goods before any stock disposition. |
| `fulfillment.PickupHandovers` | B execution fact; C synchronized record | Pickup handover and completion. |
| `fulfillment.PickupRetentionPolicies` | C | Central retention period for paid branch-created pickup orders not collected by the customer. |
| `fulfillment.PickupNonCollectionCases` | C | Cases for paid pickup orders not collected within the centrally defined retention period. |
| `fulfillment.PickupNonCollectionDecisions` | C | Central decision for uncollected paid pickup goods; no automatic stock release. |
| `fulfillment.DeliveryDisputes` | C | Customer dispute record; no time limit is introduced. |
| `fulfillment.DeliveryDisputeDecisions` | C | Central accept/reject decision, reason, actor and time. |

### 3.10 Customers, loyalty and complaints

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `crm.Customers` | C authoritative; B restricted local projection | Customer business profile with a unique required UserId FK to auth.Users; unique verified phone policy; no credentials stored here. |
| `crm.CustomerPhoneVerifications` | C | OTP verification attempts/results; never store plaintext OTP values. |
| `crm.CustomerDuplicateResolutions` | C | Central resolution of pre-existing duplicate customer accounts while preserving transaction history. |
| `crm.LoyaltyProgramRules` | C | Centrally managed earning, redemption, expiry and eligibility rules. |
| `crm.LoyaltyAccounts` | C authoritative; B restricted balance/eligibility projection | Customer points account and current governed balance. |
| `crm.LoyaltyPointTransactions` | C authoritative; B local event/projection only as required for Offline sales | Earn, redeem, expire, reverse and adjust points as immutable ledger entries. |
| `crm.LoyaltyPointLots` | C | Earned point lots with source transaction and expiry date. |
| `crm.LoyaltyPointLotAllocations` | C | Allocation of earned lots to redemption/reversal transactions for traceable partial use and expiry. |
| `crm.CustomerComplaints` | C | Complaint reference, status and responsible employee. |
| `crm.ComplaintActions` | C | Chronological action/status history until closure. |
| `crm.ComplaintAssignments` | C | Responsible employee assignment history for each complaint. |

No reusable customer address-book table is proposed. Branch employees receive only the minimum customer data required for an assigned order and approved POS use.

### 3.11 Expenses, payroll tracking, cash deposits and maintenance

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `operations.ExpenseCategories` | C | Centrally managed expense types. |
| `operations.ExpenseRequests` | B request origin; C approval authority | Branch request with stable RequestNumber, RequestRevisionNumber and OperationId; Central owns immutable approval decisions. |
| `operations.ExpenseRequestDocuments` | C; branch upload origin | Quotation/pro-forma and supporting document references. |
| `operations.ExpenseApprovals` | C | Immutable approve/reject/return decision history including ApprovedAmount when approved. |
| `operations.ExpenseExecutions` | B execution evidence; C reviewed record | At most one execution per request, linked to the exact approved decision by GUID; source identity and idempotency are preserved. |
| `operations.PayrollTrackingRecords` | C | Placeholder for the centrally managed payroll-tracking scope only; exact fields and supporting entities remain deferred until the approved FIN-03 scope is mapped. No statutory calculation or payroll accounting is implied. |
| `operations.CashDeposits` | C | Central management of cash collected from branches and deposited/received centrally. |
| `operations.CashDepositLines` | C | Breakdown/source linkage for each deposit, such as branch/shift/collection references. |
| `maintenance.MaintainableAssets` | C master; B local reference | Devices/assets and branch locations subject to maintenance. |
| `maintenance.MaintenanceRequests` | B request origin; C workflow authority | Fault, urgency, asset, status and unique reference. |
| `maintenance.MaintenanceAssignments` | C | Assigned technician/service provider and assignment history including scope, PriorityCode, reason, effective time and actor. |
| `maintenance.MaintenanceWorkLogs` | C technician-work authority; B confirmation origin with C synchronized evidence | Central-originated technician report/work/cost plus Branch-originated operational-ready confirmation; no separate table is introduced. |
| `maintenance.MaintenanceDocuments` | C references; upload may originate at B | Photo/video/report/document metadata and storage references. |
| `maintenance.MaintenanceRequestEvents` | C | Chronological maintenance status, assignment, branch confirmation and Central closure history. |

Payroll remains limited to the approved central tracking scope. It does not imply attendance, leave, statutory deductions, automated payroll calculation, or general-ledger accounting.

### 3.12 Alerts, audit and reporting

| Candidate table | Placement | Purpose / notes |
|---|---|---|
| `alerts.AlertDefinitions` | C | Centrally selected alert types, thresholds, channels and recipients policy. |
| `alerts.AlertEvents` | C authoritative; branch source event may originate at B | Actual alert instances and severity/context. |
| `alerts.AlertRecipients` | C | Recipients for each alert type/event. |
| `alerts.AlertDeliveries` | C | Append-only per-channel delivery-attempt ledger; each retry is a new row with attempt sequence and outcome. |
| `alerts.AlertAcknowledgements` | C | Recipient acknowledgement; does not delete alert history. |
| `alerts.AlertActions` | C | One or more recipient notes/actions associated with an alert acknowledgement. |
| `audit.AuditEntries` | C and B local | Append-only actor/action/time/target/correlation records within each database boundary. |
| `audit.AuditChangeDetails` | C and B local | Before/after field details when required and safe to retain. |
| `audit.SecurityEvents` | C; B security events synchronized | Sign-in anomalies, device/security events and investigations. |
| `audit.SecurityEventReviews` | C | Central review outcome, reason and action for suspicious security events; no automatic account suspension is implied. |
| `reporting.ReportRunRecords` | C, optional | Versioned report execution history, validated filters, lifecycle timestamps, row count, correlation ID and protected export reference/expiry metadata. |

Reporting initially uses relational read models/projections. These are derived query projections, not a concrete business table or alternate operational authority. This inventory does not assume a separate data warehouse or analytics platform.

### 3.13 Offline and synchronization infrastructure

These are the five tables already specified in TD-12. They are infrastructure tables, not business-domain tables.

| Table | Placement |
|---|---|
| `sync.OutboxMessages` | C+B |
| `sync.InboxMessages` | C+B |
| `sync.ProcessedOperations` | C+B |
| `sync.BranchCommands` | C only |
| `sync.SyncCheckpoints` | C+B |

TD-12 is authoritative for their SQL Server physical design and ownership details. Do not create a second generic command-delivery table for the same BranchCommands purpose.

## 4. Important non-table decisions for the detailed model

The following should not automatically become tables:

- Statuses, state machines and small fixed enumerations: use stable code values unless they are centrally configurable reference data.
- Product, invoice, order, reservation, payment and refund status histories: use the owning aggregate's explicit history/event structure where required; avoid duplicate generic histories.
- Invoice number sequence: `InvoiceSequences` stores a counter, but the counter is not a primary key.
- Product images, expense attachments, maintenance photos/videos and delivery evidence: store file metadata and protected object/file references in SQL; do not default to storing large binary content in relational rows.
- Branch copies of central catalog/pricing/identity data: these are projections/snapshots, not independently editable master records.
- Report outputs and logs: persist only when there is a defined audit, retention or retrieval requirement.

## 5. Initial ownership summary

| Data area | Central DB | Each Branch DB |
|---|---|---|
| Organization, employees, roles, permissions | Authoritative | Minimum approved access/session/device/policy projection |
| Product catalog and product definitions | Authoritative | Read-only approved catalog projection |
| Suppliers and purchase orders | Authoritative | Receiving and return execution facts as assigned |
| Physical inventory, batches and movements | Consolidated projection/oversight | Authoritative |
| Pricing, promotions and coupons | Authoritative | Read-only approved versioned snapshot |
| POS invoices and shifts | Synchronized immutable history | Authoritative |
| POS payment evidence | Central reporting/reconciliation projection | Authoritative local transaction record |
| Online payment provider workflow | Authoritative | No provider authority; assigned order projection only |
| Online orders and reservation lifecycle | Authoritative coordinator | Assigned order + local stock reservation execution |
| Fulfillment and delivery | Assignment/policy/dispute authority | Picking, handover and delivery execution facts |
| Customers and loyalty | Authoritative | Restricted minimum projection/local events only as permitted |
| Expenses, payroll tracking and cash deposits | Approval/central authority | Request/execution/collection source evidence |
| Maintenance | Assignment/review/closure authority | Request and operational confirmation |
| Alerts and reports | Authoritative center and reporting | Local source events and branch-scoped operational views |
| Audit | Central actions and synchronized branch facts | Local operational/security facts |
| Durable messaging | Central command ledger and central streams | Local branch messaging state |

## 6. Coverage clarifications from approved BRS decisions

The following explicit workflows are included in the candidate table inventory and must be represented in the eventual ER model:

- Supplier invoices are registered by the Branch, matched centrally against the approved purchase order and actual received quantities (three-way match), approved by Central, and paid only by Central. Due-date reminders are generated centrally. This is not a general ledger or accounts-payable accounting module.
- Stocktake is centrally created and performed physically by Central employees at the branch. The Central system defines the scope, assignments, blind counts, recounts, per-item variance investigations and closure/cancellation reason. The Branch database enforces the scoped stock-movement freeze and records acknowledgements/authorized stock effects.
- Damaged/expired inventory is quarantined locally, submitted to Central for approval, then physically disposed by Branch staff with quantities, batches, executor, timestamp and evidence recorded.
- Customer returns are linked to the original invoice, inspected before any stock re-entry, and separately linked to refund/payment and loyalty adjustments. Exchanges are a linked return plus a separate replacement sale.
- Online delivery city/area, area-based fees, minimum order policy, pre-preparation cancellation requests and central decisions for picking unavailability are represented explicitly.
- Transfer governance and execution are central. The source/destination branch databases record only their own authorized physical stock movements and acknowledgements; they do not create cross-database foreign keys.
- Supplier-specific purchase prices are maintained centrally, while the actual cost of each received batch is stored independently on that branch's inventory batch.

## 7. Risks and questions intentionally deferred to table-level design

These are technical modeling tasks, not requests to reopen approved business policy:

1. Define exact entity boundaries and cardinalities, especially purchase receiving vs inventory batch creation, sale lines vs batch issues, returns vs inventory inspection, and online reservation coordination vs branch stock reservation.
2. Define whether a table is a true business aggregate, an append-only event, a projection, or an audit record; avoid storing the same fact as independently editable rows in multiple modules.
3. Define local transaction boundaries for POS completion, receiving, stock transfer dispatch/receipt, stocktake closure, payment/refund and website reservation acknowledgement.
4. Define concurrency controls for invoice sequence allocation, stock balance updates, batch issue, stock reservation, and payment/refund idempotency.
5. Define whether limited payroll needs any additional tables only after mapping the approved FIN-03/PAY-01 details; do not expand into payroll calculation.
6. Define retention, archival, privacy classification and file-storage references before implementation.
7. Resolve any discrepancy between the BRS index's historical review status and the owner-approved decision records by using the latest explicit owner-approved decisions; do not treat a document's old index label as a new business decision.

## 8. Current design sequence and completion boundary

1. TD-13 table inventory and Central/Branch ownership labels are the approved logical baseline; the current inventory contains 226 unique entries: 220 fully specified domain tables, five synchronization tables and one PayrollTrackingRecords placeholder.
2. TD-14 supplies the logical relationship/cardinality map. It has been reconciled with the detailed module specifications TD-15–TD-23 and physical supplements TD-32A–TD-32M.
3. The module-level cross-document reconciliation is recorded in TD-24 and TD-32. The latest merged group closures are PR #164 (Online/CRM/Fulfillment), PR #165 (Operations/Maintenance/Alerts/Audit/Reporting) and PR #166 (Inventory/Stocktake/Transfers/Quarantine/Disposal).
4. The next design task is one exhaustive Central and Branch package-level audit of every PK/FK/alternate key, unique/filtered index, CHECK, delete behavior, concurrency boundary, projection/source GUID, Outbox/Inbox command and synchronization contract.
5. Close outstanding security, retention/privacy, provider-compatibility, report-formula and SQL Server evidence gates, then obtain explicit owner approval of both frozen physical packages.
6. Produce EF Core entities/configurations and DbContexts only after the complete Central and Branch physical packages are reconciled and approved; generate separate SQL migrations only after that approval.

**No database table has been created by this document. No EF Core code, DDL, or migration is authorized by this inventory.**


## 6. TD-32 physical reconciliation addendum (2026-11-28)

This addendum updates the candidate inventory where later approved detailed physical design introduced an explicit table or clarified ownership. It does not change the business rules already approved in TD-13/TD-22/TD-23.

| Table | Placement | Reconciliation |
|---|---|---|
| `procurement.SupplierPaymentAllocations` | C | Child allocations for the Central `SupplierPayments` header. One payment may settle multiple invoices of the same supplier; allocation totals and invoice outstanding caps are validated atomically. This supersedes any earlier one-payment/one-invoice assumption. |
| `org.BranchAccessSnapshotDevices` | B | Branch-local device entries attached to a branch access snapshot; contains only the approved device-validation projection, not Central credentials or reusable tokens. |
| `org.BranchEmployeeSessions` | B | Branch-local offline employee session state; no Central password hash, security stamp or reusable Central token is copied. Offline verifier cryptography/key custody remains a separate security gate. |
| `pricing.PromotionUsageQuotas` | C authority; B finite quota projection | Central-issued finite per-Branch quota for offline promotion use where a global/cross-Branch cap exists. Branch consumption is locally atomic against its assigned quota and is synchronized idempotently. |
| `pricing.CouponUsageQuotas` | C authority; B finite quota projection | Central-issued finite per-Branch coupon quota where a global/customer cap must be enforced offline. No unbounded local redemption is allowed. |

The TD-32I/TD-32J/TD-32L physical mappings also clarify ownership and implementation constraints for the existing TD-13 table groups covering Online/CRM/Fulfillment and Operations/Maintenance/Alerts/Audit/Reporting. They do not silently add an address book, guest checkout, split orders, automatic substitution, delivery proof, payroll calculation, or a general ledger.

**Authority rule:** where TD-32A–TD-32L gives an explicit later physical mapping, use that mapping together with the existing detailed module specification. Preserve TD-29, TD-31 and TD-12 precedence rules recorded in TD-32.


## 9. Owner-approved Central schema reconciliation directions (2026-11-29)

The added Identity tables auth.LoginAttempts and auth.CustomerSessions, payments.PaymentProviderAccounts, procurement.PurchaseOrderRevisions and payments.RefundExecutions are included in their owning module inventories in section 3; their detailed physical mappings remain subject to the TD-32 review/approval gate. The remaining Central/Branch projection and authority clarifications are recorded below.
Central also stores read-only, idempotent synchronized projections of Branch-authoritative Warehouses/WarehouseLocations, InventoryBatches, InventoryMovements/Lines, InventoryBalances, StockReservations, StockTransferReceiptLines, InventoryQuarantines, InventoryDisposalRequests/Lines and InventoryDisposals/Lines. StockReservationAllocations remain Branch-only. StockTransferReceiptLines are Branch source facts with a Central-generated projection key. StocktakeScopeLineBatchSnapshots and StocktakeVarianceDecisionAllocations are Central-owned governance/evidence rows. Each Branch-originated header/fact projection includes SourceBranchId and SourceRecordId, with unique (SourceBranchId, SourceRecordId); child rows use local parent FKs and retain stable source record GUIDs. Central stocktake, transfer, reorder and expiry policy tables are authoritative Central records as defined in TD-32L.

PromotionUsageQuotas and CouponUsageQuotas are Central authority tables with finite Branch projections. Their exact SQL types, status codes, constraints and indexes are defined in TD-32F section 11.

SupplierPayments is a payment header with SupplierPaymentAllocations only; no invoice FK is stored on the header. SupplierInvoices carries a preserved SupplierInvoiceNumber plus required NormalizedSupplierInvoiceNumber. CategoryCode preserves user-entered casing while enforcing case-insensitive/accent-sensitive uniqueness as defined in TD-32B.


Add Branch-owned `payments.RefundExecutions` as the immutable cash handover record. It references RefundId by GUID correlation (no cross-database FK), links to the local CashDrawerTransaction and Employee, and is unique by RefundId/OperationId. POS Refunds are Branch-authoritative; Central stores a read-only synchronized copy. Online Refunds are Central-authoritative for approval and are executed at the responsible Branch through a durable command using the same RefundId.

TD-32L also defines Branch-originated `inventory.StockIncreaseRequests` with a Central review projection and Central-owned `inventory.StockIncreaseRequestDecisions`; the request source remains Branch and approval authority remains Central.


## 10. TD-32M inventory table reconciliation — 2026-12-03

TD-32M adds the Central `StocktakeScopeLineBatchSnapshots` and `StocktakeVarianceDecisionAllocations` tables and the Branch-authoritative `StockTransferReceiptLines` table with a synchronized Central projection. Stock quantities and stocktake scopes use the Product inventory base unit; reservations retain the commercial order unit and immutable conversion evidence. The complete column/FK/index definitions are in TD-32M and supersede the earlier one-receipt-per-transfer-line inventory listing.


## 11. Final inventory reconciliation checkpoint — 2026-12-03

The current 226-entry inventory has been cross-checked against TD-14 relationships, TD-15–TD-23 detailed module schemas, TD-32A–TD-32M physical mappings and TD-34 stable numeric codes. The module-level reconciliation is complete, including the Online/CRM, Operations and Inventory closures merged in PRs #164–#166. No new table is introduced by this checkpoint.

The remaining task is package-level validation: prove every inventory entry has exactly one approved authority/placement and a complete physical definition; every physical table appears in TD-13; every relationship is represented in TD-14 or explicitly documented as a cross-database GUID correlation; and every persisted status/type/reason code maps to a named physical CHECK contract. Final owner approval of both physical packages remains required before EF Core, DDL or migrations.