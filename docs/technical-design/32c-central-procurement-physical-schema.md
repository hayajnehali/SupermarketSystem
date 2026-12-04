# TD-32C — Central Suppliers, Purchasing and Receiving Physical Schema Decisions

**Version:** 0.1  
**Status:** Delegated design approval — approved for physical mapping.  
**Date:** 2026-11-28  
**Depends on:** TD-17, TD-18, TD-26, TD-30, TD-31 and TD-32.

## 1. Scope

This supplement finalizes supplier master, purchase requests, purchase orders, receiving evidence, supplier invoice matching, supplier returns and supplier payment allocation contracts. It applies the owner-approved supplier decisions and resolves the procurement risks in TD-17. It does not create a general ledger or accounts-payable subledger.

## 2. Supplier master — approved decisions

1. `SupplierCode` is centrally assigned, globally unique and immutable after the supplier is used operationally.
2. Contacts are stored in `SupplierContacts`; at most one active primary contact per supplier is enforced by a filtered unique index.
3. `SupplierProductTerms` is recorded only when product-specific supply terms exist; it does not duplicate general return terms.
4. A product may have multiple suppliers. Supplier prices are effective-dated and a PO retains its own price/code snapshot.
5. Supplier product codes and supplier barcodes are unique within the supplier, not globally across suppliers. At least one identifier must be present.
6. `SupplierReturnTerms` is supplier-level, versioned and effective-dated. A later version never rewrites a previously approved return. Case-specific exceptions are recorded on the Central return decision.
7. Supplier status values: Pending=1, Approved=2, Suspended=3. Only Approved suppliers may receive new POs. Referenced suppliers are deactivated/suspended, never deleted.

## 3. Purchase requests and purchase orders

### 3.1 Purchase requests
- A Branch request may contain multiple product lines.
- The Branch creates the request and line GUIDs; Central preserves the same IDs in its workflow copy.
- Central decisions are append-only and may approve, reject or return the request for correction; per-line quantities/adjustments are recorded.
- Approval of a request does not create a PO automatically. Central procurement staff decide supplier sourcing and create POs separately.
- A single request may be fulfilled by multiple POs, normally one PO per selected supplier.

### 3.2 Purchase orders
- One PO belongs to exactly one supplier. A PO cannot contain lines sourced from different suppliers.
- A supplier may have many POs; a request may be linked to multiple POs. A PO may be created without a request only through an authorized Central workflow.
- A PO is not approved unless the supplier status is Approved at the approval transaction.
- Approved PO snapshots are immutable for ordinary editing. Changes use an explicit Central amendment operation with a monotonically increasing RevisionNumber, rowversion concurrency and an audit before/after record.
- After any quantity has been received, amendments may affect only the remaining unreceived quantity/value. Received quantities, receipt facts, batch costs and invoice matches are never rewritten.
- Branch receives the approved PO revision as a read-only projection. A stale revision cannot authorize new receiving after a newer approved revision is applied.
- PO number is globally unique in Central. Order status is derived from approved/cumulative receipt quantities and explicit cancellation state, not a manually editable status.

## 4. Receiving and exception approval

1. Partial receiving is allowed. Multiple receipt headers may refer to the same PO and PO line over time.
2. A normal receipt must reference an Approved PO and a line belonging to that PO. The Branch validates the PO revision and remaining receivable quantity.
3. Exceptional receipt (no approved PO) requires a Central approval before physical acceptance is posted to inventory. The Branch first creates a durable receipt-intent header with its GUID, supplier, branch and reason; Central records the exception decision against that stable receipt ID; only after the approved command is applied may the Branch complete physical receipt and post stock.
4. The exception approval must be valid for the same Branch and Supplier, and must be unexpired/not already consumed. A command ID and OperationId make its use idempotent.
5. Received quantities are recorded as physical facts. Accepted quantities are posted to Branch inventory in the same Branch transaction as InventoryBatch and InventoryMovement creation.
6. Any quantity above the PO's remaining ordered quantity is excess. Excess remains quarantined/non-sellable until Central approves the exact quantity; approval is applied through a durable Branch command. Central never updates Branch stock directly.
7. Rejected or unaccepted quantities do not enter sellable stock. Receipt corrections are append-only/compensating; do not erase physical receipt evidence.
8. ExpiryDate is required for products with RequiresExpiryTracking=true. Actual unit cost is retained per received batch and is not overwritten by supplier quote changes or averaged across batches.

## 5. Supplier invoice registration and three-way match

- Branch registers supplier invoice header/lines and preserves the same GUIDs in the Central approval copy.
- Supplier invoice number is unique per Supplier, across all Branches. Add a normalized invoice-number key and enforce unique `(SupplierId, NormalizedSupplierInvoiceNumber)`; original display number is retained.
- A supplier invoice cannot be approved until every material line is matched or a discrepancy has an explicit Central resolution.
- Three-way match is Invoice ↔ Approved PO ↔ Actual Receipt.
- One invoice line may be split across multiple receipt lines to support partial receiving. Each match row references one invoice line, one PO line and one receipt line.
- Match quantities cannot exceed invoice line quantity, approved PO line quantity, or the remaining accepted receipt quantity available for matching. Enforce cumulative caps transactionally.
- Duplicate invoice registration from another Branch for the same supplier is rejected centrally; it does not create a second payable.
- Supplier invoice documents use protected object-storage references and file hashes. Never store arbitrary public URLs or payment/card secrets.
- JOD is the only enabled settlement currency in the first release. CurrencyCode remains explicit in the schema for traceability; non-JOD invoice/payment settlement is blocked until an approved exchange-rate and rounding contract exists. No implicit conversion is performed.

## 6. Supplier payment header and allocations

TD-31 is authoritative and supersedes the one-payment/one-invoice model.

### 6.1 `procurement.SupplierPayments` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierPaymentId | uniqueidentifier | No | PK; UUID v4 |
| SupplierId | uniqueidentifier | No | One payment is for one supplier |
| CreatedByUserId | uniqueidentifier | No | Central actor who created the payment |
| PaymentReference | nvarchar(100) | No | Central unique reference |
| PaymentAmount | decimal(18,3) | No | Positive amount |
| CurrencyCode | char(3) | No | JOD in first release |
| PaymentMethod | tinyint | No | Approved Central payment method |
| PaymentStatus | tinyint | No | Draft=1 / Approved=2 / Executed=3 / Failed=4 / Reversed=5 |
| ApprovedByUserId | uniqueidentifier | Yes | Required on approval |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| ExecutedByUserId | uniqueidentifier | Yes | Required on execution |
| ExecutedAtUtc | datetime2(3) | Yes | UTC |
| ExternalReference | nvarchar(150) | Yes | Bank/provider reference |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

