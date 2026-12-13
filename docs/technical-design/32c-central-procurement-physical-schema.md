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

`CK_SupplierPayments_PaymentAmount_Positive` (`PaymentAmount > 0`) and `CK_SupplierPayments_PaymentStatus_Code` (`PaymentStatus IN (1,2,3,4,5)`) are required named CHECK constraints. ApprovedByUserId and ApprovedAtUtc are required from Approved onward; ExecutedByUserId and ExecutedAtUtc are required for Executed/Reversed. PaymentReference is unique in Central under the explicitly configured business-reference collation; do not normalize or rewrite the stored display value.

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
- CHECK `CK_SupplierPaymentAllocations_AllocatedAmount_Positive`: `AllocatedAmount > 0`.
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

### 10.3 `procurement.PurchaseOrderRevisions` — Central

Add nullable `CurrentRevisionNumber int` to PurchaseOrders; it remains NULL while the PO is Draft and becomes 1 in the same transaction that creates the initial approved revision. CHECK `CK_PurchaseOrders_CurrentRevisionNumber_Valid`: `CurrentRevisionNumber IS NULL OR CurrentRevisionNumber >= 1`. Create an append-only `PurchaseOrderRevisions` table with PurchaseOrderRevisionId uniqueidentifier Guid PK, PurchaseOrderId uniqueidentifier FK, RevisionNumber int NOT NULL, ChangedByUserId uniqueidentifier NOT NULL FK → auth.Users, ChangedAtUtc datetime2(3) NOT NULL, ChangeReason nvarchar(1000) NOT NULL, SnapshotPayload nvarchar(max) NOT NULL with ISJSON validation, ApprovedByUserId uniqueidentifier NOT NULL FK → auth.Users and ApprovedAtUtc datetime2(3) NOT NULL. Enforce unique (PurchaseOrderId, RevisionNumber) and CHECK `CK_PurchaseOrderRevisions_RevisionNumber_Positive`: `RevisionNumber >= 1`. Only approved revisions are stored; revision rows are immutable and never updated/deleted. Add a composite FK from PurchaseOrders (PurchaseOrderId, CurrentRevisionNumber) to PurchaseOrderRevisions (PurchaseOrderId, RevisionNumber) after both tables exist. The initial approval inserts revision 1 and sets CurrentRevisionNumber=1 atomically. Each approved amendment inserts the next revision and updates CurrentRevisionNumber in the same Central transaction under PurchaseOrders.RowVersion concurrency. A Draft PO has no current approved revision; historical approved snapshots are never overwritten.

The following column table is a structured restatement of the fields already specified above; it introduces no additional fields or lifecycle rules.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseOrderRevisionId | uniqueidentifier | No | PK; application-generated UUID v4 |
| PurchaseOrderId | uniqueidentifier | No | FK to procurement.PurchaseOrders |
| RevisionNumber | int | No | Positive approved revision number |
| ChangedByUserId | uniqueidentifier | No | FK to auth.Users; actor who submitted the approved revision |
| ChangedAtUtc | datetime2(3) | No | UTC revision timestamp |
| ChangeReason | nvarchar(1000) | No | Required reason for the approved revision |
| SnapshotPayload | nvarchar(max) | No | Immutable JSON object `{ "schemaVersion": 1, "purchaseOrder": { ... }, "lines": [ ... ] }`; business `RevisionNumber` is separate from payload schema version; max 1 MiB (1,048,576 bytes) |
| ApprovedByUserId | uniqueidentifier | No | FK to auth.Users; approving actor |
| ApprovedAtUtc | datetime2(3) | No | UTC approval timestamp |

**Keys and constraints**
- PK on PurchaseOrderRevisionId.
- Unique alternate key on (PurchaseOrderId, RevisionNumber), targeted by the PurchaseOrders current-revision composite FK.
- Central-local FKs from PurchaseOrderId to PurchaseOrders and from ChangedByUserId / ApprovedByUserId to auth.Users; all use ON DELETE NO ACTION.
- CHECK `CK_PurchaseOrderRevisions_RevisionNumber_Positive`: `RevisionNumber >= 1`.
- CHECK `CK_PurchaseOrderRevisions_SnapshotPayload_Json`: `ISJSON(SnapshotPayload, OBJECT) = 1`.
- CHECK `CK_PurchaseOrderRevisions_SnapshotPayload_Size`: `DATALENGTH(SnapshotPayload) <= 1048576`.
- The PurchaseOrders pointer remains nullable while Draft and, when populated, references an approved revision belonging to that same order. Revision rows are append-only and immutable.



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
- The Central synchronized receipt projection preserves `PurchaseReceiptLineId` as source identity/correlation; it must not create a cross-database FK to a Branch batch. Separately, TD-32L §§3.1/10.5 specify a Central-local composite FK from the Central `InventoryBatches` projection to the Central receipt-line copy. Its matching composite alternate key on the Central receipt copy and dependent filtered unique `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL` now preserve the one-to-zero-or-one projection cardinality; the unique scope is Branch/source-identity scoped.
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
| TermsPayload | nvarchar(max) | Yes | Optional JSON object `{ "schemaVersion": 1, "terms": { ... } }`; strict `supplier-product-terms/v1` application schema; max 16 KiB (32,768 bytes) |
| IsActive | bit | No | Current record |
| RowVersion | rowversion | No | Concurrency token |

Enforce `CK_SupplierProductTerms_EffectivePeriod_Valid` (`EffectiveToUtc IS NULL OR EffectiveToUtc > EffectiveFromUtc`), `CK_SupplierProductTerms_TermsPayload_Json` (`TermsPayload IS NULL OR ISJSON(TermsPayload, OBJECT)=1`) and `CK_SupplierProductTerms_TermsPayload_Size` (`TermsPayload IS NULL OR DATALENGTH(TermsPayload) <= 32768`). When present, TermsPayload must be a JSON object with integer `schemaVersion=1` and a `terms` object validated against the strict `supplier-product-terms/v1` Application schema. Unknown schema versions or properties are rejected; future versions require an explicitly supported validator. Preserve accepted payload bytes and never silently rewrite prior term versions. Keep supplier/product terms distinct from supplier-level return terms; preserve prior effective versions and never rewrite a term snapshot already used by an approved transaction. Add an index on (SupplierId, ProductId, EffectiveFromUtc).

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
| Central `procurement.PurchaseReceiptLines` projection | Composite `inventory.InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` FK | NO ACTION | Preserve source receipt provenance in the Central batch projection. The Central receipt copy's matching composite alternate key and dependent filtered unique index `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` are documented in TD-32C §18.6 and TD-32L §§3.1/10.5; uniqueness closure is recorded in TD-24 §14.32. |
| Branch-local `procurement.PurchaseReceiptLines` | Composite `inventory.InventoryBatches(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` FK | NO ACTION | Preserve the source receipt evidence for each created batch. |
| Branch-local `inventory.InventoryBatches` | Composite FK from Branch `SupplierReturnLines(InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` to `InventoryBatches(InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` | NO ACTION | Prove exact batch, original receipt line and product/unit identity; the batch's own receipt-line FK proves local receipt provenance. See §20.2. |
| Central `inventory.InventoryBatches` projection | Composite FK from Central `SupplierReturnLines(SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId)` to `InventoryBatches(SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` | NO ACTION | Prove same Branch, exact source batch, receipt line and product/unit using the Central-local unique alternate key; no Branch database FK. See §§3.1/20.2 of TD-32L. |
| `procurement.PurchaseReceipts` | `SupplierReturns.PurchaseReceiptId` (Branch source and Central synchronized copy) | NO ACTION | The return header must reference its original receipt in each database's local copy; this is two local FKs, never a cross-database FK. |

### 16.3 Branch-local and synchronized-copy rules

