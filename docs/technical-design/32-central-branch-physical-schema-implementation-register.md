# TD-32 — Central and Branch Physical Schema Implementation Register

**Version:** 0.1  
**Status:** Module-level physical mappings and documented reconciliation complete; final whole-package Central/Branch verification and explicit sign-off remain.  
**Date:** 2026-11-28  
**Depends on:** TD-12 through TD-31.  
**Purpose:** Establish the authoritative physical table boundary for the Central database and each Branch database before DbContext configuration and migrations are generated.

> This register is not a migration and does not authorize a partial production database. The detailed table definitions in TD-12 and TD-15 through TD-21 remain the source specifications where present. Missing detailed modules must be completed before their tables are added to the corresponding DbContext/migration.

## 1. Physical database boundaries

- Central database: `Supermarket_Central`.
- One independent database per Branch: `Supermarket_Branch_{BranchCode}`.
- No cross-database foreign keys, joins, distributed transactions, or shared DbContext.
- Central owns centrally governed master data, approvals, online workflows, and synchronized Branch facts/projections.
- Each Branch owns its physical stock, POS sales, shifts, cash drawer, local receiving/fulfillment execution facts, and durable local messaging state.
- A projection is read-only locally and cannot become a second authority.
- Every PK is application-generated UUID v4 (`Guid` / SQL `uniqueidentifier`); UTC instants are `datetime2(3)`; JOD amounts and quantities use `decimal(18,3)`; mutable concurrency-controlled rows use `rowversion`.
- Delete behavior defaults to Restrict/No Action. Historical financial, stock, audit and synchronization facts are not cascade-deleted.

## 2. Authoritative corrections applied during reconciliation

1. **Identity exclusivity:** TD-29 supersedes the earlier TD-15/TD-13 physical-enforcement suggestion. `auth.Users.AccountType` plus Application Layer validation governs exactly one Employee or Customer profile. No XOR CHECK/trigger/shared registry is introduced.
2. **Supplier payments:** TD-31 supersedes the old one-payment/one-invoice assumption in TD-17. Central `SupplierPayments` is a payment header with `SupplierPaymentAllocations`; one payment may settle multiple invoices. Allocation totals and invoice outstanding caps are checked transactionally.
3. **Rounding:** TD-31 fixes the final invoice rounding rule to .NET `MidpointRounding.AwayFromZero`; intermediate calculations retain precision.
4. **Offline identity:** Branch stores only a protected local verifier/session representation, never Central password hashes, reusable Central tokens or security stamps. Cryptographic design/key lifecycle remains a security gate.
5. **Synchronization:** TD-12 is the sole physical authority for `sync.OutboxMessages`, `sync.InboxMessages`, `sync.ProcessedOperations`, `sync.BranchCommands`, and `sync.SyncCheckpoints`. No duplicate generic command-delivery table is allowed.
6. **No database-level cross-site references:** Any identifier that points to a record in the other database is a correlation GUID, not an FK.

## 3. Central database table register

The following table groups are created only in Central unless explicitly marked as a synchronized Central projection.

### 3.1 Organization and Identity
- `auth.Users`, `auth.UserRoles`, `auth.LoginAttempts`, `auth.CustomerSessions`
- `org.Branches`, `org.Employees`, `org.EmployeeBranchAssignments`
- `org.Roles`, `org.Permissions`, `org.RolePermissions`, `org.EmployeePermissionGrants`
- `org.RegisteredDevices`, `org.EmployeeSessions`, `org.RuntimePolicies`
- Central publication/administrative metadata for Branch access snapshots only where required; Branch snapshot employee/permission rows remain Branch-owned.

Identity decisions: Username and normalized username are required and unique; login is username + password only. Email/phone are optional contact methods, not login names. At least one contact method must be confirmed to activate/login. Five failed attempts cause a 15-minute lockout. Idle timeout is 30 minutes. Disabled accounts revoke active sessions. Password minimum is 12 characters and must be changed after creation/reset. MFA is not enabled in this release. Login attempts are recorded in `auth.LoginAttempts` (UserId nullable for unknown accounts; never store secrets). The exact Identity mapping is completed in the Identity physical sub-specification before migration. The approved login-attempt audit table is `auth.LoginAttempts`; its nullable UserId supports unknown usernames.

### 3.2 Product catalogue
- `catalog.ProductCategories`, `catalog.Brands`, `catalog.Countries`, `catalog.Products`
- `catalog.ProductBranchAvailability`, `catalog.ProductBarcodes`, `catalog.ProductUnits`, `catalog.ProductUnitConversions`
- `catalog.CompositeProductComponents`, `catalog.ProductAttributeDefinitions`, `catalog.ProductAttributes`, `catalog.ProductMedia`
- Central decision authority for `catalog.ProductRequests`, `catalog.ProductRequestLines`, `catalog.ProductRequestDecisions`; Branch retains its originating request copy.

Product decisions: globally unique immutable SKU; canonical active barcode cannot be assigned to multiple products; one inventory base unit per product and multiple sellable units are allowed; UnitKind values are Piece, Weight, Volume, Length and Package; typed attributes are Text, Number, Boolean and Date; media binaries live in protected object storage with SQL metadata; composite-product cycles are prohibited; category changes remain auditable.