CHECK PaymentAmount > 0; CHECK PaymentStatus IN (1,2,3,4,5). ApprovedByUserId and ApprovedAtUtc are required from Approved onward; ExecutedByUserId and ExecutedAtUtc are required for Executed/Reversed. PaymentReference is unique in Central under the explicitly configured business-reference collation; do not normalize or rewrite the stored display value.

`PaymentMethod` is a tinyint referencing the owner-approved `SupplierPaymentMethod` catalogue in TD-34: Cash=1, BankTransfer=2, Cheque=3, Card=4, OtherApproved=5. The physical implementation must add a named CHECK constraint allowing exactly (1,2,3,4,5); `OtherApproved` requires an explanatory external reference or payment note. This catalogue approval does not authorize migrations before the remaining physical-schema reconciliation gate.

### 6.2 `procurement.SupplierPaymentAllocations` — Central

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierPaymentAllocationId | uniqueidentifier | No | PK; UUID v4 |
| SupplierPaymentId | uniqueidentifier | No | FK → SupplierPayments |
| SupplierId | uniqueidentifier | No | Repeated for same-supplier composite FK validation |
| SupplierInvoiceId | uniqueidentifier | No | FK → SupplierInvoices |
| AllocatedAmount | decimal(18,3) | No | Positive amount |
| CreatedAtUtc | datetime2(3) | No | UTC |
| CreatedByUserId | uniqueidentifier | No | Central actor |

**Constraints and transactional rules**
- One payment header may allocate to multiple invoices, but all invoices must belong to the same SupplierId as the payment.
- Unique `(SupplierPaymentId, SupplierInvoiceId)`; an invoice appears at most once per payment.
- Allocation currency equals payment/invoice currency.
- Total allocations must equal PaymentAmount before the payment can transition to Executed; Draft/Approved may be assembled before final posting.
- Sum of allocations cannot exceed PaymentAmount; each invoice's cumulative successful allocations cannot exceed its approved outstanding amount.
- Allocation posting and payment status transition occur in one Central transaction using a concurrency-controlled invoice payable balance/state. Concurrent payments cannot consume the same outstanding amount.
- A reversal is a compensating financial record/state transition; it does not delete original allocations.
- Branches cannot create, approve, execute or confirm SupplierPayments.

## 7. Supplier returns

- Return request is linked to the original receipt and exact InventoryBatch/receipt line.
- Central approves before Branch prepares/physically hands over goods.
- Return quantity cannot exceed the available returnable quantity after prior returns, sales/stock issues and other dispositions.
- Branch records physical preparation/handover as immutable events; the stock issue is committed in the Branch ledger at the approved physical handover boundary.
- Central records supplier response and settlement method (refund, replacement, credit note or approved case-specific agreement).
- Settlement is not a general ledger or AP subledger posting.

## 8. Required physical indexes and constraints

- Unique SupplierCode.
- Filtered unique active primary SupplierContact per Supplier.
- Unique SupplierProductCode and SupplierBarcode within Supplier scope when non-null.
- Unique SupplierProductPrice effective start per Supplier/Product/Unit; overlapping active periods are rejected transactionally.
- Unique PurchaseOrderNumber.
- Unique normalized SupplierInvoiceNumber per Supplier across all Branches.
- Unique (SupplierPaymentId, SupplierInvoiceId) and same-supplier composite FKs for payment allocations.
- Check positive quantities/prices/amounts where applicable; all status/type values use named CHECK constraints.
- RowVersion on mutable supplier, request, PO, receipt and payment state.
- All foreign keys remain local to the Central or Branch database. Cross-site IDs are correlation GUIDs only.

## 9. Implementation and test boundary

- Central is the authority for suppliers, request decisions, POs, invoice match, payment allocation, return approval and settlements.
- Branch is the authority for request origin, physical receipt, invoice registration origin, and physical return events.
- Test multi-PO sourcing from one request, one-supplier-per-PO, approved amendment after partial receipt, exceptional receipt before inventory posting, excess approval command replay, duplicate supplier invoice across Branches, invoice-line split match, payment across multiple same-supplier invoices, allocation overpayment race, and reversal auditability.
- This supplement does not generate EF Core mappings or migrations. They are added after the complete Central and Branch physical schema packages are reconciled.


## 10. Supplier payment and invoice-number physical mapping based on approved direction (2026-11-29)

### 10.1 Supplier payment header corrections

The authoritative SupplierPayments model is a payment header plus SupplierPaymentAllocations. The header must not contain SupplierInvoiceId; the child allocation table is the only invoice relationship.

Add/confirm these header fields:
- `CreatedByUserId uniqueidentifier NOT NULL`: Central actor who created the payment.
- `PaymentReference nvarchar(100) NOT NULL`: human/business reference, unique within Central payment records.

Constraints:
- Unique PaymentReference using the explicit column collation `Latin1_General_100_BIN2`, matching TD-17 §7 and TD-34. Preserve the supplied reference without case folding, trimming or silent normalization.
- SupplierPayments has a composite alternate key `(SupplierPaymentId, SupplierId)`; SupplierPaymentAllocations carries SupplierId and references this key. Its invoice relationship uses `(SupplierInvoiceId, SupplierId)` to ensure same-supplier allocation.
- Remove any single SupplierInvoiceId column/FK from SupplierPayments in the physical mapping. Invoice identity belongs only to SupplierPaymentAllocations.
- Payment creation, approval, allocation validation and execution remain Central-only and transactionally enforce allocation totals and outstanding invoice caps.

### 10.2 Supplier invoice duplicate key

Add `NormalizedSupplierInvoiceNumber nvarchar(80) NOT NULL` to the Central SupplierInvoices record and its Central approval copy. Preserve `SupplierInvoiceNumber` exactly as submitted.

Normalization contract:
- Remove surrounding whitespace only.
- Define the NormalizedSupplierInvoiceNumber column itself with an explicit case-insensitive/accent-sensitive column collation such as `Latin1_General_100_CI_AS`; then enforce unique (SupplierId, NormalizedSupplierInvoiceNumber). The collation controls comparison only and does not rewrite stored text.
- Preserve leading zeroes, internal whitespace, punctuation, separators and all other characters; do not strip hyphens or rewrite invoice numbering.
- Compute the normalized value deterministically in the Application Layer and validate it against the database collation; the database unique index is authoritative.
- Unique `(SupplierId, NormalizedSupplierInvoiceNumber)` across all Branch-originated invoice records synchronized to Central. This prevents the same supplier invoice from being registered by multiple Branches.
- Reject empty normalized values. A duplicate is an integrity conflict requiring resolution; do not silently merge invoices.

### 10.3 Purchase order revisions

