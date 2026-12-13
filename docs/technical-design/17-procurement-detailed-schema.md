# TD-17 — Detailed Logical Schema: Suppliers and Procurement

**Version:** 0.1  
**Status:** Approved by owner (2026-11-28)  
**Date:** 2026-11-07  
**Scope:** Central supplier master and purchasing governance; branch-originated needs requests and receiving evidence; purchase orders; supplier invoices and three-way matching; supplier returns and compensation.  
**Depends on:** Approved BRS Unit 03, approved PUR-01–PUR-11 decisions, TD-03, TD-04, TD-13 and TD-14.

> This is a logical/physical table specification for review. It is not executable DDL, EF Core source code or a migration. It does not introduce a general ledger, accounts-payable subledger, credit sales, or a new business approval policy.

## 1. Shared conventions

- Every table PK is client-generated UUID v4 `Guid` / SQL Server `uniqueidentifier`; no integer identity PK.
- All local FKs are Guid and remain within one database. Cross-site IDs are GUID correlations only.
- UTC instants use `datetime2(3)`; quantities use `decimal(18,3)`; JOD monetary values use `decimal(18,3)` unless a later currency-specific rule requires a different scale.
- Mutable workflow rows use `rowversion`; immutable events preserve actor and timestamp.
- Financial and receiving snapshots are retained; later supplier/product price edits do not rewrite purchase orders, receipts, invoices, batches or historical returns.
- Status values use stable `tinyint` constants; localized status text is presentation-only.
- Supplier, purchasing and approval decisions are Central-owned. Branches record only their permitted request, receipt, invoice-registration and physical return evidence.

## 2. Database placement

| Table group | Central DB | Each Branch DB |
|---|---|---|
| Suppliers, contacts, terms, supplier return terms, supplier product identifiers/prices | Authoritative | Approved read-only supplier/product reference projection only when required |
| Purchase requests and lines | Central workflow copy | Branch-originating request copy |
| Purchase request decisions and decision lines | Authoritative | No |
| Purchase orders and lines | Authoritative | Read-only approved order/receiving task projection as needed |
| Purchase receipts and lines | Synchronized evidence/projection | Authoritative physical receiving record |
| Purchase receipt decisions and decision lines | Authoritative | No; approved decision is returned by command |
| Supplier invoices and lines | Central approval copy | Branch registration/origin copy |
| Invoice matching, discrepancies, due dates and supplier payments | Authoritative | No |
| Supplier returns and lines | Central approval/workflow copy | Branch request/preparation evidence copy |
| Supplier return events | Synchronized history | Physical branch execution facts |
| Supplier return settlements | Authoritative | No |

For Branch-originated records, the same request/invoice/return GUID is preserved when the record is synchronized to Central. Central decision records do not create cross-database FKs.

## 3. Supplier master and supplier terms

### 3.1 `procurement.Suppliers` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierId | uniqueidentifier | No | PK; UUID v4 |
| SupplierCode | nvarchar(40) | No | Unique stable code |
| LegalName | nvarchar(200) | No | Supplier legal/display name |
| ContactEmail | nvarchar(254) | Yes | Main contact email |
| ContactPhone | nvarchar(32) | Yes | Main contact phone |
| Address | nvarchar(500) | Yes | Address text |
| SupplierStatus | tinyint | No | Pending / Approved / Suspended |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| SuspendedAtUtc | datetime2(3) | Yes | UTC |
| SuspendedByUserId | uniqueidentifier | Yes | Central actor |
| SuspensionReason | nvarchar(500) | Yes | Required when suspended |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |
| UpdatedAtUtc | datetime2(3) | Yes | UTC |
| UpdatedByUserId | uniqueidentifier | Yes | Central actor |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique SupplierCode.
- Check SupplierStatus against stable values.
- New purchase orders are blocked unless SupplierStatus is Approved.
- Suspension prevents new purchase orders; historical orders, receipts, invoices and returns remain accessible.
- No physical deletion after a supplier is referenced by a transaction.

### 3.2 `procurement.SupplierContacts` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierContactId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| ContactName | nvarchar(150) | No | Contact person |
| Position | nvarchar(100) | Yes | Optional position |
| Phone | nvarchar(32) | Yes | Contact phone |
| Email | nvarchar(254) | Yes | Contact email |
| IsPrimary | bit | No | Primary contact marker |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- FK Supplier; restrict delete.
- Index SupplierId + IsActive.
- At most one active primary contact per supplier using a filtered unique index.

### 3.3 `procurement.SupplierProductTerms`, `SupplierProductPrices` and `SupplierProductIdentifiers` — Central

**`SupplierProductTerms`** stores supplier/product-specific supply conditions only where used; it must not duplicate the supplier's return terms.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductTermId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| ProductId | uniqueidentifier | No | Central Product GUID reference |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| TermsPayload | nvarchar(max) | Yes | Optional JSON object with `schemaVersion=1` and `terms` object; strict `supplier-product-terms/v1` schema; max 16 KiB |
| IsActive | bit | No | Current record |
| RowVersion | rowversion | No | Concurrency token |

**`SupplierProductPrices`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductPriceId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| ProductId | uniqueidentifier | No | Central Product GUID reference |
| ProductUnitId | uniqueidentifier | No | Central ProductUnit GUID reference |
| CurrencyCode | char(3) | No | ISO currency code; JOD for current project |
| UnitPurchasePrice | decimal(18,3) | No | Supplier's quoted unit price |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current quote status |
| RowVersion | rowversion | No | Concurrency token |