### 3.3 Supplier and procurement authority
- `procurement.Suppliers`, `procurement.SupplierContacts`, `procurement.SupplierProductTerms`, `procurement.SupplierReturnTerms`, `procurement.SupplierProductPrices`, `procurement.SupplierProductIdentifiers`
- `procurement.PurchaseRequests`, `procurement.PurchaseRequestLines`, `procurement.PurchaseRequestDecisions`, `procurement.PurchaseRequestDecisionLines`
- `procurement.PurchaseOrders`, `procurement.PurchaseOrderLines`
- Central synchronized projections of `procurement.PurchaseReceipts` and `procurement.PurchaseReceiptLines`; Central-owned `PurchaseReceiptDecisions` and `PurchaseReceiptDecisionLines`
- Central approval copies of `procurement.SupplierInvoices` and `procurement.SupplierInvoiceLines`; `SupplierInvoiceMatchLines`, `SupplierInvoiceDiscrepancies`, `SupplierInvoiceDueDates`
- `procurement.SupplierPayments`, `procurement.SupplierPaymentAllocations`, `procurement.PurchaseOrderRevisions`
- Central workflow copies of `procurement.SupplierReturns`, `procurement.SupplierReturnLines`, `procurement.SupplierReturnSettlements`, and synchronized `SupplierReturnEvents`.

Supplier decisions: centrally assigned immutable SupplierCode; one active primary contact per supplier; multiple suppliers per product; supplier product identifiers are unique within a supplier; supplier prices are effective-dated and do not rewrite PO snapshots; supplier return terms are versioned; statuses Pending/Approved/Suspended; no new PO for a non-Approved supplier; referenced suppliers are not deleted.

Purchasing/receiving decisions: a request may contain multiple lines; approval does not automatically create a PO; each PO belongs to one supplier; a request may be fulfilled by multiple POs; approved PO amendments are explicit audited revisions; partial receipts are allowed; exceptional receiving requires Central authorization before stock entry; excess quantities remain unavailable until approved; accepted stock and its batch/movement effects are atomic in the Branch DB; actual batch cost is retained independently from the quoted/ordered price. Supplier invoice matching is three-way (PO, receipt, invoice); one invoice line may match multiple receipt lines. Supplier payments are Central-only and use payment header plus allocation rows.

### 3.4 Inventory governance
- Central stocktake workflow: `inventory.Stocktakes`, `StocktakeScopeLines`, `StocktakeFreezeAcknowledgements`, `StocktakeAssignments`, `StocktakeLines`, `StocktakeRecounts`, `StocktakeVarianceCases`, `StocktakeVarianceDecisions`, `StocktakeSessionEvents`.
- Central transfer authority: `inventory.StockTransfers`, `StockTransferLines`, `StockTransferEvents`; synchronized `StockTransferBranchEvents`.
- Branch-originated disposal requests and lines are synchronized to Central as read-only projections: `inventory.InventoryDisposalRequests`, `InventoryDisposalRequestLines`. Central owns append-only `InventoryDisposalDecisions` and `InventoryDisposalDecisionLines`; Branch disposal executions/lines are synchronized to Central only after the physical movement commits.
- Central owns `inventory.ReorderPolicies` and `inventory.ExpiryAlertPolicies`; Branch-originated `inventory.StockIncreaseRequests` are synchronized as read-only Central projections, and Central owns `StockIncreaseRequestDecisions`.
- Central synchronized read-only projections of Branch warehouses/locations, batches, balances, movements, reservations, quarantines, disposal requests/lines, disposal execution/lines and stock-increase requests. Warehouse/location reference projections are required because Central stock facts and stocktake/reorder scopes use Central-local FKs; Branch remains authoritative for the source configuration.

### 3.5 Pricing and promotions
- `pricing.PriceVersions`, `pricing.ProductPrices`, `pricing.PromotionVersions`, `pricing.Promotions`, `pricing.PromotionConditions`, `pricing.PromotionRewards`, `pricing.Coupons`, `pricing.PromotionUsageQuotas`, `pricing.CouponUsageQuotas`
- Central authority for `pricing.CouponRedemptions` and `pricing.PromotionRedemptions`, with synchronized Branch use events as specified by Offline rules.
- Branch-applied version/hash records remain Branch-owned.

Promotion decisions: no stacking by default; explicit opt-in stacking only; priority descending then PromotionId ascending; allowlisted versioned condition/reward operators only; no executable SQL/C#/script stored in data; snapshots retained on invoices/orders.

### 3.6 Payments and online commerce
- Central provider authority: `payments.PaymentProviders`, `PaymentProviderAccounts`, `PaymentProviderConfigurations`, `PaymentMethods`, `PaymentProviderEvents`, `PaymentReconciliations`, `PaymentReconciliationLines`.
- `payments.PaymentTransactions` and `PaymentAttempts` for online transactions; Central-owned online refund/exception workflows and synchronized Branch refund facts as specified by TD-21.
- `online.Carts`, `CartLines`, `Orders`, `OrderLines`, `OrderStatusHistory`, `OrderReservations`, `OrderDeliveryDetails`, `DeliveryCities`, `DeliveryAreas`, `DeliveryFeeRules`, `FreeDeliveryRules`, `StorePolicies`, `OrderCancellationRequests`, `OrderCancellationDecisions`, `OrderCancellationDecisionLines`, `OrderNotifications`, `NotificationDeliveryAttempts`.
- `fulfillment.FulfillmentTasks`, `FulfillmentExceptionDecisions`, `FulfillmentExceptionDecisionLines`, `DeliveryShiftCoordinators`, `DeliveryAssignments`, `PickupRetentionPolicies`, `PickupNonCollectionCases`, `PickupNonCollectionDecisions`, `DeliveryDisputes`, `DeliveryDisputeDecisions`.
- Central immutable synchronized POS history projections: `sales.CashierShifts`, `sales.CashDrawerTransactions`, `sales.CashDrawerReconciliations`, `sales.SalesInvoices`, `sales.SalesInvoiceLines`, `sales.SalesInvoiceDiscounts`, `sales.SalesInvoiceLineAttributeSnapshots`, `sales.SalesInvoiceBatchIssues`, `sales.CompositeSaleComponentIssues`, `sales.SalePaymentAllocations`, `sales.SalesReturns`, `sales.SalesReturnLines`, `sales.SalesReturnBatchAllocations`, `sales.SalesReturnInspections`, `sales.SalesReturnDispositions` and `sales.ExchangeLinks`. Central also keeps a review copy of Branch-originated `sales.InvoiceCancellationRequests`; `sales.InvoiceCancellationDecisions` and `sales.SalesReturnExceptionDecisions` are Central-owned decisions, not Branch projections. `sales.SuspendedSales`, `sales.SuspendedSaleLines`, `sales.InvoiceSequences` and `sales.InvoicePrintRecords` remain Branch-only. Branch remains the source of physical execution; Central history rows are immutable projections, not a second editable authority. Every synchronized row preserves `SourceBranchId` and `SourceRecordId` with a unique source-identity key; any parent-child FK is local to the receiving Central database, never cross-database.

