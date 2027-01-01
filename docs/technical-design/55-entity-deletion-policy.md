# TD-55 — Entity Deletion Policy

**Status:** Owner-approved decision (2026-12-27)
**Scope:** Every Aggregate Root in Central.Domain and Branch.Domain, and their child entities.

## Decision

No entity uses Soft Delete. Records leave use through deactivation or a business state, and transaction history is not deleted. This decision changes no code, schema or API contract.

Adding Soft Delete to an entity later needs a new owner approval that names the entity, says whether its unique values stay reserved, and covers the schema and migration.

## Policies

| Policy | Meaning |
|---|---|
| Deactivation | The record stays stored and readable but is closed to new use. The Domain operation may be named Deactivate, Suspend, Retire, Revoke, End or Supersede. |
| Restricted Delete | The record is never deleted by the application. Corrections use a cancellation, a reversal or a new record. |
| Hard Delete | The row is removed because it has no historical meaning. |

## Classification

### Central

| Entities | Policy | Reason |
|---|---|---|
| `Product` and its units, barcodes and media | Deactivation | BRS-PRD-005, BRS-PRD-006 and BRS-PRD-012 |
| `Product` unit conversions, components and branch availability | Restricted Delete; the effective period ends | Past quantities and availability depend on the period that applied |
| `Brand`, `ProductCategory`, `Country`, `ProductAttributeDefinition` | Deactivation | Products refer to them |
| `Supplier` and its contacts, terms, prices and identifiers | Deactivation; the supplier itself is suspended | BRS-PUR-001 |
| `ExpenseCategory`, `AlertDefinition`, `DeliveryCity`, `Promotion`, `PaymentProvider`, `MaintainableAsset` | Deactivation | Transactions and history refer to them |
| `OnlineStorePolicy`, `PickupRetentionPolicy`, `RuntimePolicy`, `LoyaltyProgramRules` | Deactivation, or replacement by a new version | The version that applied at a given time must stay known |
| `Branch`, `Employee`, `Role`, `Permission`, `RegisteredDevice`, `Customer`, `LoyaltyAccount` | Restricted Delete; suspended, ended, revoked or deactivated | BRS-ORG-005 and BRS-ORG-010 for branches and employees; the others carry access, customer or points history |
| `BranchConnection` and its keys | Restricted Delete; a key is revoked | They show which key gave access, and when |
| `EmployeeSession` | Restricted Delete | Access history |
| `StockTransfer`, `Stocktake`, `InventoryDisposalReview`, `StockIncreaseRequestReview` | Restricted Delete | NFR-DAT-003 |
| `PurchaseOrder`, `PurchaseRequestReview`, `PurchaseReceiptReview`, `SupplierInvoiceReview`, `SupplierPayment`, `SupplierReturn` | Restricted Delete | NFR-DAT-003 and TD-04 section 6 |
| `PurchaseOrderLine` | Hard Delete when the lines are replaced | A draft line has no history, and every approved line stays in its revision (TD-60) |
| `PriceVersion` | Replacement by a new list | A published price must stay known (TD-64) |
| `ProductPrice` | Hard Delete when the prices of a draft are replaced | A draft has no history, and approved prices never change (TD-64) |
| `PurchaseOrderSequence` | Restricted Delete | Order numbering |
| `BranchPurchaseReceipt` | Restricted Delete | A fact that happened in the branch (TD-63) |
| `BranchSalesInvoice`, `BranchCashierShift` | Restricted Delete | Facts that happened in the branch, and the review of cash differences (TD-66) |
| `OnlineOrder`, `OrderCancellationRequest`, `FulfillmentTask`, `DeliveryDispute`, `PickupNonCollectionCase` | Restricted Delete | Order history |
| `OnlinePaymentTransaction`, `PaymentReconciliation`, `RefundMethodExceptionReview`, `CashDeposit`, `ExpenseRequestReview` | Restricted Delete | TD-30.8 financial evidence |
| `InvoiceCancellationReview`, `SalesReturnExceptionDecision`, `ProductRequest`, `CustomerDuplicateResolution` | Restricted Delete | Approval history, TD-04 section 6 |
| `CustomerComplaint`, `MaintenanceRequest` | Restricted Delete | Case history |
| `Cart` | Restricted Delete until its retention is decided | See open questions |
| `CartLine` | Hard Delete through `Cart.RemoveLine` | A line removed from an active cart is not history |
| Permission link of a `Role` | Hard Delete through `Role.RevokePermission` | It is a link; the audit log records the change |