- `PurchaseRequestLines.PurchaseRequestId` references the local `PurchaseRequests` copy in Branch and independently in Central. Product and ProductUnit references are likewise local to each database where the corresponding catalogue rows exist.
- `PurchaseReceiptLines.PurchaseReceiptId` references the local `PurchaseReceipts` row. The receipt-to-lines FK is NO ACTION in Branch and in the Central synchronized copy.
- `SupplierInvoiceLines.SupplierInvoiceId` references the local `SupplierInvoices` row. The invoice-to-lines FK is NO ACTION in Branch and in the Central synchronized copy.
- `SupplierReturnLines.SupplierReturnId` and `SupplierReturnEvents.SupplierReturnId` reference the local `SupplierReturns` copy where the relationship is physically present. Their local FKs use NO ACTION.
- `SupplierReturns.PurchaseReceiptId` references the local `PurchaseReceipts` header in both Branch and Central using a NO ACTION FK. The Branch value is the original Branch-generated receipt GUID; the Central FK targets only the synchronized Central receipt copy with the same GUID.
- `SupplierReturnLines.PurchaseReceiptLineId` is retained as the original receipt-line GUID and is enforced together with `InventoryBatchId`, `ProductId` and `ProductUnitId` through the local composite FK to `inventory.InventoryBatches` in each database. The batch itself has the separate local composite FK to its `PurchaseReceiptLines` copy; there is no direct `SupplierReturnLines.PurchaseReceiptLineId` FK to `PurchaseReceiptLines`. The Central copy additionally includes `SourceBranchId` and references only the Central batch projection. See §20.2; no cross-database FK is created.
- Central receipt decisions retain the receipt GUID as a synchronized correlation unless a same-database FK is explicitly defined by the approved physical mapping. Do not infer a FK merely from a GUID column.

### 16.4 Non-FK GUIDs and unresolved actor references

The following remain GUID correlations/actor data, not new FKs under this audit: Branch `PurchaseReceipts.PurchaseOrderId`, `PurchaseOrderLineId` and `ExceptionalApprovalId`; Branch/source branch and employee identifiers unless an approved local employee projection FK is explicitly defined; Central decision actor IDs unless separately enumerated by the approved Identity actor-FK contract; supplier/branch/product references in synchronized records where the target is in the other database (except the explicitly local `SupplierReturnLines` Product/ProductUnit and batch-provenance FKs in §20.2); and all source IDs used only for synchronization. Do not add FKs to `auth.Users`, `org.Employees`, `org.Branches` or other modules based only on a column name or actor semantics. Any future actor FK must be added to the owning module's approved physical relationship matrix first.

### 16.5 Audit boundary

The matrix above covers the Procurement FKs that are explicitly defined by TD-17/TD-14/TD-32C and the linked Branch inventory provenance contract. It does not claim the global 226-entry row-by-row audit is complete. In particular, the exact existence and tuple of each local FK must still be reconciled against all module physical sources during final whole-package review. No EF mapping, DbContext, DDL or migration is authorized by this section.


## 17. Supplier master and return-terms physical mappings — 2026-12-04

This section closes the Supplier master/terms mapping batch identified in TD-24 §14.39A. TD-17 §§3.1 and 3.4 remain the logical source; TD-32C §2 remains authoritative for the owner-approved supplier lifecycle and return-term decisions. These are physical design contracts only, not DDL or implementation authorization.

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
| AcceptedReasons | nvarchar(max) | Yes | Optional JSON object `{ "schemaVersion": 1, "acceptedReasonCodes": [ ... ] }`; unique integer codes from TD-34 `SupplierReturnReason` (1–7); max 8 KiB (16,384 bytes) |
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
- CHECK: `CK_SupplierReturnTerms_AcceptedReasons_Json`: `AcceptedReasons IS NULL OR ISJSON(AcceptedReasons, OBJECT) = 1`.
- CHECK: `CK_SupplierReturnTerms_AcceptedReasons_Size`: `AcceptedReasons IS NULL OR DATALENGTH(AcceptedReasons) <= 16384`.
- When present, AcceptedReasons must be a JSON object with integer `schemaVersion=1` and an `acceptedReasonCodes` array containing unique integer values from TD-34 `SupplierReturnReason` (Damaged=1, Expired=2, IncorrectItem=3, ExcessQuantity=4, QualityIssue=5, Recall=6, Other=7). Application validation rejects malformed envelopes, duplicate/unknown codes and unsupported schema versions. Future versions require an explicitly supported validator.
- Retain the existing nullable code checks in §14: `CK_SupplierReturnTerms_TransportCostResponsibility_Code` and `CK_SupplierReturnTerms_CompensationMethod_Code`. Do not renumber either code family.
- Add a non-unique index on `(SupplierId, EffectiveFromUtc DESC)` to retrieve a supplier's effective-term history. The unique SupplierId/Version key does not replace this date-oriented access path.
- No unique filtered index on EffectiveToUtc can prevent arbitrary interval overlap. Reject overlapping intervals for a supplier transactionally under a serializable/appropriately locked supplier-term write boundary. Allocate the next Version under the same serialized boundary; a concurrent writer must not create duplicate or skipped version decisions.
- A term version becomes immutable once recorded. A correction or changed agreement creates a new version; close the previous effective interval through the controlled version-publication operation, without rewriting terms used by an already approved return. Preserve the historical version selected by each approved return.
- Missing terms do not block creation of a return request. Central verifies the applicable version and makes the approval decision; case-specific exceptions remain on the Central return decision as already approved in §2.
- No cross-database FK is created. The supplier FK is Central-local and uses NO ACTION. Actor GUID remains a correlation pending the approved actor-FK contract (§16.4).

### 17.3 Supplier batch closure and implementation boundary

The two mappings above close only the first Procurement mapping batch in TD-24 §14.39A. The supplier master/terms columns, PKs, unique keys, local supplier FK, code CHECKs, effective-period rules, rowversion and delete behavior are now documented. The supplier-code exact-comparison policy is explicit and preserves the stored text. Supplier actor GUIDs are intentionally not converted into FKs because the current approved actor-FK contract does not authorize them.

This closure does not approve or implement the remaining Procurement batches, the full 226-table Central/Branch package, EF Core mappings, DbContext, DDL, migrations or deployment. Final whole-package parity review and explicit owner sign-off remain mandatory.


## 18. Purchase requests, orders and receiving physical mappings — 2026-12-04

This section closes Procurement mapping batch 2 from TD-24 §14.39A. TD-17 §§4.1–6.3 remain the logical source; TD-32C §§3–4 remain authoritative for request, PO, exceptional receipt and excess-approval workflow. These mappings define physical shapes and local integrity only. They do not authorize EF Core, DbContexts, DDL, migrations or deployment.

### 18.1 `procurement.PurchaseRequests` — Branch authority; Central workflow copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestId | uniqueidentifier | No | PK; Branch-generated UUID v4, preserved in Central |
| SourceBranchId | uniqueidentifier | No | Branch identity; Central copy has local FK to org.Branches |
| RequestedByEmployeeId | uniqueidentifier | No | Branch employee GUID; correlation unless an approved local actor FK contract explicitly permits a local FK |
| SubmittedAtUtc | datetime2(3) | No | UTC submission time |
| RequestReason | nvarchar(500) | Yes | Optional request-level reason |
| RequestStatus | tinyint | No | Submitted=1; UnderReview=2; Approved=3; Rejected=4; ReturnedForCorrection=5 |
| ReceivedAtCentralUtc | datetime2(3) | Yes | Central copy only; UTC time Central accepted the synchronized request |
| RowVersion | rowversion | No | Local concurrency token in each database |

**Keys, indexes and constraints**

- PK: `PK_PurchaseRequests` on `PurchaseRequestId` in each database.
- Central copy: FK `SourceBranchId` → `org.Branches(BranchId)`, ON DELETE NO ACTION. Branch `SourceBranchId` is local branch context and has no FK to Central.
- CHECK: `CK_PurchaseRequests_RequestStatus_Code`: `RequestStatus IN (1,2,3,4,5)`, identically in Branch and Central.
- Central unique source identity: `UX_PurchaseRequests_SourceBranchId_PurchaseRequestId` on `(SourceBranchId, PurchaseRequestId)`. Add a query index on `(RequestStatus, SubmittedAtUtc)`; Branch adds `(RequestStatus, SubmittedAtUtc)` for its local queue.
- `PurchaseRequestLines` remain defined in §15.3 and are not duplicated. Add alternate key `AK_PurchaseRequestLines_Request_Line` on `(PurchaseRequestId, PurchaseRequestLineId)` in both Branch and Central to support same-request decision-line integrity.
- Branch commits the request header and all lines atomically before publishing its Outbox message. Central inserts/updates its workflow copy idempotently using the stable request GUID and durable Inbox/ProcessedOperations contract in TD-12. A duplicate delivery must not create a second request or reset a later Central workflow state.
- RequestedByEmployeeId is not promoted to an FK by inference; follow §16.4. All local FKs use NO ACTION.