### 3.7 Customer, loyalty and complaints
- `crm.Customers`, `CustomerPhoneVerifications`, `CustomerDuplicateResolutions`, `LoyaltyProgramRules`, `LoyaltyAccounts`, `LoyaltyPointTransactions`, `LoyaltyPointLots`, `LoyaltyPointLotAllocations`, `CustomerComplaints`, `ComplaintActions`, `ComplaintAssignments`.
- Central is authoritative for customer profile, loyalty ledger/balance, complaints and duplicate resolution. Branch may hold only restricted customer projections and permitted Offline earning events. Loyalty redemption remains Online-only.

### 3.8 Operations, maintenance, alerts, audit and reporting
- `operations.ExpenseCategories`, `ExpenseApprovals`, `PayrollTrackingRecords` (placeholder only), `CashDeposits`, `CashDepositLines`; Central holds the synchronized metadata/reference projection of Branch-originated `ExpenseRequestDocuments` and review projections for `ExpenseRequests` and `ExpenseExecutions`.
- `maintenance.MaintainableAssets`, `MaintenanceAssignments`, `MaintenanceWorkLogs`, `MaintenanceDocuments`, `MaintenanceRequestEvents`; Central owns technician work/cost facts and workflow copies for `MaintenanceRequests`, while Branch confirmation evidence for `MaintenanceWorkLogs` is synchronized from the Branch-side copy/projection.
- `alerts.AlertDefinitions`, `AlertEvents`, `AlertRecipients`, `AlertDeliveries`, `AlertAcknowledgements`, `AlertActions`.
- `audit.AuditEntries`, `AuditChangeDetails`, `SecurityEvents`, `SecurityEventReviews`.
- Optional `reporting.ReportRunRecords`; reporting read models are projections, not alternate authorities.

### 3.9 Central synchronization
- `sync.OutboxMessages`, `sync.InboxMessages`, `sync.ProcessedOperations`, `sync.BranchCommands`, `sync.SyncCheckpoints`.
- TD-12 remains the exact physical definition for these five tables.

## 4. Branch database table register

### 4.1 Local access and approved snapshots
- `org.BranchAccessSnapshots`, `org.BranchAccessSnapshotEmployees`, `org.BranchAccessSnapshotPermissions`, `org.BranchAccessSnapshotDevices` (new projection table), `org.BranchEmployeeSessions` (new local session-state table), `org.BranchRuntimePolicies`.
- Minimum approved device/session/offline verifier state only; never copy Central password hashes, security stamps or reusable tokens.

### 4.2 Read-only Central projections
- Product catalogue: categories, brands, countries, products, branch availability, barcodes, units, conversions, composite components, attribute definitions/values and media metadata.
- Supplier/product references and approved PO/receiving task projection where required.
- Approved price/promotion/coupon snapshots and version metadata, including read-only Branch projections of `pricing.PromotionUsageQuotas` and `pricing.CouponUsageQuotas`. Each projection preserves the Central quota GUID, source version and payload hash; it has no cross-database FK, and local quota consumption commits atomically with its redemption event.
- Restricted customer/loyalty projections only for approved workflows; no local loyalty redemption.
- Asset/reference and policy projections needed for Branch execution.
- Each projection stores Central source ID, source version, synchronization metadata and local application status; it is never locally editable as master data.