### Branch

| Entities | Policy | Reason |
|---|---|---|
| `Warehouse` and its locations | Deactivation | Stock movements refer to them |
| `BranchAccessSnapshot` | Deactivation, or replacement by a newer snapshot | It shows which access data applied |
| `InventoryBalance`, `InventoryBatch`, `InventoryMovement`, `InventoryQuarantine`, `InventoryDisposalRequest`, `InventoryDisposal`, `StockReservation`, `StockIncreaseRequest`, `StockTransferBranchEvent`, `StockTransferReceiptLine`, `StocktakeLock` | Restricted Delete | NFR-DAT-003 |
| `SalesInvoice`, `SalesReturn`, `SuspendedSale`, `InvoiceCancellationRequest`, `InvoiceSequence` | Restricted Delete | Invoice history and numbering |
| `PaymentTransaction`, `Refund`, `CashierShift` | Restricted Delete | Financial evidence; cash postings are append-only under TD-31 |
| `PickingSession`, `DeliveryAttempt`, `FailedDeliveryReturn` | Restricted Delete | Order execution history |
| `PurchaseRequest`, `PurchaseReceipt`, `SupplierInvoice`, `ExpenseRequest`, `ExpenseExecution`, `ProductRequest` | Restricted Delete | Financial and approval history |
| `PromotionRedemption`, `CouponRedemption` | Restricted Delete; reversed when needed | Redemption history |
| `BranchEmployeeSession` | Restricted Delete | Access history |
| `OfflineCredential` | Replaced by the next sign-in with internet | It is useful for 24 hours and is not history (TD-65) |
| `BranchClock` | Restricted Delete | One row for each branch, for a changed clock (TD-65) |
| `BranchProduct` and its units, barcodes and conversions | Deactivation, decided in Central | Stock refers to them (TD-61) |
| `BranchPriceVersion` and its prices | Restricted Delete | A copy of a published list, which never changes (TD-64) |
| `BranchPurchaseOrder` | Restricted Delete; cancelled in Central | Receipts refer to it |
| `BranchPurchaseOrderLine` | Hard Delete when a new revision arrives | Central keeps every approved revision (TD-60) |
| `SyncCheckpoint` | Restricted Delete | State of the synchronization (TD-10) |
| `SyncRejection` | Restricted Delete; marked as resolved | It shows what was refused, and why |

A child entity that is not listed follows its Aggregate Root.

## Unique values after deactivation

These rules describe the current EF Core model:

- SKU and the brand, category, country, attribute, supplier, warehouse and location codes stay reserved.
- A supplier's own product code and barcode also stay reserved for that supplier after the identifier is deactivated.
- A product barcode can be used again after it is deactivated, because its unique index covers active barcodes only.

## Implementation rules

- Do not add a delete endpoint, or expose `BaseRepository.Remove` through an aggregate repository, for an entity classified as Deactivation or Restricted Delete.
- Do not add deletion fields to `EntityBase` or a global query filter for deleted rows.
- Relationships use `DeleteBehavior.NoAction` unless a configuration chooses another behavior explicitly. A child whose policy is Hard Delete needs `ClientCascade` on its owner relationship; without it, saving the removal fails. `Role` uses it for permission links, `PurchaseOrder` and `BranchPurchaseOrder` for their lines, `PriceVersion` for its prices, and `Cart` needs the same when it is mapped.

## Open questions

- How long abandoned carts are kept, and whether they are then purged.
- How customer personal data is redacted or anonymized. TD-30.8 requires this before production rollout.