Add nullable `CurrentRevisionNumber int` to PurchaseOrders; it remains NULL while the PO is Draft and becomes 1 in the same transaction that creates the initial approved revision. CHECK CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1. Create an append-only `PurchaseOrderRevisions` table with PurchaseOrderRevisionId uniqueidentifier Guid PK, PurchaseOrderId uniqueidentifier FK, RevisionNumber int NOT NULL, ChangedByUserId uniqueidentifier NOT NULL FK → auth.Users, ChangedAtUtc datetime2(3) NOT NULL, ChangeReason nvarchar(1000) NOT NULL, SnapshotPayload nvarchar(max) NOT NULL with ISJSON validation, ApprovedByUserId uniqueidentifier NOT NULL FK → auth.Users and ApprovedAtUtc datetime2(3) NOT NULL. Enforce unique (PurchaseOrderId, RevisionNumber) and CHECK RevisionNumber >= 1. Only approved revisions are stored; revision rows are immutable and never updated/deleted. Add a composite FK from PurchaseOrders (PurchaseOrderId, CurrentRevisionNumber) to PurchaseOrderRevisions (PurchaseOrderId, RevisionNumber) after both tables exist. The initial approval inserts revision 1 and sets CurrentRevisionNumber=1 atomically. Each approved amendment inserts the next revision and updates CurrentRevisionNumber in the same Central transaction under PurchaseOrders.RowVersion concurrency. A Draft PO has no current approved revision; historical approved snapshots are never overwritten.


SupplierInvoices must expose alternate key (SupplierInvoiceId, SupplierId) in Central. SupplierPayments exposes alternate key (SupplierPaymentId, SupplierId). SupplierPaymentAllocations uses composite FKs to both alternate keys, preventing an allocation from linking a payment header and invoice that belong to different suppliers. The allocation's SupplierId is required and is not a user-editable independent value; it is validated against both parents.


The SupplierInvoices alternate key (SupplierInvoiceId, SupplierId) is enforced in Central and is also present on the synchronized Central approval copy. SupplierPaymentAllocations has composite FKs (SupplierPaymentId, SupplierId) → SupplierPayments and (SupplierInvoiceId, SupplierId) → SupplierInvoices. This is a database-enforced same-supplier rule, not only an Application validation.


## 12. Numeric code physical parity — Procurement

The Central `procurement.SupplierPayments` table must enforce:

- `CK_SupplierPayments_PaymentMethod_Code`: `PaymentMethod IN (1,2,3,4,5)`.
- `CK_SupplierPayments_OtherApproved_ExternalReference_Required`: `(PaymentMethod <> 5 OR NULLIF(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(ExternalReference, N' ', N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), NCHAR(160), N''), N'') IS NOT NULL)`; the Application Layer also rejects other Unicode whitespace-only references.
- `CK_SupplierPayments_PaymentStatus_Code`: `PaymentStatus IN (1,2,3,4,5)`.

`procurement.SupplierReturnLines` exists as a Branch-originated line with a synchronized Central copy. Both copies enforce `CK_SupplierReturnLines_ReturnReason_Code` (`ReturnReason IN (1,2,3,4,5,6,7)`) and `CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther` (Other=7 requires `ReturnReasonDetails` to remain non-empty after removing ordinary space, tab, line-feed, carriage-return and non-breaking-space characters; all other reasons require it to be NULL). The Application Layer rejects other Unicode whitespace-only values. The two databases use the same constraint names and definitions independently; no cross-database FK is introduced. See TD-17 Section 14 for the added nullable line detail field and exact expression.


## 14. Procurement numeric code CHECK constraints

The following named constraints enforce the owner-approved TD-17 code families in both authoritative and synchronized copies. Names are identical across the separate databases where the same table is projected; each database enforces its own local rows. These are design contracts, not executable DDL.

| Owning database | Physical field | Code family | Required named CHECK | Exact predicate |
|---|---|---|---|---|
| Central | `procurement.Suppliers.SupplierStatus` | SupplierStatus | `CK_Suppliers_SupplierStatus_Code` | `SupplierStatus IN (1,2,3)` |
| Central | `procurement.SupplierReturnTerms.TransportCostResponsibility` (nullable) | SupplierReturnTransportCostResponsibility | `CK_SupplierReturnTerms_TransportCostResponsibility_Code` | `TransportCostResponsibility IS NULL OR TransportCostResponsibility IN (1,2,3)` |
| Central | `procurement.SupplierReturnTerms.CompensationMethod` (nullable) | SupplierReturnCompensationMethod | `CK_SupplierReturnTerms_CompensationMethod_Code` | `CompensationMethod IS NULL OR CompensationMethod IN (1,2,3,4)` |
| Branch and Central copy | `procurement.PurchaseRequests.RequestStatus` | PurchaseRequestStatus | `CK_PurchaseRequests_RequestStatus_Code` | `RequestStatus IN (1,2,3,4,5)` |
| Central | `procurement.PurchaseRequestDecisions.Decision` | PurchaseRequestDecision | `CK_PurchaseRequestDecisions_Decision_Code` | `Decision IN (1,2,3)` |
| Central | `procurement.PurchaseRequestDecisionLines.LineDecision` | PurchaseRequestLineDecision | `CK_PurchaseRequestDecisionLines_LineDecision_Code` | `LineDecision IN (1,2,3)` |
| Central | `procurement.PurchaseOrders.PurchaseOrderStatus` | PurchaseOrderStatus | `CK_PurchaseOrders_PurchaseOrderStatus_Code` | `PurchaseOrderStatus IN (1,2,3,4,5)` |
| Branch and Central copy | `procurement.PurchaseReceipts.ReceiptStatus` | PurchaseReceiptStatus | `CK_PurchaseReceipts_ReceiptStatus_Code` | `ReceiptStatus IN (1,2,3,4,5)` |
| Central | `procurement.PurchaseReceiptDecisions.Decision` | PurchaseReceiptDecision | `CK_PurchaseReceiptDecisions_Decision_Code` | `Decision IN (1,2,3)` |
| Central | `procurement.PurchaseReceiptDecisions.DecisionType` | PurchaseReceiptDecisionType | `CK_PurchaseReceiptDecisions_DecisionType_Code` | `DecisionType IN (1,2,3)` |
| Central | `procurement.PurchaseReceiptDecisionLines.Decision` | PurchaseReceiptDecisionLine | `CK_PurchaseReceiptDecisionLines_Decision_Code` | `Decision IN (1,2)` |
| Branch and Central copy | `procurement.SupplierInvoices.InvoiceStatus` | SupplierInvoiceStatus | `CK_SupplierInvoices_InvoiceStatus_Code` | `InvoiceStatus IN (1,2,3,4,5)` |
| Central | `procurement.SupplierInvoiceMatchLines.MatchStatus` | SupplierInvoiceMatchStatus | `CK_SupplierInvoiceMatchLines_MatchStatus_Code` | `MatchStatus IN (1,2,3,4)` |
| Central | `procurement.SupplierInvoiceDiscrepancies.DiscrepancyType` | SupplierInvoiceDiscrepancyType | `CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code` | `DiscrepancyType IN (1,2,3,4)` |
| Central | `procurement.SupplierInvoiceDiscrepancies.ResolutionStatus` | SupplierInvoiceDiscrepancyResolutionStatus | `CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code` | `ResolutionStatus IN (1,2,3,4)` |
| Central | `procurement.SupplierPayments.PaymentMethod` | SupplierPaymentMethod | `CK_SupplierPayments_PaymentMethod_Code` | `PaymentMethod IN (1,2,3,4,5)` |
| Central | `procurement.SupplierPayments.PaymentStatus` | SupplierPaymentStatus | `CK_SupplierPayments_PaymentStatus_Code` | `PaymentStatus IN (1,2,3,4,5)` |
| Branch and Central copy | `procurement.SupplierReturns.ReturnStatus` | SupplierReturnStatus | `CK_SupplierReturns_ReturnStatus_Code` | `ReturnStatus IN (1,2,3,4,5,6,7,8)` |
| Branch and Central copy | `procurement.SupplierReturnLines.ReturnReason` | SupplierReturnReason | `CK_SupplierReturnLines_ReturnReason_Code` | `ReturnReason IN (1,2,3,4,5,6,7)` |
| Branch and Central history copy | `procurement.SupplierReturnEvents.EventType` | SupplierReturnEventType | `CK_SupplierReturnEvents_EventType_Code` | `EventType IN (1,2,3,4)` |
| Central | `procurement.SupplierReturnSettlements.CompensationMethod` | SupplierReturnCompensationMethod | `CK_SupplierReturnSettlements_CompensationMethod_Code` | `CompensationMethod IN (1,2,3,4)` |
| Central | `procurement.SupplierReturnSettlements.SettlementStatus` | SupplierReturnSettlementStatus | `CK_SupplierReturnSettlements_SettlementStatus_Code` | `SettlementStatus IN (1,2,3)` |