**`SupplierProductIdentifiers`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductIdentifierId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| ProductId | uniqueidentifier | No | Central Product GUID reference |
| ProductUnitId | uniqueidentifier | Yes | Optional selling/package unit reference |
| SupplierProductCode | nvarchar(80) | Yes | Supplier's own product code |
| SupplierBarcode | nvarchar(64) | Yes | Supplier-provided barcode when available |
| IsActive | bit | No | Deactivation only |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- `SupplierProductTerms`: enforce `CK_SupplierProductTerms_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`), `CK_SupplierProductTerms_TermsPayload_Json` (`TermsPayload IS NULL OR ISJSON(TermsPayload)=1`) and `CK_SupplierProductTerms_TermsPayload_Size` (`TermsPayload IS NULL OR DATALENGTH(TermsPayload) <= 32768`). The JSON envelope uses `schemaVersion=1`; Application validates the strict `supplier-product-terms/v1` schema and rejects unknown versions/properties. Add an index on (SupplierId, ProductId, EffectiveFromUtc).
- `SupplierProductPrices`: enforce `CK_SupplierProductPrices_UnitPurchasePrice_NonNegative` (`UnitPurchasePrice >= 0`) and `CK_SupplierProductPrices_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`). Add a unique index on (SupplierId, ProductId, ProductUnitId, EffectiveFromUtc); overlapping active periods for the same Supplier/Product/Unit are rejected transactionally.
- `SupplierProductIdentifiers`: enforce `CK_SupplierProductIdentifiers_AtLeastOneIdentifier` (`NULLIF(SupplierProductCode, N'') IS NOT NULL OR NULLIF(SupplierBarcode, N'') IS NOT NULL`). Add filtered unique indexes on (SupplierId, SupplierProductCode) and (SupplierId, SupplierBarcode), each where its respective value is NOT NULL. Application validation rejects whitespace-only values without rewriting submitted text.
- A product may have multiple suppliers; each supplier may provide multiple products.
- Supplier price is a supplier quote, not actual inventory cost. Actual received batch cost is captured in Branch InventoryBatches and never averaged.

### 3.4 `procurement.SupplierReturnTerms` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnTermId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| Version | int | No | Positive version per supplier |
| AcceptedReasons | nvarchar(max) | Yes | Optional JSON object with `schemaVersion=1` and unique `acceptedReasonCodes` values from SupplierReturnReason (1–7); max 8 KiB |
| ReturnWindowDays | int | Yes | Supplier-agreed time window, when specified |
| GoodsConditionRequirements | nvarchar(1000) | Yes | Condition requirements |
| PackagingRequirements | nvarchar(1000) | Yes | Packaging requirements |
| ExpiryRequirements | nvarchar(1000) | Yes | Expiry-related conditions |
| TransportCostResponsibility | tinyint | Yes | Supplier / Supermarket / AgreedPerCase |
| CompensationMethod | tinyint | Yes | Refund / Replacement / CreditNote / AgreedPerCase |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| RecordedAtUtc | datetime2(3) | No | UTC |
| RecordedByUserId | uniqueidentifier | No | Central actor |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Unique SupplierId + Version.
- Check Version > 0 and ReturnWindowDays is null or non-negative.
- Validate AcceptedReasons using named `CK_SupplierReturnTerms_AcceptedReasons_Json` (`AcceptedReasons IS NULL OR ISJSON(AcceptedReasons)=1`) and `CK_SupplierReturnTerms_AcceptedReasons_Size` (`AcceptedReasons IS NULL OR DATALENGTH(AcceptedReasons) <= 16384`). When present, require the version-1 JSON envelope and unique known SupplierReturnReason codes only. Missing terms do not block a return request. Central must verify terms and decide before approval.
- Preserve prior term versions so a later supplier agreement does not rewrite an existing return.

## 4. Branch purchase needs and Central decisions

### 4.1 `procurement.PurchaseRequests` and `PurchaseRequestLines`

The Branch creates the request-origin copy; Central receives the same GUID and owns the workflow decision.

**`PurchaseRequests`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| SourceBranchId | uniqueidentifier | No | Branch identity; FK only in Central copy |
| RequestedByEmployeeId | uniqueidentifier | No | Employee GUID; FK only where employee projection exists locally, otherwise Central FK |
| SubmittedAtUtc | datetime2(3) | No | UTC |
| RequestReason | nvarchar(500) | Yes | Optional reason |
| RequestStatus | tinyint | No | Submitted / UnderReview / Approved / Rejected / ReturnedForCorrection |
| ReceivedAtCentralUtc | datetime2(3) | Yes | Central receipt time |
| RowVersion | rowversion | No | Concurrency token |

**`PurchaseRequestLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestLineId | uniqueidentifier | No | PK; stable across Branch/Central copy |
| PurchaseRequestId | uniqueidentifier | No | FK to local request copy |
| ProductId | uniqueidentifier | No | Product GUID reference |
| ProductUnitId | uniqueidentifier | No | Selling/purchase unit GUID reference |
| RequestedQuantity | decimal(18,3) | No | Positive quantity |
| LineReason | nvarchar(500) | Yes | Optional reason |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_PurchaseRequestLines_RequestedQuantity_Positive` (`RequestedQuantity > 0`).
- Each line's (ProductId, ProductUnitId) uses a composite local FK to `catalog.ProductUnits(ProductId, ProductUnitId)` in both Branch origin and Central workflow copy; separate single-column FKs do not prove that the unit belongs to the same product.