### 18.2 `procurement.PurchaseRequestDecisions` — Central authority; append-only

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestDecisionId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseRequestId | uniqueidentifier | No | Central FK → PurchaseRequests |
| Decision | tinyint | No | Approve=1; Reject=2; ReturnForCorrection=3 |
| Reason | nvarchar(1000) | No | Required decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor GUID; no inferred actor FK |
| DecidedAtUtc | datetime2(3) | No | UTC decision time |
| RowVersion | rowversion | No | Concurrency token |

- PK: `PK_PurchaseRequestDecisions`; FK `FK_PurchaseRequestDecisions_PurchaseRequests_PurchaseRequestId` → `PurchaseRequests(PurchaseRequestId)`, ON DELETE NO ACTION.
- Alternate key `AK_PurchaseRequestDecisions_Request_Decision` on `(PurchaseRequestId, PurchaseRequestDecisionId)` supports the composite same-request FK from decision lines.
- CHECK: `CK_PurchaseRequestDecisions_Decision_Code`: `Decision IN (1,2,3)`.
- Index `IX_PurchaseRequestDecisions_Request_DecidedAtUtc` on `(PurchaseRequestId, DecidedAtUtc DESC)`.
- Decisions are append-only; a later correction/review creates another decision row. Do not overwrite or delete prior outcomes. Decision IDs remain stable through retries; transport deduplication and effect idempotency use TD-12 MessageId/OperationId/ProcessedOperations rather than an invented business-level retry counter.

### 18.3 `procurement.PurchaseRequestDecisionLines` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseRequestDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseRequestId | uniqueidentifier | No | Integrity helper; same request as decision and request line |
| PurchaseRequestDecisionId | uniqueidentifier | No | Central decision header |
| PurchaseRequestLineId | uniqueidentifier | No | Central copy of the source request line |
| ApprovedQuantity | decimal(18,3) | Yes | Required for Approve/Adjust; NULL for Reject |
| LineDecision | tinyint | No | Approve=1; Reject=2; Adjust=3 |
| Reason | nvarchar(500) | Yes | Optional line-level reason |
| RowVersion | rowversion | No | Concurrency token |

- PK: `PK_PurchaseRequestDecisionLines`.
- Composite FK `FK_PurchaseRequestDecisionLines_Decision_Request` on `(PurchaseRequestId, PurchaseRequestDecisionId)` → `PurchaseRequestDecisions(PurchaseRequestId, PurchaseRequestDecisionId)`, ON DELETE NO ACTION.
- Composite FK `FK_PurchaseRequestDecisionLines_RequestLine_Request` on `(PurchaseRequestId, PurchaseRequestLineId)` → Central `PurchaseRequestLines(PurchaseRequestId, PurchaseRequestLineId)`, ON DELETE NO ACTION. These two composite FKs prove that the decision header and referenced line belong to the same request; the helper column is intentional and not a second source of authority.
- Unique index `UX_PurchaseRequestDecisionLines_Decision_RequestLine` on `(PurchaseRequestDecisionId, PurchaseRequestLineId)`.
- CHECK: `CK_PurchaseRequestDecisionLines_LineDecision_Code`: `LineDecision IN (1,2,3)`.
- CHECK: `CK_PurchaseRequestDecisionLines_ApprovedQuantity_Valid`: `(LineDecision = 2 AND ApprovedQuantity IS NULL) OR (LineDecision IN (1,3) AND ApprovedQuantity IS NOT NULL AND ApprovedQuantity >= 0)`.
- A request decision may contain at most one outcome per request line. Approved quantities remain unit-compatible and are validated against the submitted quantity and approved workflow limits in the application transaction. All FKs use NO ACTION.

### 18.4 `procurement.PurchaseOrders` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseOrderId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseOrderNumber | nvarchar(40) | No | Centrally allocated business number |
| SupplierId | uniqueidentifier | No | Central FK → Suppliers |
| PurchaseRequestId | uniqueidentifier | Yes | Optional Central FK → PurchaseRequests |
| OrderDate | date | No | Business order date |
| ExpectedDeliveryDate | date | Yes | Expected delivery date |
| PurchaseOrderStatus | tinyint | No | Draft=1; Approved=2; PartiallyReceived=3; FullyReceived=4; Cancelled=5 |
| CurrentRevisionNumber | int | Yes | NULL while Draft; points to current approved revision |
| CurrencyCode | char(3) | No | JOD for first-release settlement; retain explicit currency |
| Subtotal | decimal(18,3) | No | Approved order subtotal snapshot |
| CreatedByUserId | uniqueidentifier | No | Central actor GUID; no inferred actor FK |
| CreatedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central actor GUID; no inferred actor FK |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| RowVersion | rowversion | No | Concurrency token |

**Keys, indexes and constraints**

- PK: `PK_PurchaseOrders`; unique index `UX_PurchaseOrders_PurchaseOrderNumber` on `PurchaseOrderNumber`.
- FK `SupplierId` → `Suppliers(SupplierId)` and optional FK `PurchaseRequestId` → `PurchaseRequests(PurchaseRequestId)`, both ON DELETE NO ACTION.
- Composite current-revision FK `FK_PurchaseOrders_CurrentRevision` on `(PurchaseOrderId, CurrentRevisionNumber)` → `PurchaseOrderRevisions(PurchaseOrderId, RevisionNumber)`, ON DELETE NO ACTION. The target unique alternate key is `(PurchaseOrderId, RevisionNumber)`, as defined in §10.3; no additional or renamed revision key is introduced. NULL CurrentRevisionNumber is valid only while Draft.
- CHECK: `CK_PurchaseOrders_PurchaseOrderStatus_Code`: `PurchaseOrderStatus IN (1,2,3,4,5)`.
- CHECK: `CK_PurchaseOrders_ApprovalActorTimestamp_Paired`: `(ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL)`.
- Indexes: `IX_PurchaseOrders_Supplier_Status_OrderDate` on `(SupplierId, PurchaseOrderStatus, OrderDate)`; `IX_PurchaseOrders_PurchaseRequestId` on `PurchaseRequestId`.
- `PurchaseOrderLines` remains defined in §15.8 and is not duplicated. The existing PO-line Product/ProductUnit composite FK and price/quantity snapshots remain authoritative.
- Supplier status is revalidated as Approved inside the same Central transaction that approves the PO. A UI/API pre-check is insufficient. Approval creates/points to the approved revision; the header and line snapshots are immutable after approval except through the controlled revision/amendment contract. Receipt progress is derived from cumulative approved receipt facts, not manually assigned.

### 18.5 `procurement.PurchaseReceipts` — Branch authority; Central synchronized copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptId | uniqueidentifier | No | PK; Branch-generated UUID v4, preserved in Central |
| PurchaseOrderId | uniqueidentifier | Yes | Central PO GUID; Branch correlation only |
| SupplierId | uniqueidentifier | No | Central supplier GUID; Branch correlation only |
| SourceBranchId | uniqueidentifier | No | Origin Branch identity |
| IsExceptionalReceipt | bit | No | Exceptional intent flag; see approval gate below |
| ExceptionalApprovalId | uniqueidentifier | Yes | Central decision GUID; Branch correlation, not a cross-database FK |
| ExceptionalReason | nvarchar(500) | Yes | Required for exceptional intent |
| CreatedAtUtc | datetime2(3) | No | UTC durable receipt-intent creation time |
| CreatedByEmployeeId | uniqueidentifier | No | Branch employee GUID who created the intent; no inferred actor FK |
| ReceivedAtUtc | datetime2(3) | Yes | UTC physical receipt time; NULL while the record is only a Draft intent |
| ReceivedByEmployeeId | uniqueidentifier | Yes | Branch employee GUID who records physical receipt; NULL while Draft; no inferred actor FK |
| ReceiptStatus | tinyint | No | Draft=1; Submitted=2; PartiallyApproved=3; Approved=4; Rejected=5 |
| SubmittedAtUtc | datetime2(3) | Yes | UTC submission time |
| RowVersion | rowversion | No | Local concurrency token in each database |