### 14.1 Conditional supplier-payment constraint

Add `CK_SupplierPayments_OtherApproved_ExternalReference_Required`:

```sql
CHECK (
    PaymentMethod <> 5
    OR NULLIF(
        REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(
            ExternalReference,
            N' ', N''), NCHAR(9), N''), NCHAR(10), N''),
            NCHAR(13), N''), NCHAR(160), N''),
        N''
    ) IS NOT NULL
)
```

This is separate from the PaymentMethod allowlist. The Application Layer must also reject other Unicode whitespace-only values. Preserve the accepted ExternalReference exactly as entered; do not normalize or rewrite it.

### 14.2 Semantic safeguards

1. PurchaseRequestDecision and PurchaseRequestLineDecision are separate code families; line-level Adjust is not valid for the header decision.
2. PurchaseReceiptDecision, PurchaseReceiptDecisionType and PurchaseReceiptDecisionLine are separate code families with different meanings and columns.
3. SupplierInvoiceMatchStatus, SupplierInvoiceDiscrepancyType and SupplierInvoiceDiscrepancyResolutionStatus are separate code families.
4. SupplierReturnStatus and SupplierReturnSettlementStatus are separate lifecycles. SupplierReturnEventType is an append-only event classification, not a status.
5. SupplierReturnCompensationMethod is shared only by SupplierReturnTerms.CompensationMethod and SupplierReturnSettlements.CompensationMethod. It is distinct from SupplierPaymentMethod and customer PaymentMethodType.
6. SupplierPaymentMethod.OtherApproved requires an explanatory ExternalReference. SupplierReturnReason.Other requires ReturnReasonDetails under the existing TD-17 Section 14 constraint.
7. PaymentStatus, ReturnReason and their already approved constraints retain their existing values and names. No status is renumbered.


## 13. Branch receipt-line to inventory-batch provenance — 2026-12-02

The Branch receipt/batch relationship is one-to-zero-or-one:

- One Branch `PurchaseReceiptLine` represents one physical supplier batch and may produce at most one `inventory.InventoryBatches` row.
- Distinct physical supplier batches received against the same PO line are represented by distinct receipt lines; each line preserves its own received/accepted quantity, unit cost and expiry date.
- `inventory.InventoryBatches.SourcePurchaseReceiptLineId` is the authoritative Branch-local relationship. It references the alternate key `procurement.PurchaseReceiptLines(PurchaseReceiptLineId, ProductId, ProductUnitId)` through the composite FK `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)`.
- A filtered unique index on non-null `SourcePurchaseReceiptLineId` enforces at most one batch per receipt line. The FK and unique index exist only in the Branch database where both authoritative rows reside.
- The Central synchronized receipt projection preserves `PurchaseReceiptLineId` as source identity/correlation; it must not create a cross-database FK to a Branch batch. Separately, TD-32L §§3.1/10.5 specify a Central-local composite FK from the Central `InventoryBatches` projection to the Central receipt-line copy. Its matching composite alternate key on the Central receipt copy and dependent filtered unique index remain physical-parity items in TD-24 §14.32.
- The redundant `PurchaseReceiptLines.InventoryBatchId` column is not part of the approved design. This one-way batch-to-receipt-line FK avoids a circular FK and makes the inventory batch the dependent record.
- This relationship decision does not change the existing Central exceptional/excess approval workflow, Branch inventory transaction boundary, immutable batch-cost policy or Outbox synchronization rules.

This contract is aligned with TD-17 §6.2, TD-14 §4 and TD-32E §7. It is a physical design decision only; EF mappings, DDL, migrations and SQL Server execution tests remain gated by final Central/Branch physical-schema approval.

## 15. Physical mappings completed from TD-17 — 2026-12-03

This section closes the table-shape gap identified by the whole-package source audit. The detailed business definitions remain in TD-17; the following are the corresponding Central/Branch physical mappings. All primary keys are `uniqueidentifier` GUIDs. Where the same Branch-originated record is copied to Central, the source GUID is preserved as the row identity only where TD-17 explicitly requires stable IDs across copies; there is no cross-database SQL foreign key.

### 15.1 `procurement.SupplierProductIdentifiers` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductIdentifierId | uniqueidentifier | No | PK; Guid |
| SupplierId | uniqueidentifier | No | FK → procurement.Suppliers |
| ProductId | uniqueidentifier | No | FK → catalog.Products |
| ProductUnitId | uniqueidentifier | Yes | Optional composite FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| SupplierProductCode | nvarchar(80) | Yes | Supplier's own product code; preserve submitted value |
| SupplierBarcode | nvarchar(64) | Yes | Supplier-provided barcode; preserve submitted value |
| IsActive | bit | No | Deactivation only |
| RowVersion | rowversion | No | Concurrency token |