### 4.2 `procurement.PurchaseRequestDecisions` and `PurchaseRequestDecisionLines` — Central

**`PurchaseRequestDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestDecisionId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseRequestId | uniqueidentifier | No | FK → Central PurchaseRequests |
| Decision | tinyint | No | Approve / Reject / ReturnForCorrection |
| Reason | nvarchar(1000) | No | Required decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`PurchaseRequestDecisionLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseRequestDecisionId | uniqueidentifier | No | FK → PurchaseRequestDecisions |
| PurchaseRequestId | uniqueidentifier | No | Integrity helper; same request as decision and referenced request line |
| PurchaseRequestLineId | uniqueidentifier | No | Logical reference to request line; same Central copy |
| ApprovedQuantity | decimal(18,3) | Yes | Required for approved/adjusted line; may be null for rejected line |
| LineDecision | tinyint | No | Approve / Reject / Adjust |
| Reason | nvarchar(500) | Yes | Optional line reason |

**Constraints and indexes**
- Request → Lines is 1:N; request must contain at least one line before submission.
- Request → Decisions is 1:N append-only history.
- Decision → DecisionLines is 1:N.
- Approved quantities cannot exceed business-approved limits; values must be non-negative and unit-compatible. The physical mapping carries PurchaseRequestId on each decision line so composite FKs can prove that the decision and request line belong to the same request.
- A PurchaseOrder may reference the approved request, but Central may create a purchase order without a request when the approved workflow permits it.

## 5. Central purchase orders