**Keys, indexes and constraints**

- PK: `PK_PurchaseReceipts` in Branch and Central; the Branch-generated PurchaseReceiptId is preserved in the Central synchronized copy.
- Central copy has local FK `SourceBranchId` → `org.Branches(BranchId)`, ON DELETE NO ACTION. Branch SourceBranchId is local context, not a Central FK.
- In Central, optional `PurchaseOrderId` → Central `PurchaseOrders(PurchaseOrderId)` and `SupplierId` → Central `Suppliers(SupplierId)`, ON DELETE NO ACTION. In Branch both are Central GUID correlations only.
- CHECK: `CK_PurchaseReceipts_ReceiptStatus_Code`: `ReceiptStatus IN (1,2,3,4,5)`, identically in Branch and Central.
- CHECK: `CK_PurchaseReceipts_ExceptionalReason_Required`: `IsExceptionalReceipt = 0 OR NULLIF(LTRIM(RTRIM(ExceptionalReason)), N'') IS NOT NULL`.
- CHECK: `CK_PurchaseReceipts_ExceptionApproval_BeforeSubmission`: `IsExceptionalReceipt = 0 OR ReceiptStatus = 1 OR ExceptionalApprovalId IS NOT NULL`. This permits a durable Draft intent to be created before Central approval, but prevents an exceptional receipt from being submitted/physically accepted until the Central approval ID is present.
- CHECK: `CK_PurchaseReceipts_ApprovalId_OnlyForExceptional`: `ExceptionalApprovalId IS NULL OR IsExceptionalReceipt = 1`.
- CHECK: `CK_PurchaseReceipts_PhysicalReceiptActorTimestamp_Paired`: `(ReceivedAtUtc IS NULL AND ReceivedByEmployeeId IS NULL) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL)`.
- CHECK: `CK_PurchaseReceipts_PhysicalReceipt_RequiredForSubmitted`: `ReceiptStatus IN (1,5) OR (ReceivedAtUtc IS NOT NULL AND ReceivedByEmployeeId IS NOT NULL)`.
- Indexes: `IX_PurchaseReceipts_SourceBranch_Status_ReceivedAtUtc` on `(SourceBranchId, ReceiptStatus, ReceivedAtUtc)`; `IX_PurchaseReceipts_PurchaseOrderId` on `PurchaseOrderId`.
- Exceptional workflow: Branch first persists a Draft receipt-intent header only, with stable GUID and an Outbox event. The intent records CreatedAtUtc/CreatedByEmployeeId; physical receipt time/employee and PurchaseReceiptLines are added only after approval is applied and goods are physically received. Central records an append-only ExceptionalReceipt decision against that stable receipt ID and sends an authenticated BranchCommand. Branch applies the approval idempotently, sets ExceptionalApprovalId, and only then permits transition to Submitted/physical acceptance. This refines TD-17 §6.1's shorthand “prior approval”: the prior approval is required before submission/acceptance, not before the durable Draft intent.
- Normal receipt submission requires an Approved PO and a current approved PO revision. Exceptional receipt intent is allowed without a PO only through the Central approval path. A stale PO revision cannot authorize new receiving.

### 18.6 `procurement.PurchaseReceiptLines` — Branch authority; Central synchronized copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptLineId | uniqueidentifier | No | PK; stable Branch GUID preserved in Central |
| PurchaseReceiptId | uniqueidentifier | No | Local FK → PurchaseReceipts |
| PurchaseOrderLineId | uniqueidentifier | Yes | Central PO line GUID; Branch correlation only |
| ProductId | uniqueidentifier | No | Local Product FK |
| ProductUnitId | uniqueidentifier | No | Composite local FK with ProductId → catalog.ProductUnits(ProductId, ProductUnitId) |
| OrderedQuantitySnapshot | decimal(18,3) | Yes | PO-line quantity snapshot when linked |
| ReceivedQuantity | decimal(18,3) | No | Positive physical quantity received |
| AcceptedQuantity | decimal(18,3) | No | Quantity approved for Branch inventory posting |
| ExcessQuantity | decimal(18,3) | No | Physical quantity above remaining ordered quantity, pending/approved separately |
| UnitCost | decimal(18,3) | No | Actual unit cost for this physical supplier batch |
| ExpiryDate | date | Yes | Required iff Product.RequiresExpiryTracking |
| RowVersion | rowversion | No | Local concurrency token in each database |

**Keys, indexes and constraints**

- PK: `PK_PurchaseReceiptLines` in Branch and Central; each Central copy preserves the source line GUID.
- Local FK `PurchaseReceiptId` → `PurchaseReceipts(PurchaseReceiptId)`, ON DELETE NO ACTION, in both databases.
- Product FK and composite Product/ProductUnit FK are local in both databases and use NO ACTION.
- Branch optional `PurchaseOrderLineId` is a Central GUID correlation only. Central copy may enforce optional local FK to `PurchaseOrderLines(PurchaseOrderLineId)`, ON DELETE NO ACTION.
- Alternate key `AK_PurchaseReceiptLines_Line_Product_Unit` on `(PurchaseReceiptLineId, ProductId, ProductUnitId)` in both databases. Add alternate key `AK_PurchaseReceiptLines_Receipt_Line` on `(PurchaseReceiptId, PurchaseReceiptLineId)` in both databases; the latter is used by Central decision-line integrity.
- CHECK: `CK_PurchaseReceiptLines_ReceivedQuantity_Positive`: `ReceivedQuantity > 0`.
- CHECK: `CK_PurchaseReceiptLines_AcceptedQuantity_NonNegative`: `AcceptedQuantity >= 0`.
- CHECK: `CK_PurchaseReceiptLines_AcceptedQuantity_NotAboveReceived`: `AcceptedQuantity <= ReceivedQuantity`.
- CHECK: `CK_PurchaseReceiptLines_ExcessQuantity_NonNegative`: `ExcessQuantity >= 0`.
- CHECK: `CK_PurchaseReceiptLines_UnitCost_NonNegative`: `UnitCost >= 0`.
- Indexes: `IX_PurchaseReceiptLines_Receipt_Product_Unit` on `(PurchaseReceiptId, ProductId, ProductUnitId)`; `IX_PurchaseReceiptLines_PurchaseOrderLineId` on `PurchaseOrderLineId`.
- One receipt line is one physical supplier batch and may produce at most one Branch InventoryBatch. Preserve the existing Branch filtered unique index on `InventoryBatches(SourcePurchaseReceiptLineId)` where not null and the Branch composite FK to the receipt-line alternate key. Do not add a reverse InventoryBatchId column.
- The Central receipt copy now has the matching composite alternate keys required by TD-32L's Central-local InventoryBatch FK. The owner-approved Central filtered unique index `UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine` on `(SourceBranchId, SourcePurchaseReceiptLineId)` WHERE `SourcePurchaseReceiptLineId IS NOT NULL` is specified in TD-32L §3.1/§10.5 and closes the dependent one-to-zero-or-one cardinality item recorded in TD-24 §14.32.
- `ExcessQuantity` is a physical fact, not automatically sellable. Central approves an exact excess quantity per line; Branch applies the authenticated command and updates accepted quantity plus InventoryBatch and InventoryMovement in one local transaction. The approval command's stable OperationId is recorded through TD-12 ProcessedOperations. A duplicate command/re-delivery returns the recorded outcome and cannot post a second batch or movement.
- Quantity above the PO's remaining ordered amount is calculated transactionally across prior accepted receipts for the PO line. A row-local CHECK cannot enforce that cumulative cap. Expiry validation uses the Product.RequiresExpiryTracking policy at the Branch application boundary.