### 4.3 Branch operational authority
- Procurement: originating `PurchaseRequests` and lines; authoritative `PurchaseReceipts` and lines; originating supplier invoice registration and lines; physical supplier return execution events and request evidence.
- Inventory: `inventory.Warehouses`, `WarehouseLocations`, `InventoryBatches`, `InventoryBalances`, `InventoryMovements`, `InventoryMovementLines`, `StockReservations`, `StockReservationAllocations`, `StocktakeLocks`, `InventoryQuarantines`, Branch-originated `InventoryDisposalRequests`/`InventoryDisposalRequestLines` and their physical disposal execution records/lines, plus Branch-originated `StockIncreaseRequests`.
- POS: `sales.CashierShifts`, `CashDrawerReconciliations`, `SuspendedSales`, `SuspendedSaleLines`, `CashDrawerTransactions`, `SalesInvoices`, `SalesInvoiceLines`, `SalesInvoiceLineAttributeSnapshots`, `SalesInvoiceDiscounts`, `SalesInvoiceBatchIssues`, `CompositeSaleComponentIssues`, `SalesReturns`, `SalesReturnLines`, `SalesReturnBatchAllocations`, `SalesReturnInspections`, `SalesReturnDispositions`, `ExchangeLinks`, `InvoiceSequences`, `SalePaymentAllocations`, `InvoicePrintRecords`.
- Payments/refunds: local POS `PaymentTransactions` (including cashier-recorded outcomes from independent bank terminals), local cash refunds and refund execution records, and originating refund-method exception requests. `PaymentAttempts` is Central-only for online provider attempts. No Branch provider authority or provider callback processing.
- Fulfillment: `PickingSessions`, `PickingLines`, `PickingLineScans`, `DeliveryAttempts` (completion recorded on the attempt row; no separate proof entity), `FailedDeliveryReturns`, `FailedDeliveryReturnLines`, `DeliveryReturnInspections`, `PickupHandovers`; assigned Central Picking plus Delivery/Pickup tasks, exceptions and assignments are read-only projections.
- Operations: originating `ExpenseRequests`, Branch-source metadata rows for `ExpenseRequestDocuments` (Central keeps a synchronized protected reference/checksum copy), execution evidence `ExpenseExecutions`, originating `MaintenanceRequests`, and the Branch-side confirmation copy/projection of `maintenance.MaintenanceWorkLogs` (Central retains technician work/report/cost authority). The exact Branch-side work-log projection columns remain part of the final row-by-row physical package audit.
- Audit: local `audit.AuditEntries`, `AuditChangeDetails`, `SecurityEvents`.
- Synchronization: `sync.OutboxMessages`, `sync.InboxMessages`, `sync.ProcessedOperations`, `sync.SyncCheckpoints`; no `sync.BranchCommands`.

## 5. Physical schema supplements completed under delegated authority

- TD-32A: Central Identity and Organization physical schema, including `auth.LoginAttempts` and unified Identity mapping.
- TD-32B: Central Product Catalog physical decisions and indexes.
- TD-32K: Bilingual Product Catalog physical mapping for Central and Branch, including paired Arabic/English columns, typed attribute text values, product request proposals, EF Core owned-value mapping and versioned projection requirements.
- TD-32C: Central Suppliers, Purchasing, Receiving, invoice matching, supplier returns and multi-invoice payment allocations.
- TD-32D: Branch access snapshots, local session state and Offline policy projection. Adds `org.BranchAccessSnapshotDevices` and `org.BranchEmployeeSessions` to the Branch physical inventory.
- TD-32E: Branch inventory balances, batches, ledger, exact reservation allocations, stocktake freeze, quarantine and disposal.
- TD-32F: Central pricing/promotions, deterministic rules, atomic Branch publication and offline quota allocation. Adds Central `pricing.PromotionUsageQuotas` and `pricing.CouponUsageQuotas` with Branch-local projections.
- TD-32G: Branch POS, sales, invoice sequencing, cash shifts/drawer, returns, inspection, exchanges and cancellation compensation.
- TD-32H: Central online provider payments, Branch POS tender evidence, cash-only customer refunds and concurrency-safe refund caps.
- TD-32I: Central online commerce, customer, loyalty, complaints and fulfillment physical mapping aligned to TD-22; defines restricted Branch assigned-order projection and execution boundary. Reconciled 2026-12-03 for source-specific 15-minute/5-hour reservations, two-task-per-order fulfillment, Online-only loyalty redemption and Branch execution indexes/constraints.
- TD-32J: Operations, expenses, maintenance, alerts, audit, reporting and Branch execution physical mapping aligned to TD-23; payroll remains a tracking placeholder.
- TD-32L: Central stocktake governance, transfer authority, replenishment/expiry policies and versioned read-only projections of Branch inventory state; movement/disposal facts remain append-only.
- TD-32M: Branch inventory reconciliation, variance allocation, partial transfer receipt and Central inventory snapshot closure.

These supplements refine or supersede earlier logical wording where explicitly stated. TD-32I and TD-32J translate existing TD-22/TD-23 definitions into physical ownership, constraints, idempotency and transaction boundaries; they do not replace their detailed column inventories. They must be reconciled back into TD-13/TD-14 and module specifications before migrations.

**Numeric-code design status (reconciled 2026-12-02):** TD-34 Sections 2–16 and 21 provide the owner-approved stable catalogues for assigned code families, including Branch `org.BranchAccessSnapshotPermissions.Effect` (`Granted=1`, `Denied=2`). TD-34 Section 6 maps persisted numeric columns to named CHECK design contracts. The repository audit now inventories 19 existing Domain enum declarations in TD-34 §18 and TD-35; all four additional declarations found in the source audit are included. These remain design contracts only, not executable DDL or proof of deployed constraints. Actual EF/SQL parity and SQL Server 2025 integration evidence remain open.

## 6. EF Core implementation boundary

- One `CentralDbContext` in `Central.Infrastructure`; one `BranchDbContext` in `Branch.Infrastructure`.
- Entity configurations are grouped by module and explicitly map schema, table, key, precision, max lengths, constraints, filtered indexes and rowversion.
- Migrations are isolated: Central migrations only modify Central DB; Branch migrations only modify the selected Branch DB.
- No Domain/Application project references EF Core.
- Do not generate a partial initial migration until every table in the applicable first-release schema has an approved physical definition.
- Use SQL Server integration tests for constraints, filtered unique indexes, rowversion, idempotency, stock concurrency, refund caps, and atomic sequences.