### 5.1 `procurement.PurchaseOrders` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseOrderId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseOrderNumber | nvarchar(40) | No | Unique human-readable identifier |
| SupplierId | uniqueidentifier | No | FK → Suppliers |
| PurchaseRequestId | uniqueidentifier | Yes | Optional FK → PurchaseRequests |
| OrderDate | date | No | Business date |
| ExpectedDeliveryDate | date | Yes | Expected date if known |
| PurchaseOrderStatus | tinyint | No | Draft / Approved / PartiallyReceived / FullyReceived / Cancelled |
| CurrentRevisionNumber | int | Yes | NULL while Draft; points to current approved PurchaseOrderRevisions.RevisionNumber |
| CurrencyCode | char(3) | No | Currency |
| Subtotal | decimal(18,3) | No | Snapshot total |
| CreatedByUserId | uniqueidentifier | No | Central creator |
| CreatedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 5.2 `procurement.PurchaseOrderLines` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseOrderLineId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseOrderId | uniqueidentifier | No | FK → PurchaseOrders |
| ProductId | uniqueidentifier | No | Central product reference |
| ProductUnitId | uniqueidentifier | No | Central product unit reference |
| SupplierProductCodeSnapshot | nvarchar(80) | Yes | Supplier's code at order time |
| OrderedQuantity | decimal(18,3) | No | Positive quantity |
| UnitPurchasePrice | decimal(18,3) | No | Price snapshot |
| LineTotal | decimal(18,3) | No | Snapshot total |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_PurchaseOrderLines_OrderedQuantity_Positive` (`OrderedQuantity > 0`), `CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative` (`UnitPurchasePrice >= 0`) and `CK_PurchaseOrderLines_LineTotal_NonNegative` (`LineTotal >= 0`).
- Product/unit uses a composite FK (ProductId, ProductUnitId) to `catalog.ProductUnits(ProductId, ProductUnitId)`.
- Unique PurchaseOrderNumber.
- PurchaseOrder → PurchaseOrderLines is 1:N.
- FKs to Supplier and PurchaseRequest (optional); product/unit GUIDs reference Central catalogue.
- Order cannot be approved for an unapproved/suspended supplier.
- Purchase order and line snapshots are immutable after approval except through a controlled Central amendment workflow with audit.
- Receipt status is derived from cumulative approved/received quantities; do not infer full receipt from a single branch event.

## 6. Branch purchase receiving and Central excess approval

### 6.1 `procurement.PurchaseReceipts` — Branch execution; Central projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| PurchaseOrderId | uniqueidentifier | Yes | Central PO GUID; no Branch FK |
| SupplierId | uniqueidentifier | No | Central supplier GUID; local reference only |
| SourceBranchId | uniqueidentifier | No | Branch identity |
| IsExceptionalReceipt | bit | No | Exceptional intent flag; a Draft intent may precede approval, but submission/physical acceptance requires prior Central approval |
| ExceptionalApprovalId | uniqueidentifier | Yes | Central decision reference; no cross-db FK |
| ExceptionalReason | nvarchar(500) | Yes | Required for exceptional receipt intent |
| CreatedAtUtc | datetime2(3) | No | UTC durable intent creation time |
| CreatedByEmployeeId | uniqueidentifier | No | Branch employee GUID who created the intent |
| ReceivedAtUtc | datetime2(3) | Yes | UTC physical receipt time; NULL while the intent is still Draft |
| ReceivedByEmployeeId | uniqueidentifier | Yes | Branch employee GUID who records physical receipt; NULL while Draft |
| ReceiptStatus | tinyint | No | Draft / Submitted / PartiallyApproved / Approved / Rejected |
| SubmittedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

### 6.2 `procurement.PurchaseReceiptLines` — Branch execution; Central projection

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptLineId | uniqueidentifier | No | PK; stable across Branch/Central copy |
| PurchaseReceiptId | uniqueidentifier | No | FK to local receipt |
| PurchaseOrderLineId | uniqueidentifier | Yes | Central PO line GUID; no Branch FK |
| ProductId | uniqueidentifier | No | Product GUID reference |
| ProductUnitId | uniqueidentifier | No | Unit GUID reference |
| OrderedQuantitySnapshot | decimal(18,3) | Yes | PO quantity where linked |
| ReceivedQuantity | decimal(18,3) | No | Actual physical received quantity |
| AcceptedQuantity | decimal(18,3) | No | Quantity currently approved for inventory |
| ExcessQuantity | decimal(18,3) | No | Quantity above order quantity, pending or decided separately |
| UnitCost | decimal(18,3) | No | Actual cost for this received batch |
| ExpiryDate | date | Yes | Required only when Product.RequiresExpiryTracking |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Receipt → ReceiptLines is 1:N.
- Expose alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)` on the Branch-authoritative receipt line. The Branch `InventoryBatches` row references this key through `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`; this enforces that the batch belongs to the same received product and unit. The Central synchronized receipt copy preserves the same `PurchaseReceiptLineId` as its source identity and exposes the matching alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)` under TD-32C §18.6. TD-32L §§3.1/10.5 specify a separate Central-local composite FK from the Central `InventoryBatches` projection to that Central receipt-line copy; this is not a cross-database FK. The dependent Central InventoryBatches filtered-unique index `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL` is approved and specified in TD-32L §3.1/§10.5; TD-24 §14.32 records its closure.
- One `PurchaseReceiptLine` represents exactly one physical supplier batch and can create at most one `InventoryBatch`. If the same PO line/product is physically received from distinct supplier batches, record separate `PurchaseReceiptLines` with their own quantity, cost and expiry snapshots. Each such line may reference the same `PurchaseOrderLineId`.
- PurchaseOrderLineId is optional only for centrally approved exceptional receiving.
- ReceivedQuantity > 0; AcceptedQuantity >= 0; ExcessQuantity >= 0; AcceptedQuantity + pending/unaccepted amount must not exceed ReceivedQuantity.
- AcceptedQuantity cannot exceed ReceivedQuantity. Excess is not sellable until Central approves it.
- ExpiryDate is required for expiry-tracked products and must be valid; it is not required for other products.
- Each distinct supplier batch has its own receipt line, cost and expiry snapshot; no weighted-average costing.
- A receipt line has zero or one corresponding Branch `InventoryBatch`. The batch is created only when inventory acceptance is posted; the Branch relationship is enforced by the local composite FK and a filtered unique index on `InventoryBatches.SourcePurchaseReceiptLineId`. The Central projection preserves the same source identity and has the separate Central-local FK specified in TD-32L; while the Central projection enforces the same one-to-zero-or-one cardinality with filtered unique `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL`, scoped by source Branch to avoid collisions between Branch databases.
- Accepted/excess quantity approval and posting remain governed by the existing receipt decision and inventory transaction rules; this cardinality decision does not authorize Central to update Branch stock or alter those approval boundaries. Module boundaries are coordinated through application contracts, not direct module table access.

### 6.3 `procurement.PurchaseReceiptDecisions` and `PurchaseReceiptDecisionLines` — Central

**`PurchaseReceiptDecisions`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptDecisionId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseReceiptId | uniqueidentifier | No | Central receipt copy GUID |
| Decision | tinyint | No | Approve / Reject / ReturnForCorrection |
| DecisionType | tinyint | No | ExceptionalReceipt / ExcessQuantity / ReceivingDifference |
| Reason | nvarchar(1000) | No | Required Central reason |
| DecidedByUserId | uniqueidentifier | No | Central actor |
| DecidedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`PurchaseReceiptDecisionLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseReceiptDecisionId | uniqueidentifier | No | FK → PurchaseReceiptDecisions |
| PurchaseReceiptId | uniqueidentifier | No | Integrity helper; same receipt as decision and referenced receipt line |
| PurchaseReceiptLineId | uniqueidentifier | No | Central receipt-line GUID |
| ApprovedExcessQuantity | decimal(18,3) | No | Approved excess quantity; zero if rejected |
| Decision | tinyint | No | Approve / Reject |
| Reason | nvarchar(500) | Yes | Optional line-level reason |

**Constraints and indexes**
- Receipt decision → decision lines is 1:N.
- Central approval is required before excess quantity is added to sellable stock. The exact approved excess is applied in Branch with the InventoryBatch/InventoryMovement effect and ProcessedOperations idempotency in one local transaction.
- A branch applies an authenticated approval command and records the resulting stock movement locally. Central does not directly update the Branch database.

## 7. Supplier invoices, three-way match and payments

### 7.1 `procurement.SupplierInvoices` and `SupplierInvoiceLines`

Branch registers the invoice; Central owns the match review and approval.