### 18.7 `procurement.PurchaseReceiptDecisions` — Central authority; append-only

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptDecisionId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseReceiptId | uniqueidentifier | No | Central receipt-copy GUID |
| Decision | tinyint | No | Approve=1; Reject=2; ReturnForCorrection=3 |
| DecisionType | tinyint | No | ExceptionalReceipt=1; ExcessQuantity=2; ReceivingDifference=3 |
| Reason | nvarchar(1000) | No | Required Central decision reason |
| DecidedByUserId | uniqueidentifier | No | Central actor GUID; no inferred actor FK |
| DecidedAtUtc | datetime2(3) | No | UTC |
| RowVersion | rowversion | No | Concurrency token |

- PK: `PK_PurchaseReceiptDecisions`; FK `PurchaseReceiptId` → Central `PurchaseReceipts(PurchaseReceiptId)`, ON DELETE NO ACTION.
- Alternate key `AK_PurchaseReceiptDecisions_Receipt_Decision` on `(PurchaseReceiptId, PurchaseReceiptDecisionId)`.
- CHECK: `CK_PurchaseReceiptDecisions_Decision_Code`: `Decision IN (1,2,3)`.
- CHECK: `CK_PurchaseReceiptDecisions_DecisionType_Code`: `DecisionType IN (1,2,3)`.
- Index `IX_PurchaseReceiptDecisions_Receipt_DecidedAtUtc` on `(PurchaseReceiptId, DecidedAtUtc DESC)`.
- Decision records are append-only. Exceptional approvals and excess approvals are separate decision records and do not rewrite physical receipt facts.

### 18.8 `procurement.PurchaseReceiptDecisionLines` — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| PurchaseReceiptDecisionLineId | uniqueidentifier | No | PK; UUID v4 |
| PurchaseReceiptId | uniqueidentifier | No | Integrity helper; same receipt as decision header and receipt line |
| PurchaseReceiptDecisionId | uniqueidentifier | No | Central decision header |
| PurchaseReceiptLineId | uniqueidentifier | No | Central synchronized receipt-line GUID |
| ApprovedExcessQuantity | decimal(18,3) | No | Exact excess quantity approved; zero for a rejected line |
| Decision | tinyint | No | Approve=1; Reject=2 |
| Reason | nvarchar(500) | Yes | Optional line-level reason |
| RowVersion | rowversion | No | Concurrency token |

- PK: `PK_PurchaseReceiptDecisionLines`.
- Composite FK `FK_PurchaseReceiptDecisionLines_Decision_Receipt` on `(PurchaseReceiptId, PurchaseReceiptDecisionId)` → `PurchaseReceiptDecisions(PurchaseReceiptId, PurchaseReceiptDecisionId)`, ON DELETE NO ACTION.
- Composite FK `FK_PurchaseReceiptDecisionLines_ReceiptLine_Receipt` on `(PurchaseReceiptId, PurchaseReceiptLineId)` → Central `PurchaseReceiptLines(PurchaseReceiptId, PurchaseReceiptLineId)`, ON DELETE NO ACTION. These composite FKs prove the decision and line belong to the same receipt.
- Unique index `UX_PurchaseReceiptDecisionLines_Decision_ReceiptLine` on `(PurchaseReceiptDecisionId, PurchaseReceiptLineId)`.
- CHECK: `CK_PurchaseReceiptDecisionLines_Decision_Code`: `Decision IN (1,2)`.
- CHECK: `CK_PurchaseReceiptDecisionLines_ApprovedExcessQuantity_NonNegative`: `ApprovedExcessQuantity >= 0`.
- CHECK: `CK_PurchaseReceiptDecisionLines_RejectedQuantity_Zero`: `Decision <> 2 OR ApprovedExcessQuantity = 0`.
- Central validates that approved excess does not exceed the currently pending excess for that receipt line inside the serialized decision transaction. Branch revalidates the command against its current receipt-line version and applies the stock effect atomically with ProcessedOperations; Central never writes Branch inventory.

### 18.9 Procurement request/order/receiving FK and delete-behavior reconciliation

All local FKs introduced or extended by §18 use SQL Server `ON DELETE NO ACTION` and require explicit EF Core `DeleteBehavior.NoAction`; optionality does not change the delete action. This extends §16 without creating any cross-database FK.

| Principal | Dependent / FK | Database | Delete action |
|---|---|---|---|
| `org.Branches` | `PurchaseRequests.SourceBranchId` | Central | NO ACTION |
| `org.Branches` | `PurchaseReceipts.SourceBranchId` | Central | NO ACTION |
| `procurement.PurchaseRequests` | `PurchaseRequestLines.PurchaseRequestId` | Branch and Central | NO ACTION |
| `procurement.PurchaseRequests` | `PurchaseRequestDecisions.PurchaseRequestId` | Central | NO ACTION |
| `procurement.PurchaseRequestDecisions` | `PurchaseRequestDecisionLines(PurchaseRequestId, PurchaseRequestDecisionId)` | Central | NO ACTION |
| `procurement.PurchaseRequestLines` | `PurchaseRequestDecisionLines(PurchaseRequestId, PurchaseRequestLineId)` | Central | NO ACTION |
| `procurement.Suppliers` | `PurchaseOrders.SupplierId`; Central `PurchaseReceipts.SupplierId` | Central | NO ACTION |
| `procurement.PurchaseRequests` | Optional `PurchaseOrders.PurchaseRequestId` | Central | NO ACTION |
| `procurement.PurchaseOrderRevisions` | `PurchaseOrders(PurchaseOrderId, CurrentRevisionNumber)` | Central | NO ACTION |
| `procurement.PurchaseOrders` | Central `PurchaseReceipts.PurchaseOrderId`; `PurchaseOrderLines.PurchaseOrderId` | Central | NO ACTION |
| `procurement.PurchaseReceipts` | `PurchaseReceiptLines.PurchaseReceiptId` | Branch and Central | NO ACTION |
| `catalog.Products` / `catalog.ProductUnits` | Product and composite ProductUnit FKs from `PurchaseReceiptLines` | Branch and Central | NO ACTION |
| Central `procurement.PurchaseOrderLines` | Optional Central `PurchaseReceiptLines.PurchaseOrderLineId` | Central | NO ACTION |
| Central `procurement.PurchaseReceipts` | `PurchaseReceiptDecisions.PurchaseReceiptId` | Central | NO ACTION |
| Central `procurement.PurchaseReceiptDecisions` | `PurchaseReceiptDecisionLines(PurchaseReceiptId, PurchaseReceiptDecisionId)` | Central | NO ACTION |
| Central `procurement.PurchaseReceiptLines` | `PurchaseReceiptDecisionLines(PurchaseReceiptId, PurchaseReceiptLineId)` | Central | NO ACTION |

Branch PurchaseOrderId, SupplierId, PurchaseOrderLineId and ExceptionalApprovalId remain Central GUID correlations without Branch FKs. Actor GUIDs remain non-FKs under §16.4. Central synchronized copies use only Central-local FKs. No FK crosses the Central/Branch database boundary.

### 18.10 Batch 2 closure and implementation boundary

The eight missing table shapes in batch 2 are now documented with their Central/Branch authority, complete columns, primary/alternate keys, local FK tuples, indexes, existing numeric CHECK contracts, quantity predicates, rowversion, delete actions and transaction/idempotency boundaries. Existing `PurchaseRequestLines` (§15.3) and `PurchaseOrderLines` (§15.8) were reused and extended only with the exact alternate keys required for decision integrity; their column definitions were not duplicated.

The dependent Central InventoryBatches filtered-unique index/cardinality item is resolved in TD-24 §14.32. The global 226-table row-by-row physical audit plus final Central/Branch package sign-off remain open. No EF Core mapping, DbContext, DDL, migration or deployment is authorized by this section.


## 19. Supplier invoice registration and strict three-way match — 2026-12-04

### 19.1 procurement.SupplierInvoices — Branch origin; Central approval copy