Require at least one non-empty SupplierProductCode or SupplierBarcode; the Application Layer also rejects whitespace-only identifiers without rewriting the submitted value. Enforce this with `CK_SupplierProductIdentifiers_AtLeastOneIdentifier` (`NULLIF(SupplierProductCode, N'') IS NOT NULL OR NULLIF(SupplierBarcode, N'') IS NOT NULL`). Add filtered unique indexes on (SupplierId, SupplierProductCode) and (SupplierId, SupplierBarcode), each applying only when its respective value is NOT NULL. Supplier identifiers are unique within a supplier, not globally. ProductId has a local FK to catalog.Products; the optional unit uses the ProductId/ProductUnitId alternate key so a unit from another product cannot be paired with this identifier.

### 15.2 `procurement.SupplierProductPrices` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductPriceId | uniqueidentifier | No | PK; Guid |
| SupplierId | uniqueidentifier | No | FK → procurement.Suppliers |
| ProductId | uniqueidentifier | No | FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Composite FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| CurrencyCode | char(3) | No | ISO currency code; JOD is the only enabled first-release currency |
| UnitPurchasePrice | decimal(18,3) | No | Supplier's quoted unit price |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| IsActive | bit | No | Current quote status |
| RowVersion | rowversion | No | Concurrency token |

Require `CK_SupplierProductPrices_UnitPurchasePrice_NonNegative` (`UnitPurchasePrice >= 0`) and `CK_SupplierProductPrices_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`). Add a unique index on (SupplierId, ProductId, ProductUnitId, EffectiveFromUtc). Overlapping active effective periods for the same Supplier/Product/Unit are rejected transactionally; the unique start-time index alone is not treated as an overlap detector. A PO retains its own approved price/code snapshot and is not rewritten when a supplier quote changes.

### 15.3 `procurement.PurchaseRequestLines` — Branch origin; Central workflow copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestLineId | uniqueidentifier | No | PK; stable GUID preserved in Central copy |
| PurchaseRequestId | uniqueidentifier | No | Local FK → procurement.PurchaseRequests |
| ProductId | uniqueidentifier | No | Local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Composite local FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| RequestedQuantity | decimal(18,3) | No | Positive quantity |
| LineReason | nvarchar(500) | Yes | Optional reason |
| RowVersion | rowversion | No | Local concurrency token |

Enforce `CK_PurchaseRequestLines_RequestedQuantity_Positive` (`RequestedQuantity > 0`). Branch creates the request-line GUID; Central preserves it in the workflow copy. Each database enforces only local FKs to its own PurchaseRequests and Product/ProductUnit rows. No cross-database FK is created. Add an index on (PurchaseRequestId, ProductId, ProductUnitId). Central decisions and their decision lines remain Central-owned as defined in TD-17.

### 15.4 `procurement.SupplierInvoiceLines` — Branch origin; Central approval copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceLineId | uniqueidentifier | No | PK; stable GUID preserved in Central copy |
| SupplierInvoiceId | uniqueidentifier | No | Local FK → procurement.SupplierInvoices |
| ProductId | uniqueidentifier | No | Local FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Composite local FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| InvoicedQuantity | decimal(18,3) | No | Positive invoiced quantity |
| UnitPrice | decimal(18,3) | No | Non-negative invoiced unit price |
| LineAmount | decimal(18,3) | No | Non-negative invoice line amount |
| RowVersion | rowversion | No | Local concurrency token |

Enforce `CK_SupplierInvoiceLines_InvoicedQuantity_Positive` (`InvoicedQuantity > 0`), `CK_SupplierInvoiceLines_UnitPrice_NonNegative` (`UnitPrice >= 0`) and `CK_SupplierInvoiceLines_LineAmount_NonNegative` (`LineAmount >= 0`). Branch creates the line GUID and Central preserves it in its approval copy. Each database enforces local FKs only. Add an index on (SupplierInvoiceId, ProductId, ProductUnitId). Central SupplierInvoiceMatchLines reference the Central copy of SupplierInvoiceLines; match splitting across receipt/PO lines follows TD-17 and does not alter the source invoice-line snapshot.

### 15.5 Physical ownership and transaction boundaries

- SupplierProductIdentifiers and SupplierProductPrices are Central-owned master/quote records; neither is a Branch authority.
- PurchaseRequestLines are Branch-originated and copied to Central with stable GUID identity. Request header and all lines are committed atomically at Branch before synchronization.
- SupplierInvoiceLines are Branch-originated and copied to Central with stable GUID identity. Invoice header and lines are committed atomically at Branch before synchronization.
- All child FKs are local to the owning database. Central copies never create cross-database FKs to Branch rows.
- The PurchaseOrderRevisions mapping is already fully specified in §10.3 above; it is intentionally not duplicated here.
- This mapping closes documentation coverage only. It does not authorize EF Core configuration, DbContext creation, DDL, migrations or deployment. Final Central/Branch package sign-off and SQL Server 2025 integration evidence remain separate gates.

### 15.6 `procurement.SupplierContacts` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierContactId | uniqueidentifier | No | PK; Guid |
| SupplierId | uniqueidentifier | No | FK → procurement.Suppliers |
| ContactName | nvarchar(150) | No | Contact person |
| Position | nvarchar(100) | Yes | Optional position |
| Phone | nvarchar(32) | Yes | Contact phone |
| Email | nvarchar(254) | Yes | Contact email |
| IsPrimary | bit | No | Primary contact marker |
| IsActive | bit | No | Deactivation only |
| CreatedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

Restrict deletion of referenced Suppliers. Add index (SupplierId, IsActive) and a filtered unique index on SupplierId WHERE IsActive=1 AND IsPrimary=1, enforcing at most one active primary contact per supplier.

### 15.7 `procurement.SupplierProductTerms` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierProductTermId | uniqueidentifier | No | PK; Guid |
| SupplierId | uniqueidentifier | No | FK → procurement.Suppliers |
| ProductId | uniqueidentifier | No | FK → catalog.Products |
| EffectiveFromUtc | datetime2(3) | No | UTC |
| EffectiveToUtc | datetime2(3) | Yes | Exclusive end |
| TermsPayload | nvarchar(max) | Yes | Structured supplier/product supply terms |
| IsActive | bit | No | Current record |
| RowVersion | rowversion | No | Concurrency token |

Enforce `CK_SupplierProductTerms_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`) and `CK_SupplierProductTerms_TermsPayload_Json` (`TermsPayload IS NULL OR ISJSON(TermsPayload)=1`). The Application Layer validates the payload against the approved schema. Keep supplier/product terms distinct from supplier-level return terms; preserve prior effective versions and never rewrite a term snapshot already used by an approved transaction. Add an index on (SupplierId, ProductId, EffectiveFromUtc).