**`SupplierInvoices`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceId | uniqueidentifier | No | PK; generated at Branch and preserved centrally |
| SupplierId | uniqueidentifier | No | Supplier GUID |
| SourceBranchId | uniqueidentifier | No | Branch identity |
| SupplierInvoiceNumber | nvarchar(80) | No | Supplier's invoice reference, preserved exactly as submitted |
| NormalizedSupplierInvoiceNumber | nvarchar(80) | No | Required duplicate key; normalization contract in TD-32C |
| InvoiceDate | date | No | Supplier invoice date |
| CurrencyCode | char(3) | No | Currency |
| Subtotal | decimal(18,3) | No | Snapshot amount |
| TotalAmount | decimal(18,3) | No | Snapshot total |
| InvoiceStatus | tinyint | No | Registered / Matching / Discrepancy / Approved / Rejected |
| RegisteredByEmployeeId | uniqueidentifier | No | Branch employee |
| RegisteredAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**`SupplierInvoiceLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceLineId | uniqueidentifier | No | PK; stable across Branch/Central copy |
| SupplierInvoiceId | uniqueidentifier | No | FK to local invoice |
| ProductId | uniqueidentifier | No | Product GUID reference |
| ProductUnitId | uniqueidentifier | No | Unit GUID reference |
| InvoicedQuantity | decimal(18,3) | No | Quantity on supplier invoice |
| UnitPrice | decimal(18,3) | No | Invoiced unit price |
| LineAmount | decimal(18,3) | No | Invoice line amount |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_SupplierInvoiceLines_InvoicedQuantity_Positive` (`InvoicedQuantity > 0`), `CK_SupplierInvoiceLines_UnitPrice_NonNegative` (`UnitPrice >= 0`) and `CK_SupplierInvoiceLines_LineAmount_NonNegative` (`LineAmount >= 0`).
- Product/unit uses a composite local FK (ProductId, ProductUnitId) to `catalog.ProductUnits(ProductId, ProductUnitId)` in both Branch origin and Central approval copy.

### 7.2 `procurement.SupplierInvoiceMatchLines` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceMatchLineId | uniqueidentifier | No | PK; UUID v4 |
| SupplierInvoiceLineId | uniqueidentifier | No | FK → Central SupplierInvoiceLines |
| PurchaseOrderLineId | uniqueidentifier | No | FK → PurchaseOrderLines |
| PurchaseReceiptLineId | uniqueidentifier | No | FK to the Central synchronized PurchaseReceiptLines projection; the original Branch row is correlated by the same GUID |
| MatchedQuantity | decimal(18,3) | No | Portion matched to this receipt/PO line |
| MatchedUnitPrice | decimal(18,3) | No | Matched price basis |
| MatchStatus | tinyint | No | Matched / QuantityMismatch / PriceMismatch / OtherMismatch |
| RowVersion | rowversion | No | Concurrency token |

### 7.3 `procurement.SupplierInvoiceDiscrepancies` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceDiscrepancyId | uniqueidentifier | No | PK; UUID v4 |
| SupplierInvoiceId | uniqueidentifier | No | FK → SupplierInvoices |
| SupplierInvoiceLineId | uniqueidentifier | Yes | Optional FK → SupplierInvoiceLines |
| DiscrepancyType | tinyint | No | Quantity / Price / MissingReceipt / Other |
| ExpectedValue | nvarchar(300) | Yes | Safe expected-value snapshot |
| ActualValue | nvarchar(300) | Yes | Safe actual-value snapshot |
| Description | nvarchar(1000) | No | Discrepancy details |
| ResolutionStatus | tinyint | No | Open / AcceptedByCentral / Rejected / Resolved |
| ResolvedByUserId | uniqueidentifier | Yes | Central reviewer |
| ResolvedAtUtc | datetime2(3) | Yes | UTC |
| ResolutionReason | nvarchar(1000) | Yes | Central decision reason |

### 7.4 `procurement.SupplierInvoiceDueDates` and `SupplierPayments` — Central

**`SupplierInvoiceDueDates`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceDueDateId | uniqueidentifier | No | PK; UUID v4 |
| SupplierInvoiceId | uniqueidentifier | No | FK → SupplierInvoices |
| DueDate | date | No | Contractual due date |
| DueAmount | decimal(18,3) | No | Amount due at this date |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- Enforce `CK_SupplierInvoiceDueDates_DueAmount_Positive` (`DueAmount > 0`).
- Index (SupplierInvoiceId, DueDate).

**`SupplierPayments`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierPaymentId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | One payment header belongs to exactly one supplier |
| CreatedByUserId | uniqueidentifier | No | Central actor who created the payment |
| PaymentReference | nvarchar(100) | No | Unique Central payment reference |
| PaymentAmount | decimal(18,3) | No | Positive payment amount; named Central CHECK `CK_SupplierPayments_PaymentAmount_Positive` (`PaymentAmount > 0`) |
| CurrencyCode | char(3) | No | Currency |
| PaymentMethod | tinyint | No | Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5 |
| PaymentStatus | tinyint | No | Draft / Approved / Executed / Failed / Reversed |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver, required on approval |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ExecutedByUserId | uniqueidentifier | Yes | Central executor, required on execution |
| ExecutedAtUtc | datetime2(3) | Yes | UTC when executed |
| CreatedAtUtc | datetime2(3) | No | UTC |
| ExternalReference | nvarchar(150) | Yes | Bank/provider reference |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- SupplierInvoice → InvoiceLines is 1:N.
- Invoice line → match lines is 1:N; one invoice line may be reconciled against multiple partial receipts.
- Each match line references one approved PO line and one actual receipt line. Three-way match is Invoice ↔ PO ↔ Receipt.
- Any mismatch blocks invoice approval until Central records a decision.
- Due-date rows drive central reminders before due date, at due date and after overdue. The approved due schedule must be reconciled to the approved invoice total before finalizing the invoice.
- SupplierPayments are created, approved and executed by Central only. No Branch payment authority.
- PaymentReference is compared exactly using an explicit column-level Latin1_General_100_BIN2 collation; preserve the supplied reference without case folding, trimming or silent normalization. Validate prohibited/leading/trailing whitespace explicitly at the Application boundary and retain the original accepted value. The unique constraint uses this exact comparison policy.
- `PaymentMethod` uses the owner-approved TD-34 values Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5. A named CHECK constraint must enforce the exact set; `OtherApproved` requires a non-empty ExternalReference.
- Cumulative successful supplier payments must not exceed the approved invoice amount; partial payments are supported and enforced transactionally.
- These records track supplier obligations and settlement only; they do not create a general ledger or accounts-payable subledger.