## 7. Implementation sequence

1. Finalize Central detailed physical definitions in this order: Identity/Organization; Product Catalog; Suppliers/Procurement/Receiving/Invoices; Supplier Payments; Pricing/Promotions; Online Orders/Payments; Customers/Loyalty; approvals/operations/maintenance/alerts/audit/reporting; Central synchronization.
2. Finalize Branch detailed physical definitions: Access/Offline; projections; Inventory/Batches/Reservations; POS/Sales/Returns; Shifts/Cash Drawer; Receiving/Fulfillment; Branch synchronization.
3. Reconcile every FK, cross-database correlation GUID, index, numeric code/CHECK, snapshot, audit and transaction boundary against TD-13, TD-14, TD-24, TD-26, TD-31 and TD-34.
4. Approve the completed Central and Branch schema packages.
5. Add entities, configurations and the two DbContexts; create the initial migrations and validate them against SQL Server 2025.
6. Implement the first vertical slice only after schema migration succeeds.

## 8. Known completion gates

- TD-22/TD-32I and TD-23/TD-32J documentation reconciliations are closed in TD-24 §§14.6–14.7. Inventory/stocktake/transfer reconciliation across TD-18/TD-32E/TD-32L/TD-32M is closed in TD-24 §14.8. Their SQL Server, security, retention and report-acceptance evidence remains open.
- TD-32A now defines `auth.LoginAttempts` and `auth.CustomerSessions`; custom Identity EF Core mappings still require integration validation before Identity migration.
- Supplier payment header/allocation structure and immutable PurchaseOrderRevisions are physically specified in TD-32C; integration tests must validate same-supplier allocation and outstanding-payable concurrency.
- Any Central projection of Branch facts must retain source BranchId and source record GUID and must not be treated as a second editable authority. POS invoice, line and attribute-snapshot projections use a unique `(SourceBranchId, SourceRecordId)` idempotency key and local parent-child FKs only.
- SQL Server integration/build validation is still required in an environment with the .NET 10 SDK and SQL Server 2025.
- TD-32L/TD-32M stocktake, transfer, variance allocation, projection idempotency, named numeric CHECKs and policy indexes have documented physical contracts; SQL Server integration tests remain required before production migrations are accepted. TD-32M's three inventory tables and TD-20's invoice-line attribute snapshot are represented in the 226-entry TD-13 inventory.
- Numeric code catalogues and named-CHECK design mappings are documented for assigned fields in TD-34/TD-32A–TD-32M, including the owner-approved Branch snapshot permission result in TD-34 §21. The remaining work is final physical package reconciliation/owner approval, followed by actual EF/SQL implementation and SQL Server 2025 proof; do not treat documentation closure as implementation authorization.

## 9. Approval record

This register applies the delegated design authority granted by the project owner on 2026-11-28. It records design decisions for implementation; it does not authorize merging a pull request or deploying a database.


## 10. Approved Central reconciliation package — 2026-11-29

The owner approved the following physical-design clarifications for incorporation before schema sign-off:

- TD-32A adds Central auth.CustomerSessions, separate from org.EmployeeSessions; idle timeout is 30 minutes and only token hashes are persisted.
- TD-32B preserves CategoryCode exactly as entered and enforces case-insensitive/accent-sensitive uniqueness in Application validation and SQL.
- TD-32C removes SupplierInvoiceId from SupplierPayments header, requires CreatedByUserId, introduces SupplierInvoiceNumber normalization and immutable PurchaseOrderRevisions.
- TD-32F specifies exact SQL types, quota status codes, checks and filtered unique indexes for promotion/coupon usage quotas.
- TD-32H adds PaymentProviderAccounts; provider event identity/idempotency is scoped to that stable account.
- TD-21/TD-32H define refund authority by channel: POS Branch authority with Central synchronized history; Online Central approval and Branch cash execution using the same RefundId/OperationId.
- TD-23/TD-32J standardize audit actor identity as ActorId, interpreted through ActorType.
- TD-32L specifies Central stocktaking, transfers, policy authority and Branch-originated stock projection schema.

TD-32L is a physical design supplement only. It does not authorize DDL, EF Core entities or migrations. Central and Branch full schema approval remains a separate gate.


## 11. Approved Branch inventory reconciliation package — 2026-11-29

The owner approved TD-32M and its nine-point recommendation package. The following design decisions are binding for physical mapping and implementation:

- Inventory quantities, stocktake scopes and variance allocations use the Product inventory base unit; commercial units are converted with a retained conversion snapshot.
- Stocktake expected quantity is physical OnHandQuantity. Central retains exact batch/location snapshots, including reserved, quarantined and other-unavailable buckets.
- Variance decisions require batch/location allocations and explicit cost handling. Partial approvals leave the remainder open; they do not resolve the case.
- Partial inter-branch receipt uses separate receipt-line identities and one destination batch per accepted installment. OriginalQuantity remains immutable; receipt totals are derived from receipt lines.
- Batch lifecycle is based on aggregate balances and Branch-local expiry date. Partial quarantine does not make unaffected quantities unavailable.
- Movement location rules are explicit for every movement type; QuarantineRelease is code 12 and Reversal references and fully reverses one original movement.
- Stocktake locks are normalized to ProductId + location scope and enforced transactionally against all stock mutations.
- Central projections remain read-only, source-identified and versioned; no cross-database FK or distributed transaction is introduced.
- TD-32M SQL Server 2025 concurrency/idempotency tests are mandatory before production approval.