### 15.8 `procurement.PurchaseOrderLines` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseOrderLineId | uniqueidentifier | No | PK; Guid |
| PurchaseOrderId | uniqueidentifier | No | FK → procurement.PurchaseOrders |
| ProductId | uniqueidentifier | No | FK → catalog.Products |
| ProductUnitId | uniqueidentifier | No | Composite FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| SupplierProductCodeSnapshot | nvarchar(80) | Yes | Supplier code at order time |
| OrderedQuantity | decimal(18,3) | No | Positive quantity |
| UnitPurchasePrice | decimal(18,3) | No | Approved price snapshot |
| LineTotal | decimal(18,3) | No | Approved line total snapshot |
| RowVersion | rowversion | No | Concurrency token |

Enforce `CK_PurchaseOrderLines_OrderedQuantity_Positive` (`OrderedQuantity > 0`), `CK_PurchaseOrderLines_UnitPurchasePrice_NonNegative` (`UnitPurchasePrice >= 0`) and `CK_PurchaseOrderLines_LineTotal_NonNegative` (`LineTotal >= 0`). Add an index on (PurchaseOrderId, ProductId, ProductUnitId). PurchaseOrder → PurchaseOrderLines is 1:N. Product/unit FKs are local to Central and must use the ProductId/ProductUnitId alternate key. Approved line snapshots are immutable except through the controlled amendment/revision workflow already specified in §10.3.

### 15.9 `procurement.SupplierInvoiceDueDates` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceDueDateId | uniqueidentifier | No | PK; Guid |
| SupplierInvoiceId | uniqueidentifier | No | FK → procurement.SupplierInvoices |
| DueDate | date | No | Contractual due date |
| DueAmount | decimal(18,3) | No | Positive amount due on this date |
| RowVersion | rowversion | No | Concurrency token |

Enforce `CK_SupplierInvoiceDueDates_DueAmount_Positive` (`DueAmount > 0`). Add an index on (SupplierInvoiceId, DueDate). The due-date schedule is Central-owned and is not copied as an editable Branch record; payment allocations remain linked to SupplierInvoices and must not be inferred from due-date rows.


## 16. Procurement FK delete behavior audit — 2026-12-03

This section makes the delete action explicit for every physical local FK relationship defined by TD-17, TD-14 and the mappings in this document. It is a documentation-level design contract; it does not create EF Core configurations, SQL constraints or migrations.

### 16.1 Required delete policy

- Every physical local FK in the Procurement module uses SQL Server `ON DELETE NO ACTION`; EF Core must configure `DeleteBehavior.NoAction` explicitly. Do not rely on EF Core required-relationship cascade defaults.
- No Procurement FK uses `CASCADE`, `SET NULL` or `SET DEFAULT`. This includes nullable/optional relationships: optionality controls whether the FK value may be NULL, not what happens when a referenced row is deleted.
- Referenced suppliers, products, product units, purchase requests/orders, receipts, invoice records, payments, returns, decisions and history are retained. Business lifecycle changes use status/deactivation or compensating records, not physical deletion.
- Branch-origin and Central synchronized copies each enforce only their own same-database FKs with the same NO ACTION policy. A GUID correlation to a row in the other database is not an FK and has no SQL delete action.

### 16.2 Local FK inventory — Central and Branch copies

| Principal | Dependent / FK | Delete action | Reason |
|---|---|---|---|
| `procurement.Suppliers` | `SupplierContacts.SupplierId` | NO ACTION | Preserve supplier contact/history; supplier is suspended/deactivated, not deleted. |
| `procurement.Suppliers` | `SupplierProductTerms.SupplierId` | NO ACTION | Preserve effective-dated supply terms. |
| `procurement.Suppliers` | `SupplierReturnTerms.SupplierId` | NO ACTION | Preserve versioned return terms. |
| `procurement.Suppliers` | `SupplierProductIdentifiers.SupplierId` | NO ACTION | Preserve supplier product identifiers and their provenance. |
| `procurement.Suppliers` | `SupplierProductPrices.SupplierId` | NO ACTION | Preserve supplier quote history. |
| `catalog.Products` | `SupplierProductTerms.ProductId`, `SupplierProductIdentifiers.ProductId`, `SupplierProductPrices.ProductId` | NO ACTION | Product master cannot be removed while referenced by supplier records. |
| `catalog.ProductUnits` | Product-unit composite FKs from `SupplierProductIdentifiers` and `SupplierProductPrices` | NO ACTION | Preserve unit identity and prevent deleting a referenced unit. |
| `procurement.PurchaseRequests` | `PurchaseRequestLines.PurchaseRequestId` and `PurchaseRequestDecisions.PurchaseRequestId` | NO ACTION | Preserve request contents and append-only decision history. |
| `procurement.PurchaseRequestDecisions` | `PurchaseRequestDecisionLines.PurchaseRequestDecisionId` | NO ACTION | Preserve decision-line outcomes. |
| `procurement.PurchaseRequestLines` | `PurchaseRequestDecisionLines.PurchaseRequestLineId` (Central copy) | NO ACTION | Preserve the request-line identity used by decisions. |
| `catalog.Products` / `catalog.ProductUnits` | Product and composite product-unit FKs from Central `PurchaseRequestLines` | NO ACTION | A submitted request retains the product/unit identity it requested. |
| `procurement.Suppliers` | `PurchaseOrders.SupplierId` | NO ACTION | Purchase orders are retained; supplier status controls future ordering. |
| `procurement.PurchaseRequests` | Optional `PurchaseOrders.PurchaseRequestId` | NO ACTION | Preserve the source request when an order was created from one. NULL remains permitted for direct authorized orders. |
| `procurement.PurchaseOrders` | `PurchaseOrderLines.PurchaseOrderId`, `PurchaseOrderRevisions.PurchaseOrderId` | NO ACTION | Preserve approved order lines and immutable revision history. |
| `procurement.PurchaseOrders` | Composite current-revision FK to `PurchaseOrderRevisions(PurchaseOrderId, RevisionNumber)` | NO ACTION | Do not delete an approved revision referenced by the current pointer. |
| `auth.Users` | `PurchaseOrderRevisions.ChangedByUserId` and `ApprovedByUserId` | NO ACTION | Preserve the actors recorded on immutable approved revision snapshots; these are the explicit actor FKs in TD-32C §10.3. |
| `catalog.Products` / `catalog.ProductUnits` | Product and composite product-unit FKs from `PurchaseOrderLines` | NO ACTION | Preserve ordered product/unit snapshots and references. |
| `procurement.PurchaseReceiptDecisions` | `PurchaseReceiptDecisionLines.PurchaseReceiptDecisionId` | NO ACTION | Preserve Central approval/rejection outcomes. |
| `procurement.SupplierInvoices` | `SupplierInvoiceLines.SupplierInvoiceId`, `SupplierInvoiceDiscrepancies.SupplierInvoiceId`, `SupplierInvoiceDueDates.SupplierInvoiceId` | NO ACTION | Preserve invoice lines, discrepancy resolution and due-date schedule. |
| `procurement.SupplierInvoiceLines` | `SupplierInvoiceMatchLines.SupplierInvoiceLineId`; optional `SupplierInvoiceDiscrepancies.SupplierInvoiceLineId` | NO ACTION | Preserve three-way match and discrepancy evidence. |
| `procurement.PurchaseOrderLines` | `SupplierInvoiceMatchLines.PurchaseOrderLineId` | NO ACTION | Preserve the approved PO line used in invoice matching. |
| Central `procurement.PurchaseReceiptLines` projection | `SupplierInvoiceMatchLines.PurchaseReceiptLineId` | NO ACTION | Preserve the synchronized receipt evidence used in three-way matching. |
| `procurement.Suppliers` | `SupplierPayments.SupplierId` | NO ACTION | Preserve payment ownership and financial history. |
| `procurement.SupplierPayments` | Composite `SupplierPaymentAllocations(SupplierPaymentId, SupplierId)` FK | NO ACTION | Preserve payment allocation history and same-supplier integrity. |
| `procurement.SupplierInvoices` | Composite `SupplierPaymentAllocations(SupplierInvoiceId, SupplierId)` FK | NO ACTION | Preserve invoice settlement history and same-supplier integrity. |
| `procurement.SupplierReturns` | `SupplierReturnLines.SupplierReturnId`, `SupplierReturnEvents.SupplierReturnId`, `SupplierReturnSettlements.SupplierReturnId` | NO ACTION | Preserve return lines, physical handover events and compensation history. |
| Central `procurement.PurchaseReceiptLines` projection | Composite `inventory.InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` FK | NO ACTION | Preserve source receipt provenance in the Central batch projection. The Central receipt copy needs the matching composite alternate key; Central batch dependent uniqueness remains open in TD-24 §14.32. |
| Branch-local `procurement.PurchaseReceiptLines` | Composite `inventory.InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` FK | NO ACTION | Preserve the source receipt evidence for each created batch. |
| Branch-local `inventory.InventoryBatches` | `procurement.SupplierReturnLines.InventoryBatchId` FK | NO ACTION | Preserve stock batch provenance and return traceability. |