Branch registers supplier invoice evidence; Central owns matching, discrepancy resolution and approval. The same invoice and line GUIDs are preserved in the Central projection.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceId | uniqueidentifier | No | PK; stable Branch/Central identity |
| SupplierId | uniqueidentifier | No | Supplier GUID; local FK to Central supplier on Central copy; Branch-side GUID is a correlation |
| SourceBranchId | uniqueidentifier | No | Branch identity; Central-local FK to org.Branches |
| SupplierInvoiceNumber | nvarchar(80) | No | Original supplier reference, preserved exactly |
| NormalizedSupplierInvoiceNumber | nvarchar(80) | No | Trim surrounding whitespace only; comparison collation Latin1_General_100_CI_AS |
| InvoiceDate | date | No | Supplier invoice date |
| CurrencyCode | char(3) | No | Currency; must agree with PO currency |
| Subtotal | decimal(18,3) | No | Invoice subtotal snapshot; non-negative |
| TotalAmount | decimal(18,3) | No | Invoice total snapshot; positive |
| InvoiceStatus | tinyint | No | Registered=1, Matching=2, Discrepancy=3, Approved=4, Rejected=5 |
| RegisteredByEmployeeId | uniqueidentifier | No | Branch actor GUID; no cross-site FK |
| RegisteredAtUtc | datetime2(3) | No | UTC registration instant |
| ApprovedByUserId | uniqueidentifier | Yes | Central actor GUID; required when Approved |
| ApprovedAtUtc | datetime2(3) | Yes | UTC; required when Approved |
| RowVersion | rowversion | No | Concurrency token |

- PK PK_SupplierInvoices; alternate key (SupplierInvoiceId, SupplierId); unique (SupplierId, NormalizedSupplierInvoiceNumber) using the declared column collation. Central copy is authoritative for global duplicate prevention.
- Branch invoice lines are stored in SupplierInvoiceLines (§15.4); Central preserves the same IDs and enforces local composite ProductUnit references.
- CHECK InvoiceStatus IN (1,2,3,4,5); Subtotal >= 0; TotalAmount > 0; Approved status requires both approval actor and timestamp; non-approved statuses require both NULL.
- Branch source records and Central projections are immutable in identity and supplier invoice number. Status/approval fields are Central-owned; Branch cannot set Approved.

### 19.2 procurement.SupplierInvoiceMatchLines — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceMatchLineId | uniqueidentifier | No | PK; UUID v4 |
| SupplierInvoiceId | uniqueidentifier | No | Integrity helper; same invoice as invoice line |
| SupplierInvoiceLineId | uniqueidentifier | No | Central SupplierInvoiceLines GUID |
| PurchaseOrderId | uniqueidentifier | No | Integrity helper; same PO as PO line |
| PurchaseOrderLineId | uniqueidentifier | No | Central approved PurchaseOrderLines GUID |
| PurchaseReceiptId | uniqueidentifier | No | Integrity helper; same receipt as receipt line |
| PurchaseReceiptLineId | uniqueidentifier | No | Central synchronized actual receipt-line GUID |
| MatchedQuantity | decimal(18,3) | No | Positive allocated quantity |
| MatchedUnitPrice | decimal(18,3) | No | Compared unit price; non-negative |
| MatchStatus | tinyint | No | Matched=1, QuantityMismatch=2, PriceMismatch=3, OtherMismatch=4 |
| CreatedAtUtc | datetime2(3) | No | Central UTC match creation |
| CreatedByUserId | uniqueidentifier | No | Central matching actor GUID |
| RowVersion | rowversion | No | Concurrency token |

- Composite FKs enforce same-parent membership: (SupplierInvoiceId, SupplierInvoiceLineId) to invoice lines; (PurchaseOrderId, PurchaseOrderLineId) to PO lines; (PurchaseReceiptId, PurchaseReceiptLineId) to receipt lines. Every FK is Central-local, ON DELETE NO ACTION.
- Candidate alternate keys required on principals: (SupplierInvoiceId, SupplierInvoiceLineId), (PurchaseOrderId, PurchaseOrderLineId), (PurchaseReceiptId, PurchaseReceiptLineId).
- CHECK MatchedQuantity > 0, MatchedUnitPrice >= 0, and MatchStatus IN (1,2,3,4).
- Unique (SupplierInvoiceLineId, PurchaseReceiptLineId, PurchaseOrderLineId) prevents duplicate allocation of the same tuple. Indexes support invoice review and receipt/PO traceability.
- One invoice line may split across multiple receipt lines; aggregate matched quantity cannot exceed invoiced quantity, received quantity, or remaining approved PO line quantity. These aggregate caps are serialized in a Central transaction under invoice/PO/receipt row-version concurrency.
- A match row must represent a real receipt line and an approved PO line. A receipt whose PurchaseOrderLineId is NULL (exceptional receiving) is ineligible and cannot be attached to a match line.
- Invoice/PO/receipt currency must agree. Price tolerance is not implicit: any difference is a discrepancy and requires explicit Central resolution before approval.

### 19.3 procurement.SupplierInvoiceDiscrepancies — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierInvoiceDiscrepancyId | uniqueidentifier | No | PK; UUID v4 |
| SupplierInvoiceId | uniqueidentifier | No | Central invoice GUID |
| SupplierInvoiceLineId | uniqueidentifier | Yes | Optional invoice-line GUID; NULL for header-level discrepancy |
| DiscrepancyType | tinyint | No | Quantity=1, Price=2, MissingReceipt=3, Other=4 |
| ExpectedValue | nvarchar(300) | Yes | Expected-value snapshot |
| ActualValue | nvarchar(300) | Yes | Actual-value snapshot |
| Description | nvarchar(1000) | No | Required explanation |
| ResolutionStatus | tinyint | No | Open=1, AcceptedByCentral=2, Rejected=3, Resolved=4 |
| ResolvedByUserId | uniqueidentifier | Yes | Central actor GUID |
| ResolvedAtUtc | datetime2(3) | Yes | UTC resolution instant |
| ResolutionReason | nvarchar(1000) | Yes | Required for terminal resolution |
| CreatedAtUtc | datetime2(3) | No | UTC creation instant |
| RowVersion | rowversion | No | Concurrency token |

- Composite FK (SupplierInvoiceId, SupplierInvoiceLineId) to Central SupplierInvoiceLines candidate key; a separate invoice-header FK applies to all rows. Both are Central-local, ON DELETE NO ACTION. NULL line ID denotes a header-level discrepancy.
- CHECK DiscrepancyType IN (1,2,3,4) and ResolutionStatus IN (1,2,3,4).
- Resolution actor/time/reason are all NULL while Open and all required once status is AcceptedByCentral, Rejected or Resolved.
- Index (SupplierInvoiceId, ResolutionStatus, CreatedAtUtc) and filtered index on open discrepancies.
- Invoice approval is blocked while any discrepancy remains Open. Resolving a discrepancy does not create a match or waive the PO-backed physical receipt requirement.

### 19.4 Strict three-way matching and exceptional receiving boundary

Owner-approved rule: approval requires an invoice line matched to an approved PO line and an actual received PurchaseReceiptLine (Invoice + PO + Receipt). One invoice line may be allocated across multiple receipt lines, subject to aggregate quantity caps and no duplicate tuple allocations.

A receipt line with no PurchaseOrderLineId is an exceptional receipt and is never eligible for three-way matching, even if Central approved the exceptional receipt. If a supplier invoice includes such goods, Central records a discrepancy (MissingReceipt or Other as factually appropriate); it cannot convert the exceptional receipt into a PO-backed receipt or create a three-way match. Supplier payment approval remains blocked until every invoice line has valid PO/receipt coverage and every discrepancy is terminally resolved under the approved policy.

No tolerance is silently assumed for price, quantity, tax or rounding. Invoice total, line totals and currency reconciliation use TD-31's approved rounding policy; any variance outside exact approved values is surfaced as a discrepancy. Match creation, discrepancy resolution and invoice approval are Central-only; Branch-originated invoice/receipt facts synchronize through TD-12 durable messaging and replay-safe OperationIds.