TD-32M closes the previously open TD-24 partial-receipt gate. This approval records design authority only. The complete Central and Branch physical schema packages still require final reconciliation/sign-off before EF Core DbContexts or migrations.


## 11. Numeric-code and Domain inventory reconciliation — 2026-12-02

The owner-approved Branch snapshot permission result is closed in TD-34 §21 and reflected in TD-32D and TD-32A §13. Earlier unresolved wording in this register and TD-32A §12 is historical and superseded by that decision.

A source-level review found 19 existing persisted Domain enum declarations, not 15. The four declarations omitted from the earlier inventory are `SalePaymentAllocationStatus`, `InventoryQuarantineReason`, `InventoryQuarantineStatus` and `InventoryDisposalRequestStatus`. Their current source declarations and physical mappings are now included in TD-34 §18 and TD-35 §2. No enum source code or numeric assignment was changed.

The current CSV row counts after the 2026-12-05 register completion are: TD-37 has 252 data rows, TD-38 has 212, TD-39 has 182 and TD-40 has 212. TD-34 §§19.7–19.8 report that all 182 registry families have at least one physical mapping row, no registry family is unmatched, and 212/212 numeric predicate comparisons match. These are static document comparisons; they do not prove SQL Server constraints exist or have been executed. TD-32M separates the Branch source `BranchEventType` column from the Central projection `EventType` column while preserving the same StockTransferBranchEventType value set.

Implementation evidence remains separate: BranchDbContext, Branch EF configurations, migrations and Branch SQL Server integration coverage are not established by this documentation reconciliation. The existing CentralDbContext is a partial Product Catalog persistence boundary and must not be described as absent or as a complete Central schema implementation.


## 12. Snapshot Domain and activation design approval — 2026-12-02

The owner approved the Snapshot design package and its lifecycle rules:

- **POS invoice attributes:** SalesInvoiceLineAttributeSnapshots are created only at invoice completion from the latest Branch-local catalogue projection, keyed by SalesInvoiceLineId, and persisted atomically with invoice completion/payment/stock/Outbox. Only applicable active definitions with present valid values are captured; inactive definitions and unset values are omitted. Boolean false and numeric zero are valid actual values. Completed snapshots are immutable and independent of live attribute definitions.
- **Branch access snapshot:** canonical payload bytes are versioned and deterministic; SHA-256 is checked over the exact transmitted bytes. Hash verification is separate from authenticated sender verification. Snapshot rows are staged and validated before atomic activation; same-version/same-hash replay is idempotent, while same-version/different-hash and older versions are rejected.
- **Session continuity:** during activation, valid sessions are rebound to the new active snapshot without extending their original absolute or idle deadlines. Sessions whose employee/device/Branch/session validity fails are revoked atomically. Permissions are evaluated against the new active snapshot per request; missing permission means denied and does not by itself revoke an otherwise valid session.
- **Implementation boundary:** these approvals close the Domain/Application design direction only. They do not approve new physical columns or tables, and they do not authorize C# entities, EF mappings, BranchDbContext, DDL or migrations. Physical schema reconciliation and explicit approval remain mandatory first. Offline verifier cryptography/key custody remains a separate security gate.

The detailed contracts and acceptance criteria are in docs/technical-design/41-snapshot-domain-and-activation-design.md.


## 13. Product Catalog numeric and media contract closure — 2026-12-02

The owner approved and this package reconciles the previously missing Product Catalog code and media contracts:

- Stable numeric assignments and exact named CHECK predicates for ProductBranchAvailabilityStatus, ProductBarcodeType, ProductMediaType, ProductRequestStatus and ProductRequestDecision are recorded in TD-32B §11 and TD-34 §22.
- The supported initial barcode symbology list is closed and format-specific validation is recorded in TD-32B §11.2. Barcode canonicalization remains trim-surrounding-whitespace only; leading zeros and symbology-specific data are preserved.
- ProductMedia now has explicit `ContentType nvarchar(100) NOT NULL`, `SizeBytes bigint NOT NULL` with `SizeBytes > 0`, `Sha256Hash binary(32) NOT NULL`, and `OriginalFileName nvarchar(255) NULL`. MediaType Image=1 remains separate from the concrete MIME type.
- TD-35 and TD-40 record the physical code/predicate parity mapping.

This closes the Product Catalog documentation/design gaps for numeric codes and media metadata. It does not establish Domain enum implementations, EF mappings, SQL CHECK constraints, DbContexts, migrations, upload-service limits or SQL Server execution evidence. The Suppliers and Procurement design group (TD-17 / TD-32C) was subsequently completed in four owner-approved physical-mapping batches in TD-32C §§17–20 and reconciled in TD-24 §§14.39–14.42. The complete Central and Branch physical-schema approval gate remains in force.


## 14. POS / Sales / Returns physical reconciliation — 2026-12-02

The owner approved the POS reconciliation package. TD-20, TD-14, TD-24, TD-32G and TD-34 are aligned as follows:

- Invoice cancellation request codes are `Submitted=1`, `Approved=2`, `Rejected=3`, `Expired=4`, `Applied=5`; the matching Branch/Central review-copy CHECK predicate is `RequestStatus IN (1,2,3,4,5)`.
- Exactly one final Central cancellation decision is allowed per request, enforced by UNIQUE on `InvoiceCancellationDecisions.InvoiceCancellationRequestId`. A reconsideration requires a new request.
- Branch cancellation application remains atomic and idempotent. `Applied=5` means the invoice cancellation and all required local compensations have committed; Central approval alone does not change the invoice.
- TD-20 now explicitly maps per-quantity return inspections and their dispositions, including `InspectedQuantity`, required `SalesReturnInspectionId`, composite FK to the matching return line, and transactionally enforced quantity caps.
- A non-zero shift cash difference requires a reason. Failed payment attempts before sale completion do not consume invoice numbers; committed numbers are never reused and gaps are allowed.
- New-batch restoration of sellable returns and versioned SHA-256 rendered invoice artifacts are reflected in the detailed design. Artifact retention remains governed by the legally validated retention matrix.