## 8. Supplier returns and compensation

### 8.1 `procurement.SupplierReturns` and `SupplierReturnLines`

Central owns approval and supplier communication; Branch prepares and physically hands over the approved goods. `SupplierReturns.PurchaseReceiptId` is the original Branch-generated `PurchaseReceipts.PurchaseReceiptId`, preserved unchanged in Central. It has a Branch-local NO ACTION FK to the Branch receipt header and a separate Central-local NO ACTION FK to the synchronized Central receipt copy; neither database references the other.

**`SupplierReturns`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnId | uniqueidentifier | No | PK; generated at origin and preserved centrally |
| SupplierId | uniqueidentifier | No | Supplier GUID |
| SourceBranchId | uniqueidentifier | No | Branch identity |
| PurchaseReceiptId | uniqueidentifier | No | Original receiving GUID |
| ReturnStatus | tinyint | No | Requested / UnderReview / Approved / Rejected / Prepared / HandedOver / Settled / Closed |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee |
| RequestedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central approver |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| CentralSupplierAgreementReference | nvarchar(200) | Yes | Supplier approval/communication reference |
| RowVersion | rowversion | No | Concurrency token |

**`SupplierReturnLines`**

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnLineId | uniqueidentifier | No | PK; stable across Branch/Central copy |
| SupplierReturnId | uniqueidentifier | No | FK to local return |
| PurchaseReceiptLineId | uniqueidentifier | No | Original receipt line GUID |
| InventoryBatchId | uniqueidentifier | No | Branch batch GUID; validated with PurchaseReceiptLineId, ProductId and ProductUnitId through the database-local composite FK to InventoryBatches in Branch and Central; Central also includes SourceBranchId |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Unit GUID |
| ReturnQuantity | decimal(18,3) | No | Positive quantity |
| UnitCostSnapshot | decimal(18,3) | No | Original batch cost |
| ReturnReason | tinyint | No | Damaged=1, Expired=2, IncorrectItem=3, ExcessQuantity=4, QualityIssue=5, Recall=6, Other=7 |
| ReturnReasonDetails | nvarchar(500) | Yes | Required only when ReturnReason=7 (Other); explanatory context for the specific line |
| RowVersion | rowversion | No | Concurrency token |

**Batch provenance:** SupplierReturnLines does not have a direct FK from PurchaseReceiptLineId to PurchaseReceiptLines. The Branch line's composite FK targets the exact Branch InventoryBatches tuple `(InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`; the Central synchronized copy uses `(SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` against the Central InventoryBatches source-identity alternate key. The batch itself independently references its local PurchaseReceiptLines copy. See TD-32C §20.2, TD-32E and TD-32L §§3.1/20. No cross-database FK is introduced.

### 8.2 `procurement.SupplierReturnEvents` — Branch facts; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnEventId | uniqueidentifier | No | PK; UUID v4 |
| SupplierReturnId | uniqueidentifier | No | Logical GUID correlation; local FK only within same copy |
| EventType | tinyint | No | Prepared / HandedOver / SupplierResponse / Completed |
| ActorEmployeeId | uniqueidentifier | No | Employee GUID |
| OccurredAtUtc | datetime2(3) | No | UTC |
| Notes | nvarchar(1000) | Yes | Event notes |
| DocumentReference | nvarchar(500) | Yes | Protected file reference |
| RowVersion | rowversion | No | Concurrency token |

### 8.3 `procurement.SupplierReturnSettlements` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnSettlementId | uniqueidentifier | No | PK; UUID v4 |
| SupplierReturnId | uniqueidentifier | No | FK → SupplierReturns |
| CompensationMethod | tinyint | No | Refund / Replacement / CreditNote / AgreedPerCase |
| SettlementAmount | decimal(18,3) | Yes | Required when method has monetary amount |
| SupplierReference | nvarchar(150) | Yes | Supplier refund/credit/replacement reference |
| SettledAtUtc | datetime2(3) | Yes | UTC |
| ConfirmedByUserId | uniqueidentifier | Yes | Central actor |
| SettlementStatus | tinyint | No | Pending / Confirmed / Failed |
| RowVersion | rowversion | No | Concurrency token |

**Constraints and indexes**
- SupplierReturn → Lines is 1:N.
- Every return line traces to its original receiving/batch and cannot exceed quantity available for return.
- No return execution begins before Central approval and confirmation of applicable supplier terms.
- Branch records preparation and physical handover; Central records supplier communication, final review and compensation settlement.
- Inventory effect is applied to the Branch stock ledger only when the physical handover is recorded and the approved process authorizes the stock issue.
- Compensation is recorded as a supplier return settlement, not as an accounts-payable ledger entry.

## 9. Requirement traceability