### 19.5 Batch 3 delete behavior and closure boundary

All FKs in §19 are Central-local and ON DELETE NO ACTION; EF Core must use DeleteBehavior.NoAction. Branch-to-Central identifiers remain correlation GUIDs, never cross-database FKs. At the time batch 3 was documented, supplier-return mappings and the dependent Central InventoryBatches filtered-unique index remained open. Supplier-return mappings were subsequently completed and owner-approved in §20, and the dependent index was approved and reconciled in TD-24 §14.32 / TD-32L §10.5. The global 226-table Central/Branch physical parity gate remains open. No EF Core mapping, DbContext, DDL or migration is authorized by this batch.


### 19.6 Named row-local CHECK constraints and receipt-to-PO identity

The following named CHECK constraints are required in the Central authority/projection and, for invoice source fields, in the Branch-originating invoice table as applicable:

- CK_SupplierInvoices_InvoiceStatus_Code: InvoiceStatus IN (1,2,3,4,5).
- CK_SupplierInvoices_Subtotal_NonNegative: Subtotal >= 0.
- CK_SupplierInvoices_TotalAmount_Positive: TotalAmount > 0.
- CK_SupplierInvoices_ApprovalActorTimestamp_Paired: (ApprovedByUserId IS NULL AND ApprovedAtUtc IS NULL) OR (ApprovedByUserId IS NOT NULL AND ApprovedAtUtc IS NOT NULL).
- CK_SupplierInvoiceMatchLines_MatchedQuantity_Positive: MatchedQuantity > 0.
- CK_SupplierInvoiceMatchLines_MatchedUnitPrice_NonNegative: MatchedUnitPrice >= 0.
- CK_SupplierInvoiceMatchLines_MatchStatus_Code: MatchStatus IN (1,2,3,4).
- CK_SupplierInvoiceDiscrepancies_DiscrepancyType_Code: DiscrepancyType IN (1,2,3,4).
- CK_SupplierInvoiceDiscrepancies_ResolutionStatus_Code: ResolutionStatus IN (1,2,3,4).
- CK_SupplierInvoiceDiscrepancies_ResolutionFields_Paired: (ResolutionStatus = 1 AND ResolvedByUserId IS NULL AND ResolvedAtUtc IS NULL AND ResolutionReason IS NULL) OR (ResolutionStatus IN (2,3,4) AND ResolvedByUserId IS NOT NULL AND ResolvedAtUtc IS NOT NULL AND NULLIF(LTRIM(RTRIM(ResolutionReason)), N'') IS NOT NULL).

In addition to the same-parent FKs in §19.2, enforce exact receipt/PO line identity with a composite FK from SupplierInvoiceMatchLines (PurchaseReceiptLineId, PurchaseOrderLineId) to Central PurchaseReceiptLines (PurchaseReceiptLineId, PurchaseOrderLineId). The referenced tuple must be an alternate key on the Central receipt-line projection. Because exceptional receipt lines have NULL PurchaseOrderLineId, SQL composite-FK null semantics alone are insufficient: add a row-local CHECK CK_SupplierInvoiceMatchLines_POReceiptLine_Required: PurchaseOrderLineId IS NOT NULL, and the FK then proves that the chosen PO line is the PO line recorded on that exact receipt line. Also retain the FK from (PurchaseOrderId, PurchaseOrderLineId) to PurchaseOrderLines so the referenced PO line belongs to the stated order. All these constraints are Central-local and ON DELETE NO ACTION.


## 20. Procurement batch 4 — supplier returns and compensation physical mapping — 2026-12-04

This section maps the four TD-17 §8 tables. All PKs are uniqueidentifier GUIDs. Branch is authoritative for return request origin, quantity reservation, preparation and physical handover. Central owns supplier approval, supplier communication and settlement. Branch-originated SupplierReturnId, SupplierReturnLineId and SupplierReturnEventId are preserved unchanged in Central copies; these are synchronized copies, not cross-database FKs.

### 20.1 procurement.SupplierReturns — Branch origin; Central synchronized workflow copy

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnId | uniqueidentifier | No | PK; stable Branch/Central source GUID |
| SupplierId | uniqueidentifier | No | Central supplier GUID; local FK in Central, Branch correlation/projection reference |
| SourceBranchId | uniqueidentifier | No | Branch identity; local FK to org.Branches in Central |
| PurchaseReceiptId | uniqueidentifier | No | Original receipt GUID; local FK to Central PurchaseReceipts in Central |
| ReturnStatus | tinyint | No | Requested=1, UnderReview=2, Approved=3, Rejected=4, Prepared=5, HandedOver=6, Settled=7, Closed=8 |
| RequestedByEmployeeId | uniqueidentifier | No | Branch actor GUID; local employee FK only where approved employee projection exists |
| RequestedAtUtc | datetime2(3) | No | UTC |
| ApprovedByUserId | uniqueidentifier | Yes | Central actor GUID; no inferred actor FK |
| ApprovedAtUtc | datetime2(3) | Yes | UTC |
| CentralSupplierAgreementReference | nvarchar(200) | Yes | Supplier approval/communication reference |
| RowVersion | rowversion | No | Mutable workflow/concurrency token |

- PK PK_SupplierReturns; alternate key AK_SupplierReturns_Return_Branch on (SupplierReturnId, SourceBranchId) in both databases.
- `PurchaseReceiptId` is the original Branch-generated `PurchaseReceipts.PurchaseReceiptId`, preserved unchanged in Central. Branch enforces a local NO ACTION FK to its own `PurchaseReceipts`; Central enforces a separate local NO ACTION FK to its synchronized `PurchaseReceipts` copy. The Branch FK is valid because both source rows are Branch-owned execution/workflow facts; it is not a cross-database relationship. `SupplierId` remains a Central-owned supplier GUID correlation in Branch. Central uses local NO ACTION FKs to Suppliers, Branches and PurchaseReceipts.
- CHECK CK_SupplierReturns_ReturnStatus_Code: ReturnStatus IN (1,2,3,4,5,6,7,8), same definition in Branch and Central.
- Index (SourceBranchId, ReturnStatus, RequestedAtUtc) and (PurchaseReceiptId, SourceBranchId).
- The Central synchronized copy preserves source identity and advances only by newer source version; Central decision fields are owned by the Central workflow.

### 20.2 procurement.SupplierReturnLines — Branch origin; Central synchronized copy

Both copies contain the common business/source fields below. SourceBranchId is an additional required integrity column on the Central synchronized copy; it is not duplicated on the single-Branch source row. The Branch and Central batch FK targets differ because the Central inventory batch has a Central-generated projection PK.

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnLineId | uniqueidentifier | No | PK; stable Branch/Central source GUID |
| SupplierReturnId | uniqueidentifier | No | Local FK to SupplierReturns |
| SourceBranchId | uniqueidentifier | No | Central projection only; same-Branch composite integrity |
| InventoryBatchId | uniqueidentifier | No | Branch batch GUID; Branch local key / Central source identity correlation |
| PurchaseReceiptLineId | uniqueidentifier | No | Exact original receipt-line GUID |
| ProductId | uniqueidentifier | No | Product GUID |
| ProductUnitId | uniqueidentifier | No | Product inventory base-unit GUID |
| ReturnQuantity | decimal(18,3) | No | Positive quantity in inventory base unit |
| UnitCostSnapshot | decimal(18,3) | No | Original InventoryBatch.UnitCost snapshot |
| ReturnReason | tinyint | No | Existing stable TD-34 values |
| ReturnReasonDetails | nvarchar(500) | Yes | Required only for Other=7 |
| RowVersion | rowversion | No | Branch mutable line; Central projection token |