This is a documentation and physical-design reconciliation only. It does not authorize BranchDbContext/CentralDbContext changes, EF configurations, DDL or migrations. SQL Server concurrency, idempotency, lineage and integrity tests remain evidence gates, and final Central/Branch package reconciliation and explicit approval remain mandatory.


## 15. Payments / Refunds physical reconciliation — 2026-12-03

The approved Payments/Refunds reconciliation is incorporated into the Central physical package:

- `payments.PaymentReconciliations.PaymentProviderAccountId` is required and references `payments.PaymentProviderAccounts`; `PaymentProviderId` is not duplicated on the reconciliation.
- Settlement uniqueness is `(PaymentProviderAccountId, SettlementReference)`. One reconciliation covers one provider account; multi-account source files/API results are split by account.
- Reconciliation source evidence is physically represented by required `SourceReference nvarchar(500)`, `SourcePayloadHash binary(32)`, `SettlementTimeZoneId nvarchar(100)` and nullable validated-JSON `SanitizedImportMetadata nvarchar(max)`.
- `RefundMethodExceptionDecisions.RefundMethodExceptionRequestId` has a required UNIQUE constraint/index, consistent with the previously approved single-final-decision rule.
- TD-14 relationship inventory and TD-21/TD-32H are reconciled to these physical constraints.

This is documentation/design closure only. No EF Core configuration, DbContext, DDL or migration is authorized. Provider adapter compatibility, legal retention/privacy and SQL Server integration tests remain separate completion gates.


## 16. Operations / Maintenance / Alerts / Audit / Reporting reconciliation — 2026-12-03

The owner-approved TD-23 / TD-32J reconciliation has been incorporated into TD-13, TD-14, TD-23 and TD-32J:

- Expense request identity is unique by Branch/request number and Branch/operation ID per submitted revision; RequestRevisionNumber binds each immutable Central approval to the exact requested revision and ApprovedAmount; each execution references ApprovedExpenseApprovalId, preserves SourceBranchId/OperationId and is unique per request.
- Expense document metadata includes positive SizeBytes, exact-byte SHA-256 and protected object-storage references.
- Maintainable asset codes are unique within Branch. Technician work/cost is Central-originated; operational-ready confirmation is Branch-originated synchronized evidence; Central retains final closure authority.
- Alert source events use a unique EventKey. Each completed delivery attempt is a separate append-only row with final Sent/Failed outcome, terminal-failure marker and recipient/channel/attempt uniqueness; acknowledgements are unique per recipient.
- Report run history includes report version, timestamps, row count, correlation and protected export expiry metadata.

This closes the documentation-level cross-reference/cardinality reconciliation for TD-23 / TD-32J. It does not close SQL Server implementation evidence, shared storage/security policy, per-report formula acceptance, Worker retry configuration, audit retention/legal policy, or final full Central/Branch physical package approval. EF Core, DbContexts, DDL and migrations remain gated by the complete schema reconciliation and explicit final sign-off.




## 17. Inventory / Stocktake / Transfers / Quarantine / Disposal reconciliation — 2026-12-03

The TD-18 logical schema and TD-32E/TD-32L/TD-32M physical supplements have been reconciled against TD-13, TD-14 and TD-34:

- Stock-bearing quantities use the Product inventory base unit; reservation/count/recount evidence retains commercial/entered unit, quantity, decimal(18,6) conversion factor and effective timestamp.
- Stocktake freeze acknowledgements carry exact scope/snapshot hashes; Central batch/location snapshots preserve OnHand and unavailable buckets, cost, status, expiry and source balance version. Variance decisions use append-only sequence and exact batch/location allocations with explicit cost basis and partial-remainder handling.
- Transfer lines no longer carry a single destination batch or authoritative received/difference fields. Each accepted Branch receipt installment creates one immutable receipt-line fact, one destination batch and one movement line; totals/differences derive from receipt installments.
- Batch and movement-line stocktake provenance is keyed by SourceStocktakeVarianceDecisionAllocationId; transfer receipt provenance is keyed separately by SourceStockTransferReceiptLineId.
- Disposal execution is linked to exact request/decision lines and remains capped across partial executions. Partial quarantine is per quantity/location and does not change the whole batch status.
- Reorder/expiry policies use versioned Branch/Product/unit/location/category scopes; ExpiryAlertPolicies includes the shared AlertImportance catalogue. StockIncreaseRequests remain Branch-originated optional inputs, with six registered statuses and append-only Central decision sequences.
- TD-34 already contains the corresponding status/type/reason/allocation/cost-basis values and named CHECK predicates; no new numeric code family or Domain enum was introduced.

This closes documentation-level cross-reference, field ownership and cardinality reconciliation for TD-18/TD-32E/TD-32L/TD-32M. It does not close SQL Server 2025 concurrency/idempotency/snapshot/projection/recovery evidence, full Central/Branch schema sign-off, or authorize EF Core, DbContexts, DDL or migrations.

## 18. Whole-package documentation readiness checkpoint — 2026-12-03