| Approved requirement/decision | Schema support |
|---|---|
| BRS-PUR-001–005 / PUR-01 | Suppliers, SupplierContacts, SupplierReturnTerms and central approval/status |
| BRS-PUR-006–010 | PurchaseRequests, lines, decisions, PurchaseOrders and lines |
| BRS-PUR-011 | Exceptional receipt flag/reason and Central PurchaseReceiptDecisions |
| BRS-PUR-012–019 | PurchaseReceipts, receipt lines, per-line excess decisions and batch links |
| BRS-PUR-020–025 / RET-01 | SupplierReturns, lines, events, settlements and original receipt/batch links |
| PUR-06–PUR-08 | SupplierInvoices, three-way match, Central approval and SupplierPayments |
| PUR-09–PUR-11 | Discrepancy, invoice registration and due-date data used by centralized alerts |
| PUR-02–PUR-03 / SUPP-01–SUPP-03 | SupplierProductPrices, SupplierProductIdentifiers and supplier relationships |

## 10. Procurement design-risk reconciliation — 2026-12-02

The following items are reconciled against the owner-approved physical decisions. Historical review questions are retained here as closed/reconciled status rather than open design choices:

1. **Supplier identity — CLOSED.** `SupplierCode` is centrally assigned, globally unique and immutable after operational use (TD-32C §2). Supplier invoice numbers are separately normalized and unique per supplier across Branches (TD-32C §5 and §10.2).
2. **Invoice matching — CLOSED.** One invoice line may be split across multiple receipt lines; each match row identifies one invoice line, PO line and receipt line. Cumulative quantity caps are transactionally enforced (TD-32C §5).
3. **Currency — CLOSED FOR RELEASE 1.** JOD is the only enabled settlement currency and uses three decimal places. Non-JOD invoice/payment settlement is blocked until a separately approved exchange-rate and rounding contract exists; no implicit conversion is allowed (TD-32C §5).
4. **Supplier payment allocation — CLOSED.** One Central SupplierPayments header may settle multiple invoices of the same supplier through SupplierPaymentAllocations; the prior one-payment-to-one-invoice model is superseded by TD-31 and TD-32C.
5. **Supplier terms — CLOSED.** SupplierReturnTerms are supplier-level, versioned and effective-dated. Product-specific supply conditions belong to SupplierProductTerms and do not duplicate general return terms (TD-17 §3.3–3.4 and TD-32C §2).
6. **Exceptional receiving — CLOSED.** A durable Branch receipt-intent ID is approved by Central before physical acceptance is posted; the authenticated command is Branch-applied and idempotent (TD-32C §4).
7. **Batch creation and quantity approval — RELATIONSHIP CLOSED; EXECUTION EVIDENCE OPEN.** Each receipt line represents one physical supplier batch and maps to at most one Branch InventoryBatch through the local composite FK/unique contract in TD-32E §7. Distinct physical supplier batches require distinct receipt lines, even when they share a PO line. Accepted/excess approval and posting remain within the existing Central decision and Branch transaction boundaries. SQL Server concurrency and transaction tests remain implementation evidence gates.
8. **Supporting-document retention — POLICY EVIDENCE OPEN.** Supplier invoice files use protected object-storage references and hashes (TD-32C §5). Retention duration, archival and deletion rules remain subject to the legally validated retention/privacy matrix; this is not closed by the storage design.

## 11. Approval boundary and next step

TD-17 specifies Supplier & Procurement only. It does not create SQL tables, EF Core entities, DDL or migrations. The next detailed group is Inventory & Stock, including balances, movements, batch issue, reservations, stocktake freeze/close, transfers, quarantine, disposal and inventory reconciliation.

**No SQL table, EF Core entity, DDL or migration is created by this document.**


## Owner-approved allocation amendment (TD-31, 2026-11-28)

The supplier payment model must support one Central-owned payment settling multiple supplier invoices. The logical schema is amended to use a payment header (SupplierPayments) and child allocation rows (SupplierPaymentAllocations), or equivalent names consistent with the final naming review. Each allocation references one supplier invoice. The sum of allocations cannot exceed the payment amount, and allocations cannot exceed each invoice's outstanding payable amount. Posting allocations and updating payment settlement state occur in one Central transaction.

This amendment supersedes any earlier one-payment-to-one-invoice assumption in this document. Central remains the only authority for supplier payment recording and settlement. Branches may submit receiving facts and invoice evidence but cannot confirm supplier payment. The physical columns, constraints and indexes are part of the separate Central schema design; no DDL or migration is authorized here.


## 12. Approved supplier invoice and supplier payment physical reconciliation (2026-11-29)

The physical contract in TD-32C supersedes the earlier single-invoice SupplierPayments shape in section 7.4. The SupplierPayments header has no SupplierInvoiceId. One header belongs to one Supplier and has one or more SupplierPaymentAllocations; each allocation references exactly one SupplierInvoice belonging to that same supplier. Allocation totals equal the payment amount before execution, and cumulative invoice allocations cannot exceed the approved outstanding payable amount.

SupplierPayments includes CreatedByUserId (required Central actor) and a unique PaymentReference. SupplierInvoices includes SupplierInvoiceNumber (preserved exactly as submitted) and NormalizedSupplierInvoiceNumber (required duplicate key). The normalization and collation policy is specified in TD-32C: trim surrounding whitespace only; compare case-insensitively/accent-sensitively; preserve leading zeros, internal whitespace and punctuation. Unique (SupplierId, NormalizedSupplierInvoiceNumber) is enforced in Central across Branch-originated copies.