Branch keys and constraints:
- PK PK_SupplierReturnLines; FK SupplierReturnId → local SupplierReturns, ON DELETE NO ACTION.
- Add alternate key AK_InventoryBatches_Batch_Receipt_Product_Unit to Branch inventory.InventoryBatches on (InventoryBatchId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId).
- Composite FK FK_SupplierReturnLines_Batch_Receipt_Product_Unit from (InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) to that Branch InventoryBatches alternate key, ON DELETE NO ACTION. This proves the selected batch originated from the exact receipt line and that product/unit match; the existing InventoryBatches composite FK then proves that receipt line exists locally.
- Branch FK SupplierReturnId → local SupplierReturns, ON DELETE NO ACTION. Add composite local FK `FK_BranchSupplierReturnLines_ProductUnit` from (ProductId, ProductUnitId) to the Branch ProductUnits alternate key.
- CHECK CK_SupplierReturnLines_ReturnQuantity_Positive: ReturnQuantity > 0.
- CHECK CK_SupplierReturnLines_UnitCostSnapshot_NonNegative: UnitCostSnapshot >= 0.
- Retain CK_SupplierReturnLines_ReturnReason_Code and CK_SupplierReturnLines_ReturnReasonDetails_RequiredForOther exactly as TD-32C §14. SQL Server 2025 positive/negative evidence for all four SupplierReturnLines row-local CHECKs in both Branch and Central, including enabled/trusted metadata, is recorded in `SupplierReturnRowLocalChecksContractTests`.
- Index (InventoryBatchId, SupplierReturnId) for active-return aggregation; index (SupplierReturnId, PurchaseReceiptLineId). No cross-database FK is created. SQL Server 2025 positive/negative contract evidence for the Branch and Central composite provenance FKs, ProductUnit FKs, referenced key/index metadata and NO ACTION behavior is recorded in `CentralSupplierReturnBatchProvenanceFkTests`.

Central projection keys and constraints:
- Preserve source SupplierReturnLineId as the Central copy PK and InventoryBatchId as the source Branch batch GUID.
- Add alternate key to Central inventory.InventoryBatches on (SourceBranchId, SourceRecordId, SourcePurchaseReceiptLineId, ProductId, ProductUnitId), backed by unfiltered unique index `UX_InventoryBatches_SourceReceiptProvenance` declared in TD-32L §3.1. SourceRecordId is the source Branch InventoryBatchId; the existing (SourceBranchId, SourceRecordId) key remains unique.
- Composite FK FK_SupplierReturnLines_CentralBatch_Receipt_Product_Unit from (SourceBranchId, InventoryBatchId, PurchaseReceiptLineId, ProductId, ProductUnitId) to the Central InventoryBatches alternate key above, ON DELETE NO ACTION. This is Central-local and proves same Branch, exact source batch, original receipt line and product/unit. It does not reference Branch tables.
- Composite FK (SupplierReturnId, SourceBranchId) → Central SupplierReturns(SupplierReturnId, SourceBranchId), ON DELETE NO ACTION; add composite local FK `FK_CentralSupplierReturnLines_ProductUnit` from (ProductId, ProductUnitId) to the Central ProductUnits alternate key.
- Apply the same positive quantity, non-negative cost and reason/detail CHECK definitions in Central. The Central copy is read-only for Branch-owned quantity and handover facts.

### 20.3 procurement.SupplierReturnEvents — Branch facts; Central synchronized history

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnEventId | uniqueidentifier | No | PK; stable Branch/Central source GUID |
| SupplierReturnId | uniqueidentifier | No | Local FK to SupplierReturns |
| EventType | tinyint | No | Prepared=1, HandedOver=2, SupplierResponse=3, Completed=4 |
| ActorEmployeeId | uniqueidentifier | No | Branch employee GUID |
| OccurredAtUtc | datetime2(3) | No | UTC event time |
| Notes | nvarchar(1000) | Yes | Event notes |
| DocumentReference | nvarchar(500) | Yes | Protected document/object reference |
| RowVersion | rowversion | No | Source/projection concurrency token |

- PK PK_SupplierReturnEvents; local FK SupplierReturnId → SupplierReturns, ON DELETE NO ACTION.
- CHECK CK_SupplierReturnEvents_EventType_Code: EventType IN (1,2,3,4).
- Index (SupplierReturnId, OccurredAtUtc); append-only events, stable event GUIDs and TD-12 Inbox/ProcessedOperations replay protection.
- Central stores the same event GUID and source facts in its synchronized history copy. No Branch employee FK is inferred in Central beyond the approved actor mapping.

### 20.4 procurement.SupplierReturnSettlements — Central authority

| Column | SQL Server type | Null | Rule |
|---|---|---:|---|
| SupplierReturnSettlementId | uniqueidentifier | No | PK; UUID v4 |
| SupplierReturnId | uniqueidentifier | No | FK → Central SupplierReturns |
| CompensationMethod | tinyint | No | Refund=1, Replacement=2, CreditNote=3, AgreedPerCase=4 |
| SettlementAmount | decimal(18,3) | Yes | Method-dependent JOD amount |
| SupplierReference | nvarchar(150) | Yes | Supplier refund/credit/replacement reference; preserve accepted text |
| SettledAtUtc | datetime2(3) | Yes | UTC confirmation time |
| ConfirmedByUserId | uniqueidentifier | Yes | Central actor GUID; no inferred actor FK |
| SettlementStatus | tinyint | No | Pending=1, Confirmed=2, Failed=3 |
| RowVersion | rowversion | No | Mutable settlement/concurrency token |

- PK PK_SupplierReturnSettlements; FK SupplierReturnId → Central SupplierReturns, ON DELETE NO ACTION.
- CHECK CK_SupplierReturnSettlements_CompensationMethod_Code: CompensationMethod IN (1,2,3,4).
- CHECK CK_SupplierReturnSettlements_SettlementStatus_Code: SettlementStatus IN (1,2,3).
- CHECK CK_SupplierReturnSettlements_SettlementAmount_ByMethod: ((CompensationMethod IN (1,3) AND SettlementAmount IS NOT NULL AND SettlementAmount > 0) OR (CompensationMethod = 2 AND SettlementAmount IS NULL) OR (CompensationMethod = 4 AND (SettlementAmount IS NULL OR SettlementAmount > 0))).
- CHECK CK_SupplierReturnSettlements_Confirmed_RequiresEvidence: (SettlementStatus <> 2 OR (NULLIF(LTRIM(RTRIM(SupplierReference)), N'') IS NOT NULL AND SettledAtUtc IS NOT NULL AND ConfirmedByUserId IS NOT NULL)).
- Index (SupplierReturnId, SettlementStatus); no uniqueness is imposed on SupplierReference without an approved supplier-reference uniqueness scope. SQL Server 2025 positive/negative evidence for all four named Settlement CHECKs, including enabled/trusted metadata, is recorded in `SupplierReturnRowLocalChecksContractTests`.
- Confirming a settlement and transitioning the parent return to Settled are one Central transaction. Application validation rejects whitespace-only SupplierReference values including non-ASCII whitespace; preserve accepted text exactly.

### 20.5 Transaction, concurrency and lifecycle contract

- Branch validates SupplierReturn.PurchaseReceiptId against every line's receipt lineage; all lines must belong to the same source receipt and supplier as the return header.
- A return line is eligible only when its batch has a valid original PurchaseReceiptLineId and the exact composite FK succeeds. ProductId/ProductUnitId are the inventory base-unit tuple and cannot be substituted.
- Active return quantity is the sum of lines under Requested, UnderReview, Approved and Prepared returns. The Branch transaction locks the batch and all its balance rows, recalculates ledger-backed available quantity and active return reservations, then writes the request and its lines atomically.
- Available stock for POS sales, online reservations, transfers, disposal and supplier returns must exclude active supplier-return reservations. A competing stock issue cannot spend quantity already reserved for a supplier return.
- Physical handover posts one immutable SupplierReturn stock-issue movement for each affected batch/location and changes the return status to HandedOver in the same Branch transaction. Rejection releases the active reservation in the same transaction as its status transition. Duplicate handover/decision commands are replay-safe and cannot post another movement.
- All local FKs use NO ACTION. No cross-database FK is introduced. All quantities are in inventory base units; no cost revaluation or weighted-average cost is performed by a supplier return.
- This is physical design documentation only. SQL Server 2025 locking, concurrent POS/return/reservation races, idempotent command replay, Central projection ordering and recovery tests remain mandatory evidence gates.