The owner-approved module-level physical design and reconciliation slices are now documented across TD-32A–TD-32M and cross-referenced by TD-13, TD-14, TD-18–TD-23, TD-24, TD-26, TD-31 and TD-34. The latest module closures include Product Catalog, Procurement, Pricing/Promotions, POS/Sales/Returns, Payments/Refunds, Online/CRM/Fulfillment, Operations/Maintenance/Alerts/Audit/Reporting and Inventory/Stocktake/Transfers/Quarantine/Disposal.

- TD-13 currently contains 226 unique table entries: 220 fully specified domain tables, five TD-12 synchronization tables and one intentionally deferred PayrollTrackingRecords placeholder.
- The stable numeric registry covers 19 existing persisted Domain enum declarations and 182 registered physical code families. TD-37/38/39/40 contain 252/212/182/212 data rows respectively; all 182 registry families have at least one physical mapping row with no unmatched family, and TD-40 records 212/212 numeric predicate-set matches. TD-32M distinguishes Branch source `BranchEventType` from Central projection `EventType` for the shared StockTransferBranchEventType catalogue.
- The physical definitions remain design specifications. Static mapping parity does not prove EF mapping, deployed SQL constraints, trusted CHECK constraints, SQL Server behavior or migration correctness.

**Remaining gates before persistence implementation:**
1. Perform the final row-by-row Central/Branch package check: all 226 inventory entries, every TD-14 relationship, same-database FK, cross-database correlation, unique/filtered index, CHECK predicate, precision, rowversion, projection source identity, delete behavior and transaction boundary.
2. Obtain one explicit final owner approval of the complete Central physical package and complete Branch physical package, including the cross-database projection boundary. Individual module approvals do not silently replace this whole-package sign-off.
3. Complete automated registry-to-Domain reflection and registry-to-SQL metadata verification; implement and test the Branch persistence boundary and all required SQL Server 2025 positive/negative, concurrency, idempotency, replay and recovery cases.
4. Close implementation/security evidence: offline credential-verifier cryptography/key custody/threat model; customer token lifetime/revocation/reuse detection; provider-specific callback/settlement compatibility; legally validated retention/privacy/archival controls; object-storage validation/access controls; Worker retry/backoff configuration; and report-specific formulas, source lineage and acceptance examples.

No EF Core entity/configuration, CentralDbContext completion, BranchDbContext creation, DDL or migration is authorized by this checkpoint. Once the whole-package audit and explicit sign-off are complete, implement the two isolated DbContexts and module configurations, then generate separate Central and Branch initial migrations and validate them against SQL Server 2025.

## 19. Register completion and source-line refresh - 2026-12-05

The TD-36/TD-37/TD-38/TD-39/TD-40 register set was re-resolved against the current TD-32A-TD-32M and TD-34 sources and completed for constraints that were present in the sources but absent from the registers. TD-34 Sections 6.1/15 registered four TD-32A code constraints (`CK_Branches_Status_Code`, `CK_Employees_EmploymentStatus_Code`, `CK_BranchAccessSnapshotEmployees_EmploymentStatus_Code`, `CK_EmployeePermissionGrants_Effect_Code`) without matching TD-38/TD-40 rows; those rows now exist, and the corresponding TD-34 Section 2 families `BranchStatus`, `EmployeeStatus` and `EmployeePermissionGrantEffect` now have TD-39 coverage rows. Two stale register predicates were corrected (`InvoiceCancellationRequests.RequestStatus` to `IN (1,2,3,4,5)` and `Orders.SourceType` to `IN (1,2,3)`), and one misfiled TD-36 entry was returned to its real TD-32E source line.

Owner decision 2026-12-05 also fixed the cashier-shift unique-index shape: TD-32G Section 4 now matches TD-20 L61, `(CashierEmployeeId) WHERE ShiftStatus=1` with BranchId implicit in the branch database and POSDeviceId excluded, plus the two supporting indexes.

The current counts are TD-36 = 224 source entries, TD-37 = 252 rows, TD-38 = 212 rows, TD-39 = 182 registry families and TD-40 = 212 predicate comparisons (212/212 match). This supersedes the count statements in Sections 11 and 18 of this register. It does not change any predicate, business rule or approved numeric assignment, and it does not close the row-by-row whole-package audit gate, the owner sign-off gate, the SQL Server evidence gates or the persistence implementation gates. No DbContext, EF mapping, DDL or migration is authorized.


## 19. Central InventoryBatch receipt-provenance uniqueness closure — 2026-12-04

The owner approved the exact Central filtered unique index for the receipt-line-to-batch projection relationship:

- Table: Central inventory.InventoryBatches.
- Name: UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine.
- Key: (SourceBranchId, SourcePurchaseReceiptLineId).
- Filter: SourcePurchaseReceiptLineId IS NOT NULL.
- Effect: at most one projected batch for each source receipt line within a Branch; the same Branch-generated source GUID may occur in another Branch, and rows with NULL receipt provenance remain permitted.

TD-32L §§3.1/10.5, TD-14 §4, TD-17 §6.2 and TD-32C §§13/18.6 are reconciled with TD-24 §14.32. The Central composite FK remains local to Central and targets the synchronized Central PurchaseReceiptLines copy. The index adds no cross-database FK and does not alter Branch authority.

This closes the Central receipt-provenance uniqueness parity item only. It does not close the remaining final 226-table Central/Branch row-by-row audit, explicit whole-package owner sign-off, automated registry-to-Domain/SQL verification, security/legal evidence, or SQL Server 2025 positive/negative/concurrency/idempotency/recovery tests. EF Core, DbContexts, DDL and migrations remain gated.