PurchaseOrders has nullable CurrentRevisionNumber (NULL while Draft; >=1 after initial approval) and a composite FK (PurchaseOrderId, CurrentRevisionNumber) to PurchaseOrderRevisions (PurchaseOrderId, RevisionNumber). PurchaseOrderRevisions stores only immutable approved revisions with a unique (PurchaseOrderId, RevisionNumber); the initial approval inserts revision 1 and sets CurrentRevisionNumber=1 atomically. An approved amendment inserts the next revision and updates the pointer under PurchaseOrders.RowVersion; it never overwrites a prior approved snapshot. See TD-32C for exact physical fields, indexes and concurrency rules.


## 13. Closed code catalogues (owner-approved 2026-12-01)

`SupplierPaymentMethod` is Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5. `SupplierReturnLines.ReturnReason` is Damaged=1, Expired=2, IncorrectItem=3, ExcessQuantity=4, QualityIssue=5, Recall=6, Other=7. `OtherApproved` / `Other` requires a recorded explanatory reference or reason in the owning workflow; it is not permission to bypass approval. These values are stable, local to their respective code families and must be enforced in Central/Branch physical copies as applicable.


## 14. Supplier return reason detail and code enforcement (physical parity addendum)

`SupplierReturnLines.ReturnReason` uses the TD-34 values 1 through 7. Add `ReturnReasonDetails nvarchar(500) NULL` to the line in both Branch-authoritative and Central synchronized copies. The named constraints are `CK_SupplierReturnLines_ReturnReason_Code` (`ReturnReason IN (1,2,3,4,5,6,7)`) and `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther` (`(ReturnReason = 7 AND NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ReturnReasonDetails, N' ', N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), NCHAR(160), N''), N'') IS NOT NULL) OR (ReturnReason <> 7 AND ReturnReasonDetails IS NULL)`). The Application Layer also rejects other Unicode whitespace-only values. The Central projection preserves the source value and details exactly. This does not change return approval, physical handover or stock-ledger authority.


## 15. Owner-approved strict supplier invoice matching rule — 2026-12-04

Supplier invoice approval uses strict three-way matching: each invoice line must be covered by an approved PurchaseOrderLine and an actual PurchaseReceiptLine. A receipt line created through exceptional receiving with no PurchaseOrderLineId is excluded from matching even when Central authorized that exceptional receipt. Invoice content related to such goods is recorded as a Central discrepancy; it cannot be treated as PO-backed receipt evidence or authorize supplier payment. No implicit quantity, price, tax or rounding tolerance is allowed. One invoice line may match multiple receipt lines, provided aggregate quantities do not exceed invoice quantity, received quantity or remaining approved PO quantity. All discrepancies must reach a terminal Central resolution and every invoice line must have valid three-way coverage before invoice approval. See TD-32C §19 for physical keys, constraints and transaction boundaries.


## 16. Owner-approved supplier return quantity, provenance and settlement contract — 2026-12-04

The owner approved the four Batch 4 rules. They refine the existing Supplier Return model without adding a new business table:

1. Every return line identifies the exact original Branch inventory batch and its original purchase-receipt line. ProductId and ProductUnitId must agree across the return line, batch and receipt line.
2. Returnable quantity is computed from current inventory ledger/balance state, excluding reserved, quarantined and otherwise unavailable stock, and subtracting quantities reserved by active supplier-return requests. Sales, transfers, disposal and already handed-over supplier returns are already reflected in ledger-backed OnHandQuantity and must not be subtracted a second time.
3. Compensation amount rules are method-specific: Refund and CreditNote require a positive amount; Replacement requires NULL; AgreedPerCase permits NULL or a positive amount.
4. A settlement cannot become Confirmed without a non-empty SupplierReference, SettledAtUtc and ConfirmedByUserId.

Active return reservations are the sum of SupplierReturnLines whose parent SupplierReturns status is Requested=1, UnderReview=2, Approved=3 or Prepared=5. Rejected=4, HandedOver=6, Settled=7 and Closed=8 do not reserve quantity. The Branch computes:

ReturnableQuantity = SUM(OnHandQuantity - ReservedQuantity - QuarantinedQuantity - OtherUnavailableQuantity) - ActiveSupplierReturnReservedQuantity

The sum is across all locations for the exact InventoryBatch, in its inventory base unit. A negative result is treated as zero and is an integrity/reconciliation alert, not permission to create a return. Ledger-backed OnHandQuantity already reflects prior sales, transfers, disposal and completed supplier-return handovers; movement rows must not be subtracted again. Expiry/quarantine policy remains governed by TD-18/TD-32E.

A Branch transaction must serialize return request creation/quantity reservation and physical handover against every competing stock mutation for the same batch. Acquire the InventoryBatches row and its InventoryBalances rows in deterministic key order using the approved SQL Server locking/serializable strategy; re-read active return lines and stock buckets inside that transaction. POS issue, online reservation, transfer, disposal, quarantine and supplier-return paths must use the same batch-level serialization boundary and include active supplier-return reservations in availability checks. A return request and its reserved quantity become visible atomically. On rejection, its reservation ceases in the same transaction as the status transition. On handover, post the supplier-return stock issue movement and transition the return to HandedOver atomically.

All quantities are decimal(18,3) in Product inventory base unit. Branch remains the only authority that reserves/issues physical stock. Central validates synchronized evidence and controls supplier approval/settlement; it never writes Branch stock. Commands use the existing TD-12 ProcessedOperations/Inbox idempotency contract.