### 16.3 Branch-local and synchronized-copy rules

- `PurchaseRequestLines.PurchaseRequestId` references the local `PurchaseRequests` copy in Branch and independently in Central. Product and ProductUnit references are likewise local to each database where the corresponding catalogue rows exist.
- `PurchaseReceiptLines.PurchaseReceiptId` references the local `PurchaseReceipts` row. The receipt-to-lines FK is NO ACTION in Branch and in the Central synchronized copy.
- `SupplierInvoiceLines.SupplierInvoiceId` references the local `SupplierInvoices` row. The invoice-to-lines FK is NO ACTION in Branch and in the Central synchronized copy.
- `SupplierReturnLines.SupplierReturnId` and `SupplierReturnEvents.SupplierReturnId` reference the local `SupplierReturns` copy where the relationship is physically present. Their local FKs use NO ACTION.
- `SupplierReturnLines.PurchaseReceiptLineId` is retained as the original receipt-line GUID; do not treat it as a physical FK unless the final owning-module physical matrix explicitly defines that local constraint. The reference from Branch `SupplierReturnLines.InventoryBatchId` to `inventory.InventoryBatches` is Branch-local and uses NO ACTION. A Central inventory projection may be referenced only by a local FK if that projection is present in Central; it must never reference the Branch database.
- Central receipt decisions retain the receipt GUID as a synchronized correlation unless a same-database FK is explicitly defined by the approved physical mapping. Do not infer a FK merely from a GUID column.

### 16.4 Non-FK GUIDs and unresolved actor references

The following remain GUID correlations/actor data, not new FKs under this audit: Branch `PurchaseReceipts.PurchaseOrderId`, `PurchaseOrderLineId` and `ExceptionalApprovalId`; Branch/source branch and employee identifiers unless an approved local employee projection FK is explicitly defined; Central decision actor IDs unless separately enumerated by the approved Identity actor-FK contract; supplier/branch/product references in synchronized records where the target is in the other database; and all source IDs used only for synchronization. Do not add FKs to `auth.Users`, `org.Employees`, `org.Branches` or other modules based only on a column name or actor semantics. Any future actor FK must be added to the owning module's approved physical relationship matrix first.

### 16.5 Audit boundary

The matrix above covers the Procurement FKs that are explicitly defined by TD-17/TD-14/TD-32C and the linked Branch inventory provenance contract. It does not claim the global 226-entry row-by-row audit is complete. In particular, the exact existence and tuple of each local FK must still be reconciled against all module physical sources during final whole-package review. No EF mapping, DbContext, DDL or migration is authorized by this section.


## 17. Supplier master and return-terms physical mappings — 2026-12-04

This section closes the Supplier master/terms mapping batch identified in TD-24 §14.39. TD-17 §§3.1 and 3.4 remain the logical source; TD-32C §2 remains authoritative for the owner-approved supplier lifecycle and return-term decisions. These are physical design contracts only, not DDL or implementation authorization.

### 17.1 `procurement.Suppliers` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierId | uniqueidentifier | No | PK; Guid |
| SupplierCode | nvarchar(40) COLLATE Latin1_General_100_BIN2 | No | Centrally assigned; globally unique; preserve exact entered/assigned text; immutable after operational use |
| LegalName | nvarchar(200) | No | Supplier legal/display name |
| ContactEmail | nvarchar(254) | Yes | Main contact email |
| ContactPhone | nvarchar(32) | Yes | Main contact phone |
| Address | nvarchar(500) | Yes | Address text |
| SupplierStatus | tinyint | No | Pending=1; Approved=2; Suspended=3 |
| ApprovedAtUtc | datetime2(3) | Yes | UTC approval timestamp |
| ApprovedByUserId | uniqueidentifier | Yes | Central actor GUID; actor-FK status follows §16.4 |
| SuspendedAtUtc | datetime2(3) | Yes | UTC suspension timestamp |
| SuspendedByUserId | uniqueidentifier | Yes | Central actor GUID; actor-FK status follows §16.4 |
| SuspensionReason | nvarchar(500) | Yes | Required when SupplierStatus=3 |
| CreatedAtUtc | datetime2(3) | No | UTC creation timestamp |
| CreatedByUserId | uniqueidentifier | No | Central actor GUID; actor-FK status follows §16.4 |
| UpdatedAtUtc | datetime2(3) | Yes | UTC last-update timestamp |
| UpdatedByUserId | uniqueidentifier | Yes | Central actor GUID; actor-FK status follows §16.4 |
| RowVersion | rowversion | No | SQL Server concurrency token |

**Keys, indexes and constraints**

- PK: `PK_Suppliers` on `SupplierId`.
- Unique key/index: `UX_Suppliers_SupplierCode` on `SupplierCode`. The BIN2 collation makes uniqueness comparison exact and case-sensitive while retaining the original text; application validation rejects empty/whitespace-only codes without silently changing the value.
- CHECK: `CK_Suppliers_SupplierStatus_Code`: `SupplierStatus IN (1,2,3)` (existing code contract in §14).
- CHECK: `CK_Suppliers_SuspensionReason_Required`: `SupplierStatus <> 3 OR NULLIF(LTRIM(RTRIM(SuspensionReason)), N'') IS NOT NULL`.
- CHECK: `CK_Suppliers_ApprovalActorTimestamp_Paired`: `(ApprovedAtUtc IS NULL AND ApprovedByUserId IS NULL) OR (ApprovedAtUtc IS NOT NULL AND ApprovedByUserId IS NOT NULL)`.
- CHECK: `CK_Suppliers_SuspensionActorTimestamp_Paired`: `(SuspendedAtUtc IS NULL AND SuspendedByUserId IS NULL) OR (SuspendedAtUtc IS NOT NULL AND SuspendedByUserId IS NOT NULL)`.
- Add a non-unique index on `(SupplierStatus, SupplierCode)` only if query-plan evidence demonstrates a need; the unique SupplierCode index is the baseline lookup path. No speculative extra index is required in this batch.
- `RowVersion` is the concurrency token for supplier master updates. SupplierCode cannot be changed after operational use; supplier records referenced by procurement transactions are suspended/deactivated, never physically deleted.
- Only Approved suppliers may receive new POs. The supplier status is revalidated within the Central PO approval transaction; a prior UI/API read is not sufficient.
- Actor IDs remain GUID data, not physical FKs, because §16.4 explicitly prohibits inferring actor FKs without an approved Identity actor-FK contract. Do not add FKs to `auth.Users` or `org.Employees` in this batch.

**Foreign keys and delete behavior**

- This table is the principal for the already documented local NO ACTION FKs from SupplierContacts, SupplierProductTerms, SupplierProductIdentifiers, SupplierProductPrices, SupplierReturnTerms, PurchaseOrders, SupplierPayments and other explicitly mapped dependents. No cross-database FK is introduced.
- Supplier rows are retained; lifecycle changes use Pending/Approved/Suspended, never physical deletion. All local Procurement FKs use NO ACTION under §16.

### 17.2 `procurement.SupplierReturnTerms` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnTermId | uniqueidentifier | No | PK; Guid |
| SupplierId | uniqueidentifier | No | Local FK → procurement.Suppliers |
| Version | int | No | Positive, monotonically increasing version per supplier |
| AcceptedReasons | nvarchar(max) | Yes | Structured JSON list of accepted return reasons |
| ReturnWindowDays | int | Yes | Supplier-agreed return window; non-negative when supplied |
| GoodsConditionRequirements | nvarchar(1000) | Yes | Goods condition requirements |
| PackagingRequirements | nvarchar(1000) | Yes | Packaging requirements |
| ExpiryRequirements | nvarchar(1000) | Yes | Expiry-related requirements |
| TransportCostResponsibility | tinyint | Yes | Supplier=1; Supermarket=2; AgreedPerCase=3 |
| CompensationMethod | tinyint | Yes | Refund=1; Replacement=2; CreditNote=3; AgreedPerCase=4 |
| EffectiveFromUtc | datetime2(3) | No | UTC inclusive start |
| EffectiveToUtc | datetime2(3) | Yes | UTC exclusive end |
| RecordedAtUtc | datetime2(3) | No | UTC record timestamp |
| RecordedByUserId | uniqueidentifier | No | Central actor GUID; actor-FK status follows §16.4 |
| RowVersion | rowversion | No | SQL Server concurrency token |

**Keys, indexes and constraints**

- PK: `PK_SupplierReturnTerms` on `SupplierReturnTermId`.
- FK: `FK_SupplierReturnTerms_Suppliers_SupplierId` on `SupplierId` → `Suppliers(SupplierId)`, ON DELETE NO ACTION.
- Unique key/index: `UX_SupplierReturnTerms_SupplierId_Version` on `(SupplierId, Version)`.
- CHECK: `CK_SupplierReturnTerms_Version_Positive`: `Version > 0`.
- CHECK: `CK_SupplierReturnTerms_ReturnWindowDays_NonNegative`: `ReturnWindowDays IS NULL OR ReturnWindowDays >= 0`.
- CHECK: `CK_SupplierReturnTerms_EffectivePeriod_Valid`: `EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`.
- CHECK: `CK_SupplierReturnTerms_AcceptedReasons_Json`: `AcceptedReasons IS NULL OR ISJSON(AcceptedReasons) = 1`.
- Retain the existing nullable code checks in §14: `CK_SupplierReturnTerms_TransportCostResponsibility_Code` and `CK_SupplierReturnTerms_CompensationMethod_Code`. Do not renumber either code family.
- Add a non-unique index on `(SupplierId, EffectiveFromUtc DESC)` to retrieve a supplier's effective-term history. The unique SupplierId/Version key does not replace this date-oriented access path.
- No unique filtered index on EffectiveToUtc can prevent arbitrary interval overlap. Reject overlapping intervals for a supplier transactionally under a serializable/appropriately locked supplier-term write boundary. Allocate the next Version under the same serialized boundary; a concurrent writer must not create duplicate or skipped version decisions.
- A term version becomes immutable once recorded. A correction or changed agreement creates a new version; close the previous effective interval through the controlled version-publication operation, without rewriting terms used by an already approved return. Preserve the historical version selected by each approved return.
- Missing terms do not block creation of a return request. Central verifies the applicable version and makes the approval decision; case-specific exceptions remain on the Central return decision as already approved in §2.
- No cross-database FK is created. The supplier FK is Central-local and uses NO ACTION. Actor GUID remains a correlation pending the approved actor-FK contract (§16.4).

### 17.3 Supplier batch closure and implementation boundary

The two mappings above close only the first Procurement mapping batch in TD-24 §14.39. The supplier master/terms columns, PKs, unique keys, local supplier FK, code CHECKs, effective-period rules, rowversion and delete behavior are now documented. The supplier-code exact-comparison policy is explicit and preserves the stored text. Supplier actor GUIDs are intentionally not converted into FKs because the current approved actor-FK contract does not authorize them.

This closure does not approve or implement the remaining Procurement batches, the full 226-table Central/Branch package, EF Core mappings, DbContext, DDL, migrations or deployment. Final whole-package parity review and explicit owner sign-off remain mandatory.
